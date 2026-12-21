# No shared clock: scheduled work is tested through the domain

Lamina doesn't move a global clock, and it ships no scheduler. A spec reaches scheduled work in two ways. It calls an "as at" endpoint the team owns, over a domain operation that takes an effective date. The scheduler's job is a thin shim that calls the same operation with the time of its scheduled slot. The schedule itself (cron expression and time zone) lives in configuration and gets a unit test on its next occurrences. This covers only what a spec's own requests and events can't reach, such as a job its schedule starts. That work still runs on real time; everything a spec touches follows its per-test offset.

The obvious design, and the one many teams use, is a clock endpoint that moves every service's time so the real schedule fires. Lamina designed one: a shared offset set by `PUT /_lamina/clock`, specs marked `[SharedClock]` and forced into a serial lane (LAM005), and L1s to prove that the tier review fires on its own on 1 January. It was cut before it was built, for three reasons:

- **Schedulers don't follow a moved clock.** A moved clock fires a schedule only when the scheduler reads the DI `TimeProvider` and notices the jump. Of the .NET schedulers [researched](https://github.com/LeeSanderson/Lamina/blob/research/dotnet-schedulers-and-time/docs/research/dotnet-schedulers-and-time.md), only Quartz.NET 4 does. Hangfire, Coravel, TickerQ, NCronJob and the Azure Functions timer need heavy glue or a fork.
- **Even Quartz fails a second run.** It keeps its stored next fire time across a backward jump. Once a spec has fired the 2027 review, Quartz waits for 2028, so the next run of the spec never fires. The same happens to every run once real time passes the spec's date.
- **Lamina would have to own scheduling.** Building our own scheduler, or adapters that reschedule every trigger, would put Lamina into general infrastructure that the ecosystem already provides.

## Consequences

- **Lamina ships less.** There's no `Lamina.Runtime.Jobs`, no `/_lamina/jobs` or `/_lamina/clock`, no serial lane, no `[SharedClock]` and no LAM005.
- **Three time strategies, not four:** effective-date operations, event backdating and per-test offset.
- **A wrong cron expression or time zone isn't caught by an acceptance spec.** Only the schedule's unit test catches it, and that test is the team's to write.
- **"As at" runs must be safe to repeat.** They must be safe to run concurrently and again for the same effective date, because parallel specs trigger them. Anything a run sends out about a subject carries that subject's stored context.
- **The workarounds are documented per scheduler** in `user-docs/`.
- **Reversing this means building the whole clock design again,** plus the per-scheduler glue. It's recorded on [Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111), which supersedes [The shared clock and the serial lane](https://github.com/LeeSanderson/Lamina/issues/110).
