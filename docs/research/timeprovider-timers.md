# TimeProvider timers when the clock jumps

Ticket: [TimeProvider timers when the clock jumps](https://github.com/LeeSanderson/Lamina/issues/105), on the map [Phase 3: time and history fully specified](https://github.com/LeeSanderson/Lamina/issues/103).

Checked 2026-12-19 against:

- dotnet/runtime tag `v10.0.16` (the newest .NET 10 runtime installed here)
- dotnet/extensions tag `v11.1.0`: `Microsoft.Extensions.TimeProvider.Testing` 11.1.0, as pinned in `Directory.Packages.props`
- Polly tag `8.7.0`, the `Polly.Core` version that Folio resolves through `Microsoft.Extensions.Http.Resilience` 11.1.0

Short names for the source links:

- `RT` = `https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries`
- `EX` = `https://github.com/dotnet/extensions/blob/v11.1.0/src/Libraries/Microsoft.Extensions.TimeProvider.Testing`
- `PO` = `https://github.com/App-vNext/Polly/blob/8.7.0/src`

`[source]` marks a claim read from the code. `[measured]` marks a claim from the throwaway experiment at the end. `[reasoning]` marks a conclusion drawn from the two.

## Answer in brief

- **A timer's due time is a duration, not an instant.** The default `CreateTimer` makes a `TimerQueueTimer`. It counts down on `Environment.TickCount64`, a monotonic clock that never reads `GetUtcNow()`. So a `TimeProvider` that overrides only `GetUtcNow()` cannot move a pending timer. If the shared offset jumps by `P30D`, pending `Task.Delay`, `PeriodicTimer` and `CancellationTokenSource` timers still fire on real elapsed time `[source]` `[measured]`.
- **There's no hook into the system timer queue.** To make timers react to a jump, `LaminaTimeProvider.CreateTimer` must return its own `ITimer` and keep a registry of live timers. That means wrapping every timer, but only inside the provider. Callers don't see it. `Task.Delay`, `PeriodicTimer`, `Task.WaitAsync` and `CancellationTokenSource` all call `CreateTimer` on any provider that isn't `TimeProvider.System`, so they would all be covered `[source]`.
- **Firing timers on a jump is the wrong default.** Most timers in a SUT are timeouts and back-offs: Polly attempt and total timeouts, retry delays, Folio's worker back-offs. A forward jump would time out every in-flight call at once. There's also no way to tell a timeout timer from a "wake me at an instant" timer. Recommendation: **timers stay on real durations.** Code that waits *for an instant* (the job scheduler, outbox dispatchers) listens for a **clock-changed signal** and computes its wait again.
- **`GetTimestamp` must not change.** Keep it on `Stopwatch`.
- **A per-test offset needs nothing from timers.** A constant offset doesn't change any duration. **Surprise:** singletons that store an absolute instant from `GetUtcNow()` mix offsets across specs. A Polly circuit breaker opened by a `P730D` spec stays open for 730 days for every other spec `[measured]`.
- **Job scheduler constraints.** A single timer can't wait more than about 49.7 days. The scheduler must loop "compute the next instant, wait at most N, check again". It must also wake on a shared-clock change, choose catch-up semantics for skipped occurrences, and use a run high-water mark so a backward jump doesn't run an occurrence again.

## 1. How the .NET 10 timer APIs work

### `TimeProvider.CreateTimer` and `ITimer`

- `CreateTimer(callback, state, TimeSpan dueTime, TimeSpan period)` is virtual. In the base class it returns a `SystemTimeProviderTimer` that wraps `new TimerQueueTimer(callback, state, dueTime, period, flowExecutionContext: true)` ([RT/Common/src/System/TimeProvider.cs#L160-L188](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/Common/src/System/TimeProvider.cs#L160-L188)). It doesn't read `GetUtcNow()` or `GetTimestamp()`. A subclass that overrides only `GetUtcNow()` keeps these system timers `[source]`.
- The docs on that method say `CreateTimer` captures the `ExecutionContext` and uses it for every callback, unless the caller uses `ExecutionContext.SuppressFlow()` (same file, L156-L157). S3 saw this as "the callback sees the offset".
- `TimerQueue` keeps time with `TickCount64`. Each timer stores `_startTicks` and fires when `TickCount64 - _startTicks >= _dueTime` ([RT/System.Private.CoreLib/src/System/Threading/Timer.cs#L194-L227](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/Timer.cs#L194-L227)). The wall clock appears only in a diagnostic mapping (L45, L761-L762) `[source]`.
- `ITimer.Change(dueTime, period)` is the only way to move a timer, and it takes durations again.
- **Limit:** `dueTime` and `period` may be at most `Timer.MaxSupportedTimeout = 0xfffffffe` ms, about 49.7 days (Timer.cs L496-L501, L827). Longer values throw `ArgumentOutOfRangeException` `[source]` `[measured]`.

### `Task.Delay(TimeSpan, TimeProvider)`, `Task.WaitAsync(TimeSpan, TimeProvider)`

- `Delay` checks the delay against the same 49.7-day limit ([Task.cs#L5778-L5785](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L5778-L5785)). `DelayPromise` then branches. For `TimeProvider.System` it builds a `TimerQueueTimer` directly. For **any other provider** it calls `timeProvider.CreateTimer(..., TimeSpan.FromMilliseconds(delay), Timeout.InfiniteTimeSpan)` **inside `ExecutionContext.SuppressFlow()`** ([Task.cs#L5796-L5828](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L5796-L5828)). It's a one-shot timer, and the `TimeProvider` sees only a duration.
- `WaitAsync(timeout, timeProvider)` does the same in `CancellationPromise` and throws `TimeoutException` when the timer fires ([Task.cs#L2862-L2894](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/Tasks/Task.cs#L2862-L2894)).

### `PeriodicTimer(TimeSpan, TimeProvider)`

- For a provider that isn't `System`, the constructor calls `timeProvider.CreateTimer(callback, _state, period, period)` under `SuppressFlow` ([RT/.../Threading/PeriodicTimer.cs#L49-L76](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/PeriodicTimer.cs#L49-L76)). Setting `Period` calls `ITimer.Change(value, value)` (L90-L98).
- Ticks are coalesced: "multiple ticks are coalesced into a single tick if they occur between calls" to `WaitForNextTickAsync` (L130). So if a wrapping provider fired a periodic timer many times at once, a `PeriodicTimer` consumer would see one tick `[source]`.

### `CancellationTokenSource(TimeSpan, TimeProvider)`

- `InitializeWithTimer` calls `timeProvider.CreateTimer(s_timerCallback, this, delay, Timeout.InfiniteTimeSpan)` under `SuppressFlow` when the provider isn't `System` ([RT/.../Threading/CancellationTokenSource.cs#L159-L221](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/CancellationTokenSource.cs#L159-L221)).
- `CancelAfter` calls `Change` on the stored `ITimer`. **But** if the CTS was built without a timer, `CancelAfter` lazily creates a **system** `TimerQueueTimer`, whatever provider the app uses (L422-L459). Polly avoids this: for a provider that isn't `System`, its pool creates `timeProvider.CreateCancellationTokenSource(delay)` ([PO/Polly.Core/Utils/CancellationTokenSourcePool.Disposable.cs](https://github.com/App-vNext/Polly/blob/8.7.0/src/Polly.Core/Utils/CancellationTokenSourcePool.Disposable.cs)) `[source]`.

### The upshot for `LaminaTimeProvider`

Every timer-based BCL API reaches the provider only through `CreateTimer(dueTime, period)`, as durations. So the only hook on timers is overriding `CreateTimer`. With `GetUtcNow()` as the only override, a shared-offset jump changes what "now" reads and changes no pending timer. The experiment shows this: after a `P30D` jump, a 2-second `Task.Delay`, CTS and `PeriodicTimer` all completed after 2.0 s of real time `[measured]`.

Callbacks for `Task.Delay`, `PeriodicTimer`, `WaitAsync` and the CTS don't carry the creator's `ExecutionContext`, because those APIs suppress flow. That's harmless: an `await` continuation runs in the awaiting method's own context. Only a direct `CreateTimer` call captures the context, which is S3's hazard.

## 2. `FakeTimeProvider` (11.1.0)

- **Clock.** `_now` is fully virtual. It moves only through `Advance`, `SetUtcNow`, `AdjustTime` or `AutoAdvanceAmount`. Each `GetUtcNow()` call adds `AutoAdvanceAmount` ([EX/FakeTimeProvider.cs#L73-L85](https://github.com/dotnet/extensions/blob/v11.1.0/src/Libraries/Microsoft.Extensions.TimeProvider.Testing/FakeTimeProvider.cs#L73-L85)).
- **Timers.** `CreateTimer` returns its own `Timer`. `Change` swaps in a `Waiter` with `WakeupTime = _now.Ticks + dueTime.Ticks`, an *instant on the virtual clock* ([EX/Timer.cs](https://github.com/dotnet/extensions/blob/v11.1.0/src/Libraries/Microsoft.Extensions.TimeProvider.Testing/Timer.cs), FakeTimeProvider.cs L202-L227). It has the same 49.7-day limit (`MaxSupportedTimeout = 0xfffffffe`). Callbacks don't capture an `ExecutionContext`: `Waiter.InvokeCallback` calls the delegate directly ([EX/Waiter.cs](https://github.com/dotnet/extensions/blob/v11.1.0/src/Libraries/Microsoft.Extensions.TimeProvider.Testing/Waiter.cs)).
- **`Advance(delta)` and `SetUtcNow(value)`** move `_now` and then call `WakeWaiters()` (L98-L134). `WakeWaiters` loops: it takes the earliest expired waiter (ties go to the earliest scheduled) and runs its callback **synchronously, on the thread that called `Advance`**. A one-shot waiter is then removed. A periodic waiter gets `WakeupTime += Period` and can be picked again in the same loop. So **a periodic timer catches up on every missed period, one callback at a time.** A `P30D` advance over a 1-minute period runs 43,200 callbacks before `Advance` returns. If the callback itself moved the clock, the next wake is set from the new now instead (L231-L311) `[source]`.
- **Backwards.** `Advance` throws if `delta < 0`. `SetUtcNow` throws "Cannot go back in time" if `value < _now`. `AdjustTime(value)` moves the clock either way and **adds the same delta to every waiter's `WakeupTime`**. It doesn't call `WakeWaiters`. The docs call this "similar to what happens in a real system when the system's time is changed": pending timers keep their remaining duration and never fire because of the adjustment (L112-L158) `[source]`.
- **`GetTimestamp()`** returns `GetUtcNow().Ticks` with `TimestampFrequency = TimeSpan.TicksPerSecond`. Timestamps jump with the clock, and every `GetTimestamp` call also auto-advances (L161-L193) `[source]`.

Taken together: `FakeTimeProvider` is a closed virtual universe in which timers, timestamps and "now" all move together and real time never passes. That's right for unit tests. It's wrong as the SUT's shared clock, which must keep flowing. Its two modes are the two choices `LaminaTimeProvider` faces: `Advance` (fire everything that is due, with catch-up) and `AdjustTime` (move "now", leave timers alone).

## 3. The questions

### Can pending timers be made to fire, or be rescheduled, on a `P30D` jump without wrapping every timer?

**No.** The system timer queue has no clock-change hook, and `TimerQueueTimer` counts `TickCount64` (§1). The provider can only act on timers it created through its own `ITimer`, so it must wrap each one at `CreateTimer` and keep a registry. The wrapping can be internal: `Task.Delay`, `PeriodicTimer`, `WaitAsync` and the CTS all go through `CreateTimer` for a provider that isn't `System`, so app code needs no change. Two gaps remain:

- timers made from `TimeProvider.System`, or with no provider: `Task.Delay(ms)`, `new CancellationTokenSource(ms)`, `CancelAfter` on a CTS that has no timer yet;
- anything with its own clock, such as Redis TTLs (see S3).

**But wrapping is the wrong default** `[reasoning]`:

- The DI `TimeProvider` reaches every Polly pipeline. Polly.Extensions sets `builder.TimeProvider = serviceProvider.GetService<TimeProvider>()` ([PO/Polly.Extensions/DependencyInjection/PollyServiceCollectionExtensions.cs#L276-L287](https://github.com/App-vNext/Polly/blob/8.7.0/src/Polly.Extensions/DependencyInjection/PollyServiceCollectionExtensions.cs#L276-L287)). `AddStandardResilienceHandler` builds through it, and Folio calls that in ServiceDefaults. Polly's timeouts are CTSs from this provider, and its retry delays are `Task.Delay(delay, timeProvider)` ([PO/Polly.Core/Utils/TimeProviderExtensions.cs](https://github.com/App-vNext/Polly/blob/8.7.0/src/Polly.Core/Utils/TimeProviderExtensions.cs)). If a forward jump fired pending timers, every in-flight HTTP call through a resilience handler would fail with a timeout.
- Folio's workers also wait on `Task.Delay(wait, time, ct)` for back-offs (`BookingWorker`, `OrderCompletedConsumer`, `ShipmentCollectedConsumer`). Those would be cut short. That's harmless, but not "30 days later".
- A backward jump has no sensible meaning for a duration timer. Holding a 10-second timeout for 30 more days would hang the SUT. So the policy would have to be one-sided. Every serial spec's reset back to offset 0 is a backward jump.
- The provider can't tell a timeout ("10 s from now, whatever the clock says") from a deadline ("at 02:00 on the 1st"). Only the caller knows which it means.

### Does `GetTimestamp` need to change?

**No. It must stay on `Stopwatch`** `[reasoning]` `[source]`:

- Timestamps measure elapsed time. Polly's `ExecutionTrackingComponent` (`GetTimestamp`/`GetElapsedTime`, [PO/Polly.Core/Utils/Pipeline/ExecutionTrackingComponent.cs#L41-L54](https://github.com/App-vNext/Polly/blob/8.7.0/src/Polly.Core/Utils/Pipeline/ExecutionTrackingComponent.cs#L41-L54)), retry and hedging use them. With a shared offset in timestamps, a measurement across a jump would read as 30 days. With a per-test offset, two timestamps taken under different contexts would differ by that offset.
- Moving timestamps wouldn't move timers anyway, because `TimerQueue` uses `TickCount64` (§1).
- `FakeTimeProvider` ties timestamps to its clock only because it has no real time at all (§2).

S3's spike already left `GetTimestamp` alone. Keep that.

### What does a per-test offset mean for timers?

- **Nothing changes for durations.** A per-test offset is a constant inside one context, so "fire in 5 s" means 5 real seconds under any offset. S3's finding still holds: a timer's due time is real. That is correct, not a gap `[reasoning]`.
- **A per-test offset can't fire anything.** A spec's offset is fixed for its requests. If a spec wants "30 days later", for example a retry whose `NextAttemptAt` is 30 days out, no pending SUT timer will run for it. The spec must trigger the work: a job endpoint with `effectiveAt`, or a later request under a larger offset that reads the stored instants. Otherwise the spec belongs in the shared-clock lane `[reasoning]`.
- **Deadline loops computed under a test's context use that test's frame.** For example, `untilNextPass = nextAttemptAt - now`. That is consistent as long as both instants come from the same context. With S3's context carry, a hosted service that restores a test's context computes in that test's frame.
- **Surprise: shared singletons that store an absolute instant mix frames.** Polly's circuit breaker stores `_blockedUntil = _timeProvider.GetUtcNow() + breakDuration` and later compares it with `GetUtcNow()` ([PO/Polly.Core/CircuitBreaker/Controller/CircuitStateController.cs#L307-L348](https://github.com/App-vNext/Polly/blob/8.7.0/src/Polly.Core/CircuitBreaker/Controller/CircuitStateController.cs#L307-L348)). Its sampling windows also use `GetUtcNow()` (`RollingHealthMetrics`, `SingleHealthMetrics`). A pipeline is a singleton per client, shared by all specs. In the experiment, a breaker opened under `+P730D` still rejected a call **with no offset**, 6 s later (`BreakDuration` 5 s), with `RetryAfter = 729.23:59:58` `[measured]`. Under a negative offset, the breaker closes again at once. The same hazard applies to any in-memory cache or rate limiter that stores `GetUtcNow()`-based expiries. This is the in-process form of S3's Redis `EXPIREAT` finding.
  - Ways out, for the per-test offset ticket to pick:
    - give resilience pipelines a clock that ignores the per-test offset, for example a `LaminaTimeProvider` view with only the shared offset, set via `ResiliencePipelineBuilder.TimeProvider`;
    - make the per-test offset apply only where app code asks for it;
    - accept it, and document that fault specs that open a breaker must not use a forward offset.
  - Folio has fault specs, so this isn't theoretical.

### What does this mean for a `TimeProvider`-based job scheduler (`Lamina.Runtime.Jobs`)?

1. **Schedule by instants, wait in bounded chunks.** "On the 1st" or "on 1 January" is an instant on the shared clock. Compute `next = schedule.NextAfter(GetUtcNow())` and wait `min(next - now, cap)`, then compute again. One `Task.Delay` can't exceed about 49.7 days (`Task.Delay(50 days)` throws `[measured]`), and a yearly job needs about 365.
2. **Wake on a shared-clock change.** A pending `Task.Delay` won't notice a jump (§1). The scheduler links a clock-changed token from `LaminaTimeProvider` into its delay's `CancellationToken` and computes again when woken. The other choice is a short polling cap, for example 1 s. That costs CPU in every SUT and adds up to the cap in latency to every shared-clock spec.
3. **Catch-up semantics are a decision.** A `P400D` jump crosses 13 "1st of the month" occurrences. Options:
   - run each skipped occurrence in order, each with its own `effectiveAt` (like `FakeTimeProvider.Advance`);
   - run only the latest one (like `PeriodicTimer`'s coalescing);
   - run none, and only reschedule (like `AdjustTime`).
   For monthly statements, "each, in order, with its own `effectiveAt`" is the one that matches the domain, perhaps with a bound.
4. **Backward jumps must not run occurrences again.** Every reset to offset 0 after a serial spec is a backward jump. Keep a per-job high-water mark of the last `effectiveAt` run. Then decide whether that mark is reset with the clock. If it isn't, after a spec that jumped forward the job won't run again until real time passes the mark. That is what you'd want in a long-lived environment, but it is awkward for the next serial spec. This belongs to "The shared clock and the serial lane".
5. **Run in no test context.** The scheduler loop is started at host start-up, and each run starts with flow suppressed or with an empty `LaminaTestContext`. Then it sees the shared clock only, as Plan.md §6.6 says. This is S3's "timer captures the request's context" hazard.
6. **Time zone.** "The 1st" needs a zone. `TimeProvider.LocalTimeZone` (default `TimeZoneInfo.Local`) is the hook. Pick the zone explicitly per job, not the host's zone.
7. **Spec synchronisation.** After moving the shared clock, a spec needs to know when the runs the jump triggered are done. Either the clock endpoint waits for the scheduler to acknowledge the change, or the spec waits with `Eventually` on the job's output.

## 4. Viable designs and their limits

| # | Design | What a `P30D` jump does | Limits |
|---|---|---|---|
| A | **Durations stay real.** `LaminaTimeProvider` overrides `GetUtcNow()` only and inherits `CreateTimer` and `GetTimestamp`. This is what S3 built. | Pending timers are not affected. "Now" moves. | Deadline loops (`Task.Delay(nextAt - now)`, for example `EmailDispatcher`) sleep the stale duration and act late. Plan.md §6.6's "timers created through it respect the shared offset" must be reworded. |
| B | **A + a clock-changed signal** (recommended). The provider exposes a change token or event raised when the shared offset changes. `Lamina.Runtime` could ship a `DelayUntilAsync(DateTimeOffset, ct)` helper: it chunks past 49.7 days, wakes on a change and checks the instant again. With a plain `TimeProvider` it falls back to bounded chunks. | Waiters that opted in wake and compute again. Timeouts and back-offs are not affected. | Opt-in. Only code that waits for an instant uses it: the job scheduler, and optionally Folio's dispatchers and outbox loops. Code that hasn't opted in acts as in A. |
| C | **The provider owns a timer registry.** `CreateTimer` returns a `LaminaTimer` that wraps a system `ITimer` and records its due instant on the shared clock. On a jump it calls `Change(remaining - Δ)`, clamped at 0. | Every pending provider timer whose remaining time is under 30 days fires now. That includes `Task.Delay`, `PeriodicTimer`, `WaitAsync` and the CTS. | Every Polly timeout and retry delay fires at once, so in-flight calls fail. It can't tell timeouts from deadlines. A backward jump has no safe meaning, so it must be one-sided. Periodic timers need a catch-up policy. It misses `TimeProvider.System` timers and `CancelAfter` on a CTS with no timer. Concurrency and disposal complexity. **Not recommended.** |
| D | **`FakeTimeProvider` as the shared clock.** | `Advance` fires all due waiters synchronously on the caller's thread, and periodic ones once per missed period. | Real time never flows, so timeouts never fire and timestamps freeze unless something advances the clock. It can't go backwards except with `AdjustTime`. Callbacks run on the clock endpoint's request thread. **Not viable in a running SUT.** Fine in unit tests. |

## Experiment

This was a throwaway console app (net10.0, Polly.Core 8.7.0), deleted afterwards. Output:

```
spec +730D: InvalidOperationException
spec +730D: InvalidOperationException
spec +730D: BrokenCircuitException
spec no offset, 6 s later: BrokenCircuitException, RetryAfter=729.23:59:58.9949184
after +P30D jump, 200 ms: delay done=False, cts cancelled=False, tick=False, GetUtcNow=2027-01-18 15:58:00Z
they completed after 2.0 s of real time
Task.Delay(50 days): ArgumentOutOfRangeException
CTS(50 days): ArgumentOutOfRangeException
```

- The **circuit breaker** run used a `TimeProvider` whose `GetUtcNow()` adds an `AsyncLocal` offset, like the per-test offset. The breaker had `MinimumThroughput = 2`, `FailureRatio = 0.5` and `BreakDuration = 5 s`.
- The **jump** run used a `TimeProvider` whose `GetUtcNow()` adds a shared offset, moved by `+P30D` after creating a 2 s `Task.Delay`, a CTS and a `PeriodicTimer`.
