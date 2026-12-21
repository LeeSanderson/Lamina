# No scheduler: document workarounds for external scheduler libraries

A spec's time offset reaches only the work its own requests and events start. A recurring job that an external, third-party scheduler library starts on its own timer runs on real time. Moving a shared clock for every service would help only if the library followed it: it would have to fire within seconds of a forward jump, and fire again after each spec moves the clock back. So Lamina has no scheduler and no shared clock. It documents how to test scheduled work despite the libraries' limits (Plan.md §6.6). The job's logic is a domain operation that takes an effective date. The team owns an endpoint that runs it "as at" a date. The schedule lives in configuration, with a unit test.

We read the libraries' source on 2026-12-21 and ran none of them. None meets both needs:

- **Quartz.NET 4.10 and 3.22** read a replaceable clock: the DI `TimeProvider` in 4.x, or a process-wide static in 3.x. They fire within about a second of a forward jump. But after the clock moves back, they don't fire again until their stored next fire time comes round.
- **Hangfire 1.8.25** replaces any injected clock with its storage's real clock.
- **NCronJob 5.0.1** reads the DI `TimeProvider`, but it sleeps on a real-time timer until the next run, so a jump doesn't wake it.
- **Coravel 6.0.2** hard-codes `DateTime.UtcNow`.
- **TickerQ 10.6.1** pins its loop to system time on purpose.
- **The Azure Functions timer** runs in the host process, out of the worker's reach.

A scheduler of Lamina's own, or a Quartz.NET-only adapter, would mean maintaining general scheduling infrastructure that teams wouldn't adopt in place of their own. The cost of not having one: no acceptance spec proves that a schedule fires, so a wrong cron expression or time zone is caught only by the team's unit test.
