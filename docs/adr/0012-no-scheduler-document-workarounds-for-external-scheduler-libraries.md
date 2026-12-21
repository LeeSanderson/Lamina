# No scheduler: document workarounds for external scheduler libraries

Lamina has no scheduler. Real systems that run scheduled jobs already use a standard third-party scheduler library, or a custom solution of their own. A scheduler from Lamina wouldn't be the one production runs, so testing with it would prove nothing about the team's own.

Those schedulers start jobs on their own timers, which a spec's time offset can't reach, because it only reaches work the spec's own requests and events start. Moving a shared clock for every service would help only if the library followed it: it would have to fire within seconds of a forward jump, and fire again after each spec moves the clock back. So Lamina has no shared clock either. It documents how to test scheduled work despite the libraries' limits (Plan.md §6.6). The job's logic is a domain operation that takes an effective date. The team owns an endpoint that runs it "as at" a date. The schedule lives in configuration, with a unit test.

We read the libraries' source on 2026-12-21 and ran none of them. None meets both needs:

- **Quartz.NET 4.10 and 3.22** read a replaceable clock: the DI `TimeProvider` in 4.x, or a process-wide static in 3.x. They fire within about a second of a forward jump. But after the clock moves back, they don't fire again until their stored next fire time comes round.
- **Hangfire 1.8.25** replaces any injected clock with its storage's real clock.
- **NCronJob 5.0.1** reads the DI `TimeProvider`, but it sleeps on a real-time timer until the next run, so a jump doesn't wake it.
- **Coravel 6.0.2** hard-codes `DateTime.UtcNow`.
- **TickerQ 10.6.1** pins its loop to system time on purpose.
- **The Azure Functions timer** runs in the host process, out of the worker's reach.

A Quartz.NET-only adapter would support one library and still need the shared clock. The cost of having neither a scheduler nor a shared clock: no acceptance spec proves that a schedule fires, so a wrong cron expression or time zone is caught only by the team's unit test.
