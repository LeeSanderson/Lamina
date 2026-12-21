# No shared clock: scheduled work is tested through the domain

## Context

Lamina runs specs in parallel against one running system, and each spec controls its own time. Its time offset travels as baggage on every request and event the spec sends. The system's `TimeProvider` applies the offset while it handles that work, so two specs can be two years apart at the same moment.

A scheduler breaks this. A recurring job, such as Folio's tier review at 00:00 on 1 January in Europe/London, is started by the scheduler's own timer. It isn't started by a request, so no spec's offset reaches it. The usual answer is a **shared clock**: an endpoint that moves every service's time, so the scheduler sees the new time and fires the job. Because every spec sees the moved clock, those specs must run alone, in a serial lane.

Lamina designed this in full:

- `PUT /_lamina/clock`, fanned out to every service
- a `[SharedClock]` marker that puts a spec class in a serial lane, enforced by analyzer rule LAM005
- a demo spec, L1s, that moves the clock past midnight on 31 December and waits for the review to run
- a small scheduler of Lamina's own, built on `TimeProvider`, that wakes when the clock moves

Before building it, we checked whether teams could use the scheduler they already have.

## What the schedulers do

We read the source of each scheduler, at the version shown, on 2026-12-21. Nothing was run. A spec needs two things from a scheduler. After a forward jump, it must fire a calendar job within seconds. After a backward jump (each spec resets the clock when it ends), a later run of the same spec must fire again.

| Scheduler | Where it reads "now" | Forward jump | Backward jump | Other |
|---|---|---|---|---|
| **Quartz.NET 4.10** | The `TimeProvider` from DI, or one set per scheduler | Checks the time at least every `IdleWaitTime` (30 s by default, 1 s at minimum), so it fires within about 1 s. Missed runs: fire once, fire each, or skip | Keeps its stored next fire time, so nothing fires until the clock reaches it. Once a spec has fired the 2027 review, Quartz waits for 2028, and a second run of the spec never fires. The same happens to every run once real time passes the spec's date | Apache-2.0; in-memory store |
| **Quartz.NET 3.22** | A static `SystemTime.UtcNow`, replaceable but shared by the whole process | As 4.10 | As 4.10 | Apache-2.0 |
| **Hangfire 1.8.25** | A clock passed to the recurring scheduler's constructor, which the standard server never passes. The SQL Server and in-memory stores replace it with their own real clock | Needs a lightweight server, our own scheduler and job manager, and a storage wrapper. Then it polls every 15 s by default | Stalls on its stored next execution | Needs storage; LGPL-3.0 or commercial |
| **NCronJob 5.0.1** | The `TimeProvider` from DI | Sleeps once until the next run, and the timer keeps its real duration, so a jump doesn't wake it. A job due on 1 January, scheduled in December, waits days of real time | Doesn't fire again | MIT |
| **Coravel 6.0.2** | `DateTime.UtcNow`, hard-coded | Can't be moved. Its loop replays every missed second: about 34.6 million ticks for a 400-day jump | Fires again when the clock passes the minute again | MIT |
| **TickerQ 10.6.1** | The store reads a replaceable clock, but the loop is pinned to system time on purpose (its `TimeProvider` constructor is `internal`) | Can't be moved. A moved store clock makes it wait the whole offset in real time | — | Commercial, source-available licence from 10.5.0 (October 2026) |
| **Azure Functions timer (isolated)** | `DateTimeOffset.Now` in the Functions host process, which the worker's DI can't reach | Can't be moved | — | The isolated worker also can't host Lamina's ASP.NET Core endpoints or middleware. `WEBSITE_TIME_ZONE` isn't supported on Linux Consumption or Flex Consumption plans |
| **Cronos or NCrontab with a `BackgroundService`** | Whatever the loop passes | Whatever the loop does | Whatever the loop does | These libraries only calculate occurrences: the loop, catch-up and backward-jump rules are about 100 lines we'd own. NCrontab has no time zones; Cronos handles them and DST |

So no scheduler meets both needs as it stands. Quartz comes closest, and only with an adapter that reschedules every trigger when the clock moves back.

## Decision

Lamina has no shared clock and ships no scheduler. Scheduled work is tested through the domain:

- **The job's logic is a domain operation that takes an effective date.** The scheduler's job is a thin shim that passes in the time of its scheduled slot (for example Quartz's `ScheduledFireTimeUtc`), not "now".
- **The team owns an endpoint that runs the same operation "as at" a date.** Operations staff use it to re-run a missed run. A spec calls it like any other request, so the spec's test ID and offset reach the work.
- **The schedule (cron expression and time zone) lives in configuration**, with a unit test on its next occurrences across DST and month and year boundaries. For example, after 2026-12-31T23:59Z comes 2027-01-01T00:00 Europe/London.

## Considered options

- **A shared clock with Lamina's own scheduler.** This works for any team that adopts it. But teams already have a scheduler and won't swap it for a test library's, so Lamina would maintain general scheduling infrastructure that few people use.
- **A shared clock with a Quartz adapter** that polls every second and reschedules triggers after a backward jump. It works for one library only. It still needs the serial lane, and it leaves every other scheduler without support.

## Consequences

- **Lamina ships less:** no jobs package, no `/_lamina/jobs` or `/_lamina/clock` endpoint, no serial lane, no `[SharedClock]` and no LAM005. Three time strategies remain: effective-date operations, event backdating and per-test offset.
- **No acceptance spec proves that a schedule fires.** A wrong cron expression or time zone is caught only by the team's unit test.
- **An "as at" run must be safe to repeat.** Parallel specs trigger it, so it must be safe to run concurrently and again for the same effective date. It may act on all data, so anything it sends about a subject carries that subject's own stored test context, not the triggering spec's.
- **The user docs have a workaround for each scheduler above:** where its job gets the effective date, how to unit-test its schedule, and how its host exposes the "as at" endpoint. For Azure Functions, that means an HTTP-triggered function.
