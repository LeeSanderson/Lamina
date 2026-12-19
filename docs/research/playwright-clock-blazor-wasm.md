# Playwright's clock API and Blazor WebAssembly

Research for [Playwright's clock API and Blazor WebAssembly](https://gh.ali360.cloudns.ch/LeeSanderson/Lamina/issues/106), on the [Phase 3: time and history fully specified](https://gh.ali360.cloudns.ch/LeeSanderson/Lamina/issues/103) map. The question, carried from phase 2: does Blazor WebAssembly's `DateTime.Now` / `DateTimeOffset.UtcNow` follow Playwright's `page.Clock`? Plan.md §6.6 (*Browser clock*) assumes it might and suggests the clock API as the workaround.

Date: 2026-12-19. Versions checked:

- **Microsoft.Playwright 1.66.1**, as pinned in `Directory.Packages.props` (tag [`v1.66.1`](https://gh.ali360.cloudns.ch/microsoft/playwright-dotnet/tree/v1.66.1)). Its driver is Playwright [`v1.66.1`](https://gh.ali360.cloudns.ch/microsoft/playwright/tree/v1.66.1), which bundles Chromium headless shell 161.0.8219.4 (revision 1260).
- **.NET 10.0.16** browser-wasm runtime (`Microsoft.NETCore.App.Runtime.Mono.browser-wasm` 10.0.16, the version `Microsoft.AspNetCore.Components.WebAssembly` 10.0.16 in `Directory.Packages.props` brings). Source links are at dotnet/runtime tag [`v10.0.16`](https://gh.ali360.cloudns.ch/dotnet/runtime/tree/v10.0.16). It is built with Emscripten **3.1.56** ([emscripten-version.txt](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/mono/browser/emscripten-version.txt)).

"Measured" means a throwaway check on the owner's Windows 11 machine: an empty `blazorwasm` template (10.0.16, Release publish, no AOT) with one page that reads the clock, runs `Task.Delay`, `Task.Run` + `Task.Yield`, and an `HttpClient` call with a 3 s timeout against a URL that never answers. A console app on Microsoft.Playwright 1.66.1 served the published files through `context.RouteAsync` and drove it in headless Chromium. The code was deleted.

## Answers

1. **Yes: WASM's clock follows `page.Clock`.** `DateTime.UtcNow`, `DateTime.Now`, `DateTimeOffset.UtcNow` and `TimeProvider.System.GetUtcNow()` all read JS `Date.now()`, which Playwright replaces. `Stopwatch`, `Environment.TickCount64` and .NET timers read `performance.now()` and schedule with `setTimeout`, which Playwright also replaces. Measured: with `SetFixedTimeAsync(2031-06-01T12:00Z)`, Blazor showed exactly `2031-06-01T12:00:00.0000000Z`, the same as JS.
2. **What it overrides.** `Date`, `Temporal.Now`, `Intl.DateTimeFormat` formatting of "now", `setTimeout`/`setInterval` (and clears), `requestAnimationFrame`, `requestIdleCallback`, `performance` (including `timeOrigin`), `Event.timeStamp` and `AbortSignal.timeout`. Not the time zone (that is the context's `TimezoneId`) and not Web Workers.
3. **Scope and timing.** The clock is per **browser context**: `page.Clock` is the context's clock. Every method (`InstallAsync`, `SetFixedTimeAsync`, `SetSystemTimeAsync`, `PauseAtAsync`, `FastForwardAsync`, `RunForAsync`, `ResumeAsync`) installs the fakes on first use, in the pages already open and in every later page by init script. They can all be called again mid-spec. Calling one before the first navigation is not required, but it is better (see 5).
4. **Recommendation: use `SetFixedTimeAsync` or `SetSystemTimeAsync`, called on the context before the first navigation.** Both keep the fake clock running, so Blazor's start-up, `Task.Delay`, polling and `HttpClient` timeouts behave as normal. **Don't pause the clock** (`PauseAtAsync`, or `InstallAsync` followed by a pause): see the surprises.
5. **Surprises.**
   - **A paused clock freezes the app, not only the clock.** The single-threaded WASM runtime runs thread-pool work and timer callbacks through `setTimeout`. Under `PauseAtAsync`, every `await` that resumes on the thread pool (`Task.Run`, `Task.Yield`, `ConfigureAwait(false)` inside `HttpClient`) stalls until the spec calls `RunForAsync` or `FastForwardAsync`. Measured: a `Task.Run` + `Task.Yield` button stayed "waiting" for 4 s, then completed 1 ms after `RunForAsync(10)`. `PauseAtAsync` before the first navigation stops Blazor from starting at all (the test page never rendered in 30 s).
   - **`FastForwardAsync` fires .NET timeouts.** Measured: an `HttpClient` with a 3 s timeout, with its fetch still open, threw `TaskCanceledException` 61 ms (real) after `FastForwardAsync("00:04")`. `HttpClient`'s default timeout is 100 s, so fast-forwarding past that cancels any request in flight.
   - **Installing after load makes the monotonic clock jump back.** On first install, the fake `performance.now()` restarts near 0. Measured: `Environment.TickCount64` went from 603 to 23. Timers that .NET had already scheduled then fire late by about the page's age. Installing before navigation avoids it.
   - **The .NET overloads take `DateTime`, not `DateTimeOffset`.** A `DateTime` that isn't `Kind=Utc` is read as the test host's local time.
6. **Folio's phase 3 web specs don't need it.** The web app shows no times and holds no business rules (Plan.md §7.1). The only phase 3 spec with a `web` channel is C6 (Euro price hidden when the FX rate is over an hour old). Its freshness check runs on the server through `TimeProvider`, and the browser only renders what the BFF returns. So no phase 3 spec needs `page.Clock`. It matters only if a page starts computing with the browser's clock, for example "ordered 3 days ago". Then the web driver would set `SetFixedTimeAsync`/`SetSystemTimeAsync` to the spec's offset time before the first navigation.

## 1. What `page.Clock` overrides

Playwright's injected clock ([clock.ts](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/packages/injected/src/clock.ts)) is a fork of `@sinonjs/fake-timers`. `install()` (lines 852–894) replaces these properties on `globalThis`: `setTimeout`, `clearTimeout`, `setInterval`, `clearInterval`, `requestAnimationFrame`, `cancelAnimationFrame`, `requestIdleCallback`, `cancelIdleCallback`, `Date`, `performance`, `Intl`, `AbortSignal` (only `AbortSignal.timeout`) and `Temporal` (only `Temporal.Now`). Replacing `performance` also redefines `Event.prototype.timeStamp`. The API docs list the same set ([class-clock.md](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/docs/src/api/class-clock.md), "Install fake implementations for the following time-related functions").

Details that matter for .NET:

- **The replacement is on the global object.** Code that looks up `Date.now` or `setTimeout` at call time sees the fake. Code that kept a reference from before the install keeps the real one. (The .NET runtime looks them up at call time; see §2.)
- **`Intl.DateTimeFormat`** is wrapped only so `format()` with no argument uses the fake time. `resolvedOptions().timeZone` is the real one. The time zone comes from the context's `TimezoneId` option, not the clock.
- **The clock's state.** It has a wall time and a monotonic tick count (`_now.time`, `_now.ticks`). `Date.now()` returns the wall time and `performance.now()` returns the ticks. While it isn't paused, a real `setTimeout` loop moves both forward in real time, in steps of at most 100 ms, and fires due fake timers (`_updateRealTimeTimer`, lines 224–268). Under a fixed time, the ticks still move and only the wall time stays put (`_advanceNow`, lines 154–164). That is why `setFixedTime` "keeps all the timers running" ([class-clock.md](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/docs/src/api/class-clock.md)).
- **Paused.** `pauseAt` removes the real-time loop (`_innerPause`, lines 207–211). After that, a timer runs only inside `runFor`, `fastForward` or `pauseAt`, or after `resume`. A `setTimeout(f, 0)` that is created while paused is due "now" but doesn't run until one of those calls.
- **`fastForward`** moves every pending timer due before the target to the target, then runs them, each at most once (lines 284–299). Docs: "equivalent to user closing the laptop lid for a while and reopening it later".
- **Workers are not covered.** The fake is installed by a context init script and by evaluating in all frames ([server/clock.ts](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/packages/playwright-core/src/server/clock.ts), `_installIfNeeded` and `_evaluateInFrames`). It runs in frames, not in Web Workers. Folio's Blazor app is single-threaded and runs on the main thread, so this doesn't affect it.

## 2. Where the .NET WASM runtime gets the time

### Wall clock: `Date.now()`

The call chain, all at `v10.0.16` unless noted:

1. `DateTime.UtcNow` calls `Interop.Sys.GetSystemTimeAsTicks()` ([DateTime.Unix.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/DateTime.Unix.cs), lines 10–16). `DateTime.Now`, `DateTimeOffset.UtcNow` and `TimeProvider.System.GetUtcNow()` all start from `DateTime.UtcNow`.
2. `SystemNative_GetSystemTimeAsTicks` calls `clock_gettime(CLOCK_REALTIME)` ([pal_datetime.c](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/native/libs/System.Native/pal_datetime.c), lines 32–49).
3. Emscripten's `__clock_gettime` answers `CLOCK_REALTIME` with `emscripten_date_now()` ([emscripten_time.c at 3.1.56](https://gh.ali360.cloudns.ch/emscripten-core/emscripten/blob/3.1.56/system/lib/libc/emscripten_time.c), lines 43–63).
4. In the shipped `dotnet.native.js` (runtime pack 10.0.16), `emscripten_date_now` is a wasm import implemented as `var _emscripten_date_now=()=>Date.now();`. `Date` is looked up on each call, so Playwright's replacement reaches it, even when installed after the runtime has started.

The local time zone is read once, at start-up: `dotnet.js` sets the `TZ` environment variable from `Intl.DateTimeFormat().resolvedOptions().timeZone` (shipped `dotnet.js`, 10.0.16). The clock doesn't change it. `DateTime.Now` applies that zone's rules to the faked instant. Measured: in `Europe/London`, a fixed time of 2031-06-01T12:00Z gave `DateTime.Now` = `13:00+01:00`.

### Monotonic clock: `performance.now()`

- `Environment.TickCount64` calls `Interop.Sys.GetLowResolutionTimestamp()` ([Environment.UnixOrBrowser.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Environment.UnixOrBrowser.cs), line 99). That is `minipal_lowres_ticks`, which uses `CLOCK_MONOTONIC` under Emscripten ("emscripten exposes CLOCK_MONOTONIC_COARSE but doesn't implement it", [minipal/time.c](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/native/minipal/time.c), lines 95–127).
- `Stopwatch.GetTimestamp()` calls `SystemNative_GetTimestamp`, which is `minipal_hires_ticks`, also `CLOCK_MONOTONIC` ([Stopwatch.Unix.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Diagnostics/Stopwatch.Unix.cs); [pal_time.c](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/native/libs/System.Native/pal_time.c), lines 82–85; minipal/time.c, lines 77–93).
- Emscripten answers `CLOCK_MONOTONIC` with `emscripten_get_now()` (emscripten_time.c, line 53). In the shipped `dotnet.native.js` this is `_emscripten_get_now=()=>performance.now();`, again looked up on each call.

So under Playwright's clock, `Stopwatch` and `TickCount64` follow the fake ticks. Measured: after `PauseAtAsync`, `Environment.TickCount64` read 3600000, exactly the hour the pause moved the clock forward, and stayed there for 2.5 s of real time.

### Timers and the thread pool: `setTimeout`

The single-threaded browser runtime (Blazor's default) has no timer thread:

- `TimerQueue` keeps due times in `Environment.TickCount64` milliseconds. It asks JS to call back after the shortest wait through `MainThreadScheduleTimer` ([TimerQueue.Browser.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/TimerQueue.Browser.cs)). On the JS side that is `mono_wasm_schedule_timer`, which calls `Module.safeSetTimeout` ([scheduling.ts](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/mono/browser/runtime/scheduling.ts)). In the shipped `dotnet.native.js`, `safeSetTimeout` calls the global `setTimeout`.
- Thread-pool work items (`Task.Run`, continuations that leave the synchronisation context) run when `ThreadPool.RequestWorkerThread` calls `MainThreadScheduleBackgroundJob` ([ThreadPool.Browser.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Private.CoreLib/src/System/Threading/ThreadPool.Browser.cs), lines 80–86). The JS side is `schedule_background_exec`, which is `Module.safeSetTimeout(…, 0)` (scheduling.ts).

Both go through the faked `setTimeout`. Under a running clock this changes nothing visible: the fake loop fires them at real pace. Under a paused clock nothing fires, which is why the app freezes.

`HttpClient.Timeout` is a `CancellationTokenSource.CancelAfter`, which is a .NET `Timer`. On cancellation, `BrowserHttpHandler` aborts the JS `fetch` through its `AbortController` ([BrowserHttpHandler.cs](https://gh.ali360.cloudns.ch/dotnet/runtime/blob/v10.0.16/src/libraries/System.Net.Http/src/System/Net/Http/BrowserHttpHandler/BrowserHttpHandler.cs), lines 160–166). So the timeout runs on the fake clock, but the `fetch` itself and its network time do not.

`blazor.webassembly.js` (10.0.16) itself calls no `setTimeout`, `setInterval`, `requestAnimationFrame`, `performance.now` or `Date.now`. Blazor's own work reaches the clock only through the .NET runtime as above.

## 3. When to call it, and what it does to Blazor

### Measured

Each row is a new context in `Europe/London`. The page shows `DateTime.UtcNow`, `DateTime.Now`, `TimeProvider.System.GetUtcNow()`, `Environment.TickCount64` and a counter driven by `await Task.Delay(1000)` in a loop, like Folio's order page polling.

| Scenario | Result |
|---|---|
| No clock (control) | Real time. `HttpClient` 3 s timeout: `TaskCanceledException` after 3051 ms. |
| `InstallAsync(2030-01-01Z)` before navigation | Blazor started normally. UTC read `2030-01-01T00:00:00.857Z` and moved at real pace. `Task.Delay(5 s)` ended after 5014 ms (`Stopwatch`), 5043 ms real. |
| `SetFixedTimeAsync(2029-12-31T23:59Z)` before navigation | Blazor started in 757 ms. UTC read exactly the fixed time and stayed there; the polling counter kept counting (3 after about 2.5 s). A second `SetFixedTimeAsync` mid-spec changed what .NET read at once. After a reload and in a second page of the same context: still the fixed time. A page in another context: real time. |
| `SetFixedTimeAsync(2031-06-01T12:00Z)` after load | .NET read exactly that time. `TickCount64` jumped back from 603 to 23. `Task.Delay(5 s)` and the `HttpClient` 3 s timeout behaved as normal (5001 ms; 3045 ms). |
| `SetSystemTimeAsync(2032-02-29T23:59:59Z)` after load, then `SetSystemTimeAsync(2033-01-01Z)` | The time moved at real pace across midnight to `2032-03-01T00:00:00.807Z`, then jumped to 2033 at once. |
| `InstallAsync` before navigation, then `PauseAtAsync(+1 h)` | Time and `TickCount64` stopped. The polling counter stopped. `Task.Run` + `Task.Yield` stalled for 4 s, then finished 1 ms after `RunForAsync(10)`. `Task.Delay(5 s)` then `FastForwardAsync("00:06")`: finished at once. `HttpClient` then `FastForwardAsync("00:04")`: still waiting after 3 s, because the cancellation continuation was queued with `setTimeout(0)` on the paused clock. |
| `InstallAsync` before navigation, clock running, then `FastForwardAsync` | `Task.Delay(5 s)` ended 9 ms real after `FastForwardAsync("00:06")`. `HttpClient` 3 s timeout threw `TaskCanceledException` 61 ms real after `FastForwardAsync("00:04")`. |
| `PauseAtAsync(2030-01-01Z)` before navigation | Blazor never rendered: `WaitForAsync` timed out after 30 s. |

### Before or after load

- No method needs to be called before load. `server/clock.ts` installs on the first call of any method: it adds an init script for later documents and evaluates in the frames already open. Each later call is logged by init script too, so a reload or a new page in the context replays it (measured above).
- The docs warn that `install` "_MUST_ occur before any other clock related calls" ([clock.md](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/docs/src/clock.md)). This is about the page's own timers. A `setInterval` started before the install can't be cleared by the fake `clearInterval`. In Blazor, .NET re-arms its single JS timer through the global functions each time. So a late install is safe in practice, except for the jump back in `TickCount64` (a pending .NET timer fires late by about the page's age).
- For a paused clock, the docs advise: "install the clock before navigating the page and set it to a time slightly before the intended test time … Once the page has fully loaded, you can safely use `pauseAt`" ([class-clock.md](https://gh.ali360.cloudns.ch/microsoft/playwright/blob/v1.66.1/docs/src/api/class-clock.md), `pauseAt`). For Blazor WebAssembly this is not enough. A pause also stops every thread-pool continuation, so after each UI action the spec would have to `RunForAsync` the app forward. That works against Playwright's auto-wait and Lamina's `Eventually`.

### What a driver would do, if one ever needs it

`[reasoning]` Call `context.Clock.SetFixedTimeAsync(t)` (a frozen "now") or `SetSystemTimeAsync(t)` (a running "now") on the spec's context before the first `GotoAsync`. Pass `t` as a UTC `DateTime`: the .NET overloads take `DateTime`, and `ParseTime` calls `ToUniversalTime()`, so an `Unspecified` value is read as the test host's local time ([Impl/Clock.cs](https://gh.ali360.cloudns.ch/microsoft/playwright-dotnet/blob/v1.66.1/src/Playwright/Impl/Clock.cs), lines 144–149). For a per-test offset, `t` is the real UTC time plus the offset. Under `SetSystemTimeAsync` the browser and server clocks then stay within the round-trip time of each other. Under a shared clock, a spec that moves the clock would also move the browser's. Don't use `FastForwardAsync` with requests in flight: past `HttpClient.Timeout` it cancels them.

`page.Clock` is the context's clock: `Page` sets `Clock = _browserContext.Clock` ([Impl/Page.cs](https://gh.ali360.cloudns.ch/microsoft/playwright-dotnet/blob/v1.66.1/src/Playwright/Impl/Page.cs), line 119), and the docs say "clock is installed for the entire BrowserContext". With Lamina's one context per spec (§6.4), each spec has its own browser clock, so parallel specs don't interfere.

## 4. Does any phase 3 spec need it?

Plan.md §8 lists the phase 3 specs: C4 (api), C6 (api, web), L1–L5 and L2s (api). Only C6 has a `web` channel.

- **C6**, "Euro price is hidden when the FX rate is more than an hour old". Plan.md §7.3: "Prices in non-GBP currencies use a rate no older than one hour, or the currency is hidden." Freshness is checked with `TimeProvider` on the server (§8, "cache freshness via `TimeProvider`"). Per §7.1 the web app "shows no times, holds no business rules". The browser renders the price or leaves it out, as the BFF says. The browser clock plays no part, so C6 on `web` needs no `page.Clock`, under any temporal strategy.
- **C5's 5-minute backstop**, carried into phase 3, is also a server-side `TimeProvider` check.
- `[reasoning]` The session cookie is a non-persistent cookie (Folio sets no `IsPersistent` or `ExpireTimeSpan`), so the browser never compares a cookie expiry with its real clock. A per-test offset on the server can't make the browser drop the session.

So for phase 3, Plan.md §6.6's browser-clock bullet can stay as written, with "set the browser clock per context with Playwright's clock API" now confirmed to work for Blazor WebAssembly, and a note to use `SetFixedTime`/`SetSystemTime` before navigation and never pause.
