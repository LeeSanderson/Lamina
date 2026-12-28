# Lamina: four-layer acceptance testing for .NET (Plan)

## Bottom line, in plain words

A .NET team that wants Dave Farley's four-layer acceptance testing today builds it by hand. They pick a test framework, Playwright, WireMock and Testcontainers or Aspire, then write their own aliasing, their own polling helper and their own way of controlling time. Every team writes much the same few thousand lines. Most skip the hard parts, isolation and time, and that's why their suites end up slow and flaky.

Lamina is a set of small NuGet packages that provide **the parts that are the same in every system**: channels, aliasing, polling, driver resolution, control of external-system stubs, control of time, correlation across services, and starting the system under test. It provides **none of the parts that are specific to a domain**. Teams still write their own DSL and drivers, because that's where the design value is.

Four calls shape it:

1. **No custom test runner.** Lamina runs on xUnit v3, TUnit or NUnit. A source generator turns `[Channels("api", "web")]` into one concrete test class per channel, so it works the same way on every framework.
2. **Isolation by default.** Every identifier goes through an alias. Nothing is reset between tests. Time can be controlled per test, so time-dependent specs can still run in parallel.
3. **Black box first.** The method works against any deployed system. Optional *runtime* packages that run inside the system under test add per-test time and correlation. They do nothing unless explicitly switched on, and they refuse to start in Production.
4. **The layers are enforced.** Roslyn analyzers fail the build when a spec touches infrastructure or a driver sleeps.

The repository also contains **Folio**, a demo bookshop with seven services, Web and Mobile front ends, Kafka, Redis and Postgres. It has upstream and downstream external systems, and loyalty rules that need years of history. It's built to show every hard case from earlier discussion working, not just the easy one.

## How to read this

§1–3 cover the problem, scope and terms. §4 covers principles. §5 is the package map and §6 the package specifications with API sketches. §7–8 describe the demo application and the specs it must exercise. §9 is the repository layout, §10 the build plan with acceptance criteria and §11 the risks. §12 is the decision register, §13 what is deliberately excluded, §14 open items and §15 references.

Claims about the world carry a tag. Anything untagged is a design decision.

| Tag | Meaning |
|---|---|
| `[official docs]` | Platform vendor's product documentation |
| `[primary]` | The originator's own text |
| `[practitioner]` | Named practitioner or community source, not refereed |
| `[reasoning]` | A design inference with no direct evidence |
| `[spike]` | Confirmed by a phase 0 spike, or by a research or prototype ticket; the finding is in `docs/spikes/`, linked from §15, or on the linked ticket |

---

## 1. The problem this addresses

### What teams build by hand

The four-layer model is simple to describe and fiddly to build. In practice, each team writes:

- a per-test context that holds aliases and state;
- a polling helper, usually called `Eventually`, with poor failure messages;
- a way to run one spec through several channels, which usually never gets built, so the suite is UI-only or API-only;
- a wrapper around the WireMock admin API;
- some way to control time, usually a global clock endpoint, which forces the whole suite to run serially;
- glue to start the system, find its URLs and wait for it to be healthy.

`[reasoning]` The parts that get skipped are the ones that stop a suite becoming slow and flaky at scale: functional isolation, temporal isolation and channel independence. They're skipped because each is a cross-cutting concern that's awkward to retrofit.

### What .NET already has

The building blocks exist. What's missing is composition and cross-process isolation.

| Tool | What it gives | What it leaves out |
|---|---|---|
| Reqnroll (successor to SpecFlow) | Gherkin specs and step bindings | No view on layers 2–4. Step definitions often drive the UI directly |
| Microsoft.Playwright, Appium .NET client | Browser and device automation | Belongs inside a driver. No idea of specs or channels |
| WireMock.Net | HTTP stubs with an admin API | No per-test ownership of rules or recorded requests |
| Testcontainers, Aspire.Hosting.Testing | Start real dependencies, or the whole distributed app | Lifecycle only. `[official docs]` Aspire testing is closed-box and can't substitute services in DI; you influence behaviour through configuration |
| `TimeProvider`, `FakeTimeProvider` (.NET 8+) | A time abstraction and an in-process fake | In-process only. It can't reach a deployed, multi-process system |
| Screenplay implementations (Boa Constrictor; also Tranquire, CSF.Screenplay) | A compositional way to write layers 2–3 | `[spike]` Interactions bind to a concrete ability (Selenium, Playwright, RestSharp), so one spec can't switch channel. Tranquire's action tags come closest (UI or API level). CSF.Screenplay gives a per-test DI scope. None offers aliasing or a controllable clock: waits are wall-clock polling |

The gap Lamina fills: **nothing composes these into the four layers, and nothing provides per-test isolation (aliases, correlation, time) across a real deployed system.**

---

## 2. Scope

**In scope**

- Packages for layers 1–4, for runtime support inside the system under test, for analyzers and for templates.
- A command-line tool for lanes, sharding and flake tracking, but only after the packages prove themselves (§10, phase 4).
- The Folio demo, its acceptance suites, and a pipeline that runs them.
- Documentation, including a worked comparison against a suite written the naive way.

**Out of scope** (detail in §13)

- Discovery and collaboration tooling. Example Mapping and workshops stay with people.
- A Gherkin engine. A Reqnroll adapter is enough.
- Unit-test helpers, a mocking library, performance testing.
- A contract-testing framework. Lamina integrates with PactNet and schema checks; it doesn't replace them.

**Platform:** `net10.0` only, for every package, the demo and the tooling. No multi-targeting and no support for .NET 8 or 9. `[official docs]` Both reached end of support on 10 November 2026.

---

## 3. Terms

| Term | Meaning in this plan |
|---|---|
| **Spec** | A layer 1 test method. Domain language only. |
| **DSL** | A layer 2 class that gives specs their vocabulary, such as `ShoppingDsl`. Written by the team. |
| **Driver** | A layer 3 class that talks to the system through one channel, such as `WebShoppingDriver`. Written by the team. |
| **Capability** | The interface a DSL needs from a driver, such as `IShoppingDriver`. One capability has one driver per channel. |
| **Channel** | A route into the system: `api`, `web`, `mobile`, or any name a team defines. |
| **Default channel** | The fastest channel, used for arrangement and for capabilities that have no driver on the current channel. |
| **Actor DSL / arrangement DSL** | An actor DSL follows the spec's channel. An arrangement DSL is pinned to the default channel, so setup is always fast. A domain area with both setup and behaviour under test is split into one of each. |
| **Arranging user** | The privileged user an arrangement DSL signs in as, separate from the actor the spec signed in as. |
| **External-party DSL** | A DSL that speaks for a party on the far side of a boundary (the payment provider, the publisher, the Commerce unit seen from Fulfilment). It has no channel and isn't pinned. |
| **Layer** | Spec, DSL or driver, set per project with `LaminaLayer` so the analyzers can enforce the layer rules. |
| **Spec scope** | Lamina's per-test context: test ID, aliases, remembered state, a DI scope. Called `SpecScope` to avoid clashing with frameworks' `TestContext`. |
| **Alias** | A test-unique version of a name: `"Dune"` becomes `"Dune-k3f9"`. |
| **Test ID** | A short random ID per spec run. It's the alias suffix and the correlation key. |
| **Correlation** | Carrying the test ID (and time offset) through every hop of the system as W3C baggage, so logs, traces and stub journals can be filtered by test. |
| **Test context** | The test ID (and, from phase 3, the time offset) as a SUT process holds it while handling one piece of work. |
| **Context carry** | Capturing the test context with a work item and restoring it when the work runs later, on another thread or after a restart. |
| **Runtime check** | The opt-in run-start probe that proves correlation reaches each named SUT endpoint. |
| **Failure evidence** | Files and text attached to a failing spec: browser traces, screenshots, page URLs, stub journals. |
| **External system stub** | A stand-in for a third party (or for a service outside the current bounded context), controlled by the suite. |
| **System under test (SUT) provider** | The code that starts or locates the deployed system and reports its endpoints. |
| **Runtime packages** | Optional Lamina packages referenced by the SUT's own services. Inert unless enabled. |
| **Lane** | A group of specs run together with the same concurrency rules: the *parallel* lane (default) or an optional lane such as *mobile*. |
| **Temporal isolation strategy** | How a spec controls time. Three are supported: effective-date operations, event backdating and per-test offset (§6.6). |

---

## 4. Principles

1. **Specs never see infrastructure.** This is enforced by analyzers, not left to convention.
2. **Lamina owns the generic, the team owns the specific.** Lamina never ships a domain DSL or a "generic driver". If a feature needs to know what the system does, it doesn't belong in Lamina.
3. **Isolation by default.** Every name passes through the spec scope. No test ever resets shared state.
4. **No custom runner.** Ride the test frameworks and Microsoft.Testing.Platform. Tools orchestrate frameworks; they don't replace them.
5. **Black box first.** Everything except per-test time and automatic correlation works against a system Lamina has never touched. Runtime packages unlock extras; they're never required.
6. **Test hooks in production code are inert and fenced.** Runtime packages do nothing unless configured, refuse to enable in the Production environment, and protect their endpoints with a shared secret.
7. **Small packages, few dependencies, permissive licences.** No dependency on a library with a commercial licence (§11, R8). Development-only tooling that never ships to users, such as analyzers, is judged on its own licence terms.
8. **Diagnostics are a feature.** Every failure names what was last observed, the aliases in play and the test ID, and links to whatever traces and recordings exist.
9. **Every package earns its place in the demo.** If Folio doesn't need a package, it isn't built.

---

## 5. Package map

Twenty-three packages in total. Version 1 (end of phase 3) needs sixteen of them. The rest arrive only when the demo needs them.

```
                     Layer 1                Layer 2          Layer 3                          Layer 4
               ┌──────────────────┐   ┌────────────┐   ┌─────────────────────────┐   ┌──────────────────┐
 Test side     │ Lamina.XunitV3   │   │ Lamina.Dsl │   │ Lamina.Drivers.Http     │   │ Lamina.Sut.Aspire│
               │ Lamina.TUnit     │──►│            │──►│ Lamina.Drivers.Playwright│  │ Lamina.Sut.Deployed
               │ Lamina.NUnit     │   └────────────┘   │ Lamina.Drivers.Appium   │   │ Lamina.Sut.Compose│
               │ Lamina.Reqnroll  │                    │ Lamina.Drivers.Kafka    │   └──────────────────┘
               └──────────────────┘                    │ Lamina.Stubs(.WireMock) │
                        │                              │ Lamina.Stubs.Oidc       │
                        ▼                              └─────────────────────────┘
               ┌───────────────────────────────────────────────────────────────┐
               │ Lamina  (core: spec scope, aliases, channels, Eventually,       │
               │          correlation, test-infrastructure DI)                   │
               └───────────────────────────────────────────────────────────────┘
 SUT side      Lamina.Runtime · Lamina.Runtime.AspNetCore · Lamina.Runtime.Kafka
 Build time    Lamina.Analyzers · Lamina.Templates
 Tooling       Lamina.Tool (dotnet tool: lanes, shards, flakes, doctor)
```

| Package | Layer | Purpose | Phase |
|---|---|---|---|
| `Lamina` | core | Spec scope, aliases, remembered state, channel model, driver resolution, `Eventually`, correlation context, test-infrastructure DI host; the runtime check, the failure evidence hook and `LaminaBaggage` (phase 2) | 1 |
| `Lamina.XunitV3` | 1 | Adapter plus channel source generator for xUnit v3 | 1 |
| `Lamina.TUnit` | 1 | Adapter plus generator for TUnit | 4 |
| `Lamina.NUnit` | 1 | Adapter plus generator for NUnit | 4 |
| `Lamina.Reqnroll` | 1 | Use Lamina DSLs and scopes from Reqnroll step definitions | 4 |
| `Lamina.Dsl` | 2 | DSL base types, arrangement pinning (phase 2), built-in `TimeDsl` (phase 3) | 1 |
| `Lamina.Drivers.Http` | 3 | `HttpClient` set up with correlation, endpoint lookup, ProblemDetails helpers, a cookie-jar session per user (phase 2). Test JWT minting in phase 1 only | 1 |
| `Lamina.Drivers.Playwright` | 3 | One browser per run, a context per signed-in actor, correlation on browser traffic, trace, screenshot and URL as failure evidence | 2 |
| `Lamina.Drivers.Appium` | 3 | Device session pool, correlation via launch arguments | 4 |
| `Lamina.Drivers.Kafka` | 3 | Publish with correlation and a historic `occurred-at` header; probe for emitted events by correlation | 2 |
| `Lamina.Stubs` | 3 | External system stub abstraction: alias-keyed rules, per-test journals, fault injection | 1 |
| `Lamina.Stubs.WireMock` | 3 | `Lamina.Stubs` over WireMock.Net (container or in-process) | 1 |
| `Lamina.Stubs.Oidc` | 3 | Thin client for a minimal OpenID Connect issuer (`Lamina.Stubs.Oidc.Issuer`, shipped as a container image): pre-arranged sign-ins for aliased users and roles | 2 |
| `Lamina.Sut.Aspire` | 4 | Start the SUT from an Aspire AppHost in an acceptance profile | 1 |
| `Lamina.Sut.Deployed` | 4 | Use an already-deployed SUT from configuration (the pipeline case) | 1 |
| `Lamina.Sut.Compose` | 4 | Start the SUT with Docker Compose | 5 |
| `Lamina.Runtime` | SUT | Ambient test context from baggage, context carry for in-process queues, controllable `TimeProvider`, safety fence | 2 (correlation), 3 (time) |
| `Lamina.Runtime.AspNetCore` | SUT | Middleware, admin endpoints, cookie-to-baggage bridge | 2 |
| `Lamina.Runtime.Kafka` | SUT | Restore baggage from Kafka headers in consumers; opt-in producer inject | 2 |
| `Lamina.Analyzers` | build | Layering, sleep and wall-clock rules; flows to consumers through `Lamina` and `Lamina.Runtime` | 2 |
| `Lamina.Templates` | build | `dotnet new` templates for a suite and for runtime wiring | 4 |
| `Lamina.Tool` | tooling | `lamina` command: lanes, shards, flake tracking, doctor | 4 |

Messaging drivers for RabbitMQ and Azure Service Bus, a gRPC driver and a living-documentation generator are deliberately later (§13).

---

## 6. Package specifications

### 6.1 `Lamina` (core)

**Spec scope.** Created by the framework adapter before each spec and disposed after it. Holds:

- the test ID (6 lowercase alphanumerics; collision-checked within a run);
- the alias map, both ways, so failures can print `Dune (Dune-k3f9)`;
- remembered state, typed: `scope.Remember(Key.LastOrder, orderRef)`;
- the current channel;
- a DI scope, so DSLs and drivers can be scoped per spec;
- the **spec clock**: a `TimeProvider` that reads real time plus the spec's offset, with a notification when it changes ([Temporal strategies and TimeDsl](https://github.com/LeeSanderson/Lamina/issues/107)).

Lamina mints the test ID; the framework's own test ID isn't used. Core has no test-framework types: it has `LaminaSuite` (the composition root), `LaminaRun` (the run's DI root, SUT and test-ID collision set) and `SpecScope`, and the adapter drives them (§6.2). See [Spec-side wiring: suite, spec scope and DSLs on xUnit v3](https://github.com/LeeSanderson/Lamina/issues/20).

**Aliases.**

```csharp
public sealed class Aliases
{
    public string For(string name);          // "Dune" -> "Dune-k3f9", stable within the spec
    public string Original(string alias);     // reverse lookup for diagnostics
    public string Unique(string prefix);      // fresh one-off value, e.g. order references
}
```

**Channels and driver resolution.** Channels are strings with typed constants the team declares. A capability resolves to the driver registered for the current channel; if there is none, it falls back to the default channel and records that in the test output, so "this spec silently ran on API" can't happen unnoticed. `AddDriver<TCapability, TDriver>(channel)` registers the driver as a keyed scoped service (the key is the channel), plus an un-keyed factory for the capability that reads the spec scope's channel and falls back to the default channel ([Spec-side wiring](https://github.com/LeeSanderson/Lamina/issues/20)).

**`Eventually`.** Lamina's own polling helper, built into core with no third-party dependency. Lamina's packages use it wherever they wait (stub journals, the Kafka probe). DSLs and drivers are encouraged to use it, not required to. It's a scoped service that gets the spec scope by injection, with no `AsyncLocal`. `LaminaDsl` exposes it as a `protected Eventually Eventually` property, and a driver or stub that must wait injects it.

```csharp
// Predicate shape
var order = await Eventually.Until(
    () => api.GetOrderAsync(orderRef),
    o => o.Status == "Confirmed",
    within: TimeSpan.FromSeconds(5),
    because: "the order should be confirmed");

// Assertion shape: the assertion's message becomes the "why" under the last observation
var creates = await Eventually.Until(
    () => stub.CreatesFor(card),
    c => c.Count.ShouldBe(2, "expected a retry"),
    within: TimeSpan.FromSeconds(5),
    because: "the payment should be retried with the same idempotency key");
```

```
Gave up waiting: the order should be confirmed (within 5.0s x 0.2 = 1.0s).
Last observed (attempt 7, 1.01s): {"Id":"254bb…","Status":"Pending","Reason":null}
Observations, oldest first:
  0.0s-0.12s   x3  probe threw HttpRequestException: Response status code does not indicate success: 503 (Service Unavailable).
  0.23s-1.01s  x4  {"Id":"254bb…","Status":"Pending","Reason":null}
Test fudh6d on 'api' · aliases: visa -> visa-fudh6d, Dune -> Dune-fudh6d
```

- Both shapes return the last observed value. There's no void probe: it would have nothing to show as last observed (principle 8).
- A probe that throws is an observation, not a failure: polling continues, and the exception shows if time runs out. `OperationCanceledException` isn't caught.
- Back-off starts at 50 ms and grows ×1.5 to a 500 ms cap, with ±20 % jitter, plus one last probe at the deadline. It runs on the wall clock, from a run-level `TimeProvider`, never the SUT's per-test offset.
- `Lamina:TimeoutMultiplier` (default 1) scales `within` for slow environments, so specs never hard-code allowances. The message shows both figures when it isn't 1.
- Values are compact one-line JSON, truncated at 1,000 characters, with every alias annotated with its original name. Identical consecutive observations collapse into one row, and the history appears only when there's more than one distinct observation.
- The last line, the test ID and aliases, isn't from `Eventually`. The adapter adds it to every failing spec, whatever failed (§6.2).

See [Eventually and failure diagnostics](https://github.com/LeeSanderson/Lamina/issues/21).

**Test-infrastructure DI.** One composition root per suite:

```csharp
public sealed class FolioSuite : LaminaSuite
{
    protected override void Configure(LaminaBuilder b) => b
        .UseSut(sut => sut.Aspire<Projects.Folio_AppHost>("--Profile", "acceptance", "--Units", "commerce,edge")
                          .OrDeployed())
        .ExpectRuntime("web-bff", "payments")    // phase 2 runtime check (§6.7)
        .AddChannel(FolioChannels.Api, isDefault: true)
        .AddChannel(FolioChannels.Web)
        .AddChannel(FolioChannels.Mobile, lane: "mobile")
        .AddDriver<IShoppingDriver, ApiShoppingDriver>(FolioChannels.Api)
        .AddDriver<IShoppingDriver, WebShoppingDriver>(FolioChannels.Web)
        .AddDriver<IShoppingDriver, MobileShoppingDriver>(FolioChannels.Mobile)
        .AddStub<PaymentProviderStub>()
        .AddDslsFromAssemblyOf<ShoppingDsl>();
}
```

Built on `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Configuration`, nothing more. The suite is the one type in the Specs project that names drivers; the phase 2 layering analyzer exempts `LaminaSuite` subclasses.

**Failure evidence** (phase 2). Core defines `IFailureEvidence` (`Task CollectAsync(IEvidenceSink sink)`) and `IEvidenceSink` (`AddFile(name, bytes, contentType)`, `AddText(name, value)`), still with no test-framework types. A source enlists itself in the spec scope only when it has something to report, so collecting never builds services the spec didn't use: a Playwright session enlists when it opens its first context, and every registered stub enlists. A source that throws adds a line to the footer instead of hiding the spec's own failure. The adapter supplies the sink (§6.2). See [Playwright driver and web channel wiring](https://github.com/LeeSanderson/Lamina/issues/62).

**Suite configuration.** Every `Lamina:*` key comes from the Specs project's `appsettings.json`, then a git-ignored `appsettings.local.json`, then environment variables (`Lamina__Sut__Provider=deployed`). Later sources override earlier ones ([SUT providers: Aspire and Deployed](https://github.com/LeeSanderson/Lamina/issues/23)).

### 6.2 Framework adapters and the channel generator (`Lamina.XunitV3`, `.TUnit`, `.NUnit`)

Each adapter does three things:

1. **Lifecycle.** Start or locate the SUT once per run; create the spec scope before each test; dispose it after; attach diagnostics on failure.
2. **Lane metadata.** Emit the framework's own trait or category for lanes (`Lane=mobile`) so ordinary filters can select them.
3. **Channel expansion**, through a source generator shipped in the adapter.

**On xUnit v3** (phase 1; [Spec-side wiring](https://github.com/LeeSanderson/Lamina/issues/20), [Eventually and failure diagnostics](https://github.com/LeeSanderson/Lamina/issues/21), [Proving the phase 1 acceptance criteria](https://github.com/LeeSanderson/Lamina/issues/24)):

- **Run.** `LaminaFixture<TSuite>` is an assembly fixture, registered once with `[assembly: AssemblyFixture(typeof(LaminaFixture<FolioSuite>))]`. It builds the container and starts or locates the SUT (§6.7).
- **Spec scope.** `LaminaSpec<TSuite> : IAsyncLifetime` is the base of every spec class (`FolioSpec : LaminaSpec<FolioSuite>`). It creates the scope in `InitializeAsync` and disposes it in `DisposeAsync`. The constructor can't create it, because xUnit's `GetFixture` is async, so a spec mustn't use DSLs from its constructor; the scope accessor throws and says why.
- **Diagnostics.** `DisposeAsync` writes a footer to the test output on every run: the test ID, the channel, the aliases and any driver-fallback notes. If the test failed, it also throws that footer as an exception, which joins the test's failures, so the footer is in the message for **any** failure: `Eventually`, a plain assertion, or anything else. Accepted cost: xUnit reports an `AggregateException`, so each message appears twice. A custom test framework would avoid that, and was rejected.
- **Failure evidence** (phase 2). When xUnit's `TestState` is Failed, `DisposeAsync` runs the enlisted evidence sources, then writes the footer, then disposes the scope (which closes browser contexts and discards passing specs' traces). The sink calls `TestContext.Current.AddAttachment` and also writes each file under `Lamina:Evidence:Path` (default `TestResults/lamina` under the test project's working directory), one folder per spec named `<test id>/`, because under xUnit's native runner TRX attachments otherwise land in the system temp folder `[spike]`. A web failure adds the current actor's page URL to the footer (`· page: /orders/…`). See [Playwright for .NET on xUnit v3](https://github.com/LeeSanderson/Lamina/issues/52) and [Playwright driver and web channel wiring](https://github.com/LeeSanderson/Lamina/issues/62).
- **Repeat.** A run-level setting, `Lamina:Repeat=N`, off by default, expands each spec at discovery into N cases named `<spec name> [copy k/N]`. Each copy has its own test ID and spec scope, and traits carry over. It proves phase 1's 50-copy criterion (§10).

The spec author writes:

```csharp
[Channels(FolioChannels.Api, FolioChannels.Web, FolioChannels.Mobile)]
public abstract class CheckoutSpecs : FolioSpec
{
    [Fact]
    public async Task OrderIsRejectedAndStockReleasedWhenPaymentDeclined()
    {
        await Catalogue.AddBook(ABook("Dune").WithStock(1));
        await PaymentProvider.WillDecline(card: "amex");

        await Shopping.PlaceOrder(title: "Dune", card: "amex");

        await Shopping.ConfirmOrderRejected(reason: "payment declined");
        await Catalogue.ConfirmStock(title: "Dune", stock: 1);
    }
}
```

Specs reach DSLs through PascalCase properties on the suite's spec base (`protected CatalogueDsl Catalogue => Dsl<CatalogueDsl>();`), one DSL instance per spec. Protected fields would fail CA1051, and couldn't be set in the constructor anyway.

The generator emits one sealed subclass per channel (`CheckoutSpecs_Api`, `CheckoutSpecs_Web`, `CheckoutSpecs_Mobile`), each carrying `[Trait("Channel", "<channel>")]` and the right lane trait. The spec base reads the channel from that trait, so there's no `Channel` override; with no trait, it's the default channel. The generator ships in phase 1, so C1–C3 are written in this form from day one. Every framework already discovers inherited test methods on concrete classes, so no custom discovery is needed. `[spike]` TUnit requires an `[InheritsTests]` attribute on derived classes; the TUnit generator emits it.

The spec class is a plain `public abstract class`, not `partial`: the generator adds nothing to it, and the coding standards reject a `partial` class with one part (MA0204, S2333).

**TUnit discovery.** TUnit's default discovery is its own source generator, and Roslyn generators never see each other's output, so it would find none of the generated channel classes. The TUnit adapter sets `EnableTUnitSourceGeneration=false`, so TUnit discovers by reflection. This costs TUnit's AOT-friendly discovery `[spike]`.

Running one channel locally is a normal filter, but its syntax depends on the framework: `dotnet test --filter "Channel=web"` on xUnit v3 and NUnit, and `dotnet test --treenode-filter "/*/*/*/*[Channel=web]"` on TUnit, which rejects `--filter` `[spike]`.

### 6.3 `Lamina.Dsl`

Small on purpose. DSL methods have no optional parameters (S2360 stays on). The "defaults for everything not mentioned" pattern is a builder the team writes, passed as an argument, plus a helper for the common case. Lamina ships nothing for this ([Spec-side wiring](https://github.com/LeeSanderson/Lamina/issues/20)).

- `LaminaDsl` base class: `Alias`, `Remember` and `Recall`, and the `Eventually` property (§6.1).
- DSLs take their capabilities by primary-constructor injection. `AddDslsFromAssemblyOf<T>()` registers each one as scoped, builds it with `ActivatorUtilities` and then attaches the spec scope, so team DSLs never pass the scope to a base constructor. A DSL over a stub takes the team's typed stub directly: stubs don't vary by channel, so they aren't capabilities.
- `[ArrangementDsl]` (phase 2) pins a whole DSL to the default channel ([Arrangement pinning](https://github.com/LeeSanderson/Lamina/issues/56)):
  - A spec tells arrangement from behaviour by which DSL a step calls. A domain area with both kinds of step is **split** into an arrangement DSL (setup, plus checks the spec's channel needn't make) and an actor DSL that follows the channel. In Folio, catalogue setup and `ConfirmStock` stay in the pinned `CatalogueDsl`, and C8's staff price override is the actor DSL `PricingDsl`. Rejected: pinning per capability (the spec can't see which steps are pinned) and a per-spec opt-out (every spec has to think about channels).
  - When Lamina builds an `[ArrangementDsl]`, each constructor parameter whose type is a registered capability resolves to the default channel's keyed driver, bypassing the fallback. Other parameters (typed stubs, services) resolve as usual. On the default channel the attribute changes nothing, and a DSL over stubs only needs none.
  - A pinned capability with no driver on the default channel fails the run at start, before readiness, naming the DSL, the capability and the channel.
  - The pin always targets the default channel; there's no channel argument. Pinned resolutions add no footer note; fallback notes stay for actor DSLs.
  - Arrangement signs in as its own **arranging user**, never as the spec's actor, so `Shopping.AsStaff(...)` before `Catalogue.AddBook(...)` disappears from specs. On the default channel, pinned and actor DSLs share scoped driver instances, so the arrangement's session must not overwrite the actor's. In Folio, each spec gets an arranging user `arranger` with role `staff` and its own cookie-jar session, signed in lazily on the arrangement DSL's first call ([Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60)).
- **External-party DSLs** (phase 2) speak for a party on the far side of a boundary: `PaymentProvider`, `Publisher.ChangesPrice(...)`, `Fulfilment.ConfirmOrderReceived(...)` in the Commerce suite, `Commerce.CompletesOrder(...)` in the Fulfilment suite. They have no channel and aren't pinned. One over a stub takes the typed stub. One over Kafka or a plain HTTP push takes an interface declared in the suite's Dsl project (`IOrderEventsProbe`, `IOrderEventsFeed`, `IPublisherFeed`) whose methods take domain arguments and return small DSL-side types, never wire records. The Drivers project implements it and registers it as a plain scoped service, not keyed by channel. That avoids a Dsl→Drivers reference and keeps `Lamina.Drivers.*` out of DSL projects (LAM001). See [Lamina.Drivers.Kafka API](https://github.com/LeeSanderson/Lamina/issues/63) and [Sharing code between the Commerce and Fulfilment suites](https://github.com/LeeSanderson/Lamina/issues/69).
- `TimeDsl` (phase 3), the built-in, domain-neutral time vocabulary, reached like any DSL (`protected TimeDsl Time => Dsl<TimeDsl>();`). `Time.Is(DateTimeOffset)` sets the spec clock's "now", earlier or later, any number of times. `Time.Advance(TimeSpan)` moves it forward and refuses zero or a negative span. Both set an offset, not a frozen instant, so time keeps flowing. Both move the spec's own offset (§6.6). `MoveTo` was dropped as a duplicate of `Is` ([Temporal strategies and TimeDsl](https://github.com/LeeSanderson/Lamina/issues/107)).

```csharp
[ArrangementDsl]
public sealed class CatalogueDsl(ICatalogueDriver driver) : LaminaDsl
{
    public Task AddBook(string title) => AddBook(new BookBuilder(title));

    public Task AddBook(BookBuilder book) =>
        driver.AddBook(Alias(book.Title), book.Stock, book.Price);

    public Task ConfirmStock(string title, int stock) =>
        driver.ConfirmStock(Alias(title), stock);
}

// In a spec: the common case, then an uncommon one.
// ABook(...) returns the team's BookBuilder { Title, Stock = 10, Price = 9.99m }.
await Catalogue.AddBook("Dune");
await Catalogue.AddBook(ABook("Dune").WithStock(1));
```

### 6.4 Drivers

**`Lamina.Drivers.Http`.** Gives drivers `HttpClient`s that are named by SUT endpoint, add the correlation baggage to every request, and use the configured timeout multiplier. Includes ProblemDetails parsing and JSON helpers. This package is thin, because .NET 10's default propagator already speaks W3C baggage `[official docs]`. In phase 1 it also minted test JWTs (`TestJwt`) for Folio's api driver. Phase 2 deletes `TestJwt` and its tests: the api driver signs in through the real code flow instead ([Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60)). Phase 2 adds a cookie-jar session: an `HttpClient` with a cookie container per user, whose requests carry the extra baggage entry `lamina.user=<alias>` that pre-arranged sign-ins key on (§6.5).

**`Lamina.Drivers.Playwright`** (phase 2; [Playwright for .NET on xUnit v3](https://github.com/LeeSanderson/Lamina/issues/52), [Playwright driver and web channel wiring](https://github.com/LeeSanderson/Lamina/issues/62)). It uses `Microsoft.Playwright` (MIT) directly, not its xUnit v3 base classes, which pool one browser per running test, close a browser after any failure and can't be mixed with `LaminaSpec` `[spike]`.

- **Browser.** One Chromium browser per run, a run-level service launched the first time a context is needed, so a run of only api specs never starts it. No pool, no launch at run start; "one browser per worker" has no meaning on xUnit v3. If the browser isn't installed, the launch fails with one message giving the `playwright.ps1 install` command; Lamina never installs browsers. Chromium only in phase 2.
- **Contexts.** One browser context per signed-in actor, not per spec, because each actor's sign-in carries its own `lamina.user` and C8 has two actors. The latest context is the current actor; earlier ones stay open until the spec scope is disposed. A context costs 6–16 ms `[spike]`.
- **Correlation**, by two routes. Extra HTTP headers on every context: `baggage: lamina.test=<id>,lamina.user=<alias>`. And a `lamina-test` cookie, set with `AddCookiesAsync` on the origin of the context's base endpoint before the first navigation, which covers older branded Chrome and requests to another origin, where a `baggage` header would trigger a CORS preflight. On bundled Chromium the headers reach page loads, `fetch` and WebSocket handshakes `[spike]`. The runtime turns either into baggage.
- **API.** `builder.AddPlaywright()` registers the browser and a scoped `BrowserSessions`. `BrowserSessions.OpenAsync(endpoint, user)` returns a plain Playwright `IPage` after creating a context whose base URL is the endpoint, adding the headers and cookie, starting tracing, applying timeouts and enlisting as failure evidence. No wrapper over `IPage`, no page-object base class, and no selector helpers: Playwright's `GetByTestId` already uses `data-testid`, and page logic stays inside the driver by convention.
- **Timeouts and headed runs.** Playwright's default action and navigation timeouts are scaled by `Lamina:TimeoutMultiplier`. `Lamina:Playwright:Headless` (default true) lets a developer watch a run.
- **Failure evidence.** For each context: `trace-<alias>.zip` (screenshots, snapshots, sources), `screenshot-<alias>.png` of its current page, and the page URL. Tracing starts per context and the trace is saved only on failure; a passing spec's trace is discarded (about 10 ms) `[spike]`. There's no option to keep traces from passing specs.

**`Lamina.Drivers.Appium`.** Session pool per device type. Passes the test ID as a launch argument that the app's acceptance build reads and forwards as baggage. Readiness checks for emulators.

**`Lamina.Drivers.Kafka`** (phase 2; [Kafka probe mechanics](https://github.com/LeeSanderson/Lamina/issues/54), [Lamina.Drivers.Kafka API](https://github.com/LeeSanderson/Lamina/issues/63)). Built on Confluent.Kafka 2.16.0, not the 4.4.0 alpha that shares its package ID.

- **Registration.** `builder.AddKafka("kafka", k => k.Probe("folio.commerce.orders"))` names the SUT connection string (§6.7), declares the probe topics up front, and sets the JSON options and the `occurred-at` header name (default `occurred-at`). The connection string becomes required, and a declared topic that doesn't exist fails the run at start, naming the topic.
- **One probe consumer per run.** A run-start hook takes the declared topics' end offsets with `QueryWatermarkOffsets`, assigns from them (manual `Assign`, random `group.id`, auto-commit off, `auto.offset.reset=earliest`) and starts a background loop. Never `Offset.End` or `latest`: both resolve lazily and lose messages produced straight after `[spike]`. The loop buffers every record by the `lamina.test` value in its `baggage` and counts records with no test ID per topic. A fatal reader error is kept and rethrown from every later `ExpectAsync`. One producer per run. Both are disposed when the run ends.
- **`SutKafka`**, the scoped, one-per-spec service (named after `SutHttpClients`; Kafka isn't a channel, so it isn't a driver).
- **`PublishAsync<T>(topic, key, message, headers?, at?)`**, plus a raw-bytes overload. System.Text.Json with the registered options. It writes a W3C `baggage` header with `lamina.test` only, no `traceparent` and no secret. `at:` sets only the `occurred-at` header (ISO 8601 `"O"`); Lamina never backdates the broker timestamp in phase 2, because backdated records are deleted at the next retention check `[spike]`. Other headers (Folio's `event-type`, `event-id`) come from the caller. `acks=all` with idempotence, awaiting the delivery report. Publishing to a probed topic throws, so spec-published records never match the spec's own probe.
- **`ExpectAsync<T>(topic, match, within, because)`** returns `KafkaRecord<T>` (`Key`, `Value`, ordered `Headers` with `Header(name)`, `Partition`, `Offset`, `Timestamp`). It polls the spec's slice of the buffer through `Eventually`, filtering by test ID before deserialising (STJ by default, overridable per call). An undeclared topic throws at once, naming the fix. There's no `ExpectNone` and no assertion overload: `match` finds the record and the DSL asserts on it, so "never emitted" fails as a timeout and "wrong total" fails at once. Records that aren't a `T` don't match and are listed as such.
- **Diagnostics.** On timeout, the failure lists every record on that topic for this test ID (key, headers, truncated value, why it didn't match), then one hint line when records have arrived with no `lamina.test` baggage: correlation may have been lost before produce (§6.8).
- Specs never see it: Folio reaches it through external-party DSLs over interfaces (§6.3).

**Reading baggage.** Anything in Lamina that reads the test ID or offset from baggage parses it as W3C baggage, never as a string: the format allows optional whitespace around `=` and `,`, and real propagators produce both spellings `[spike]`. From phase 2 there's one parser: core's public `LaminaBaggage` holds the key and a W3C parse (the BCL `DistributedContextPropagator`, joining repeated `baggage` headers with `,`), used by `Drivers.Http`, `Stubs`, the Kafka probe and the runtime check. `Lamina.Runtime` keeps its own copy of the key, because a SUT never references the test-side core ([Lamina.Runtime correlation](https://github.com/LeeSanderson/Lamina/issues/57)).

### 6.5 External system stubs (`Lamina.Stubs`, `.WireMock`, `.Oidc`)

The abstraction exists for three behaviours WireMock doesn't give on its own:

1. **Alias-keyed rules.** A rule always matches on an aliased value in the request (a card token, a customer reference), so parallel specs never see each other's rules. A guard enforces it: every rule and journal query must contain the spec's test ID, which any alias does, or it throws at once and says why. Rules never key on baggage, because principle 5 ("Black box first") says stubs must work against a SUT with no runtime. Folio's C3 retry worker, for one, still runs without baggage: it's a hop the runtime doesn't reach unless the SUT stores a snapshot ([Lamina.Runtime correlation](https://github.com/LeeSanderson/Lamina/issues/57)).
2. **Per-test journals.** "What did the payment provider receive?" returns only this spec's requests. One request description serves both the rule's matcher and the journal query, so what was stubbed and what's asked can't drift apart. The journal is never cleaned: aliased keys keep specs apart. From phase 2 every registered stub (each `AddStub<T>`, not only those the spec touched) attaches its journal to a failing spec as `<resource>-journal.json` failure evidence (§6.1): the requests whose URL, body or `baggage` header contains the test ID, one server-side query per field, de-duplicated, oldest first. That's a diagnostic, not a rule, so reading baggage here doesn't break the rule above, and an uncorrelated request such as C3's retry still shows when its body holds an aliased value ([Playwright driver and web channel wiring](https://github.com/LeeSanderson/Lamina/issues/62)).
3. **Per-test cleanup.** On dispose, a spec removes only the rules and scenarios it created, deleting its rules by their IDs in one call. An empty ID list is never sent, because an empty-bodied delete wipes every rule. Nothing global is ever reset.

See [Stub abstraction over WireMock](https://github.com/LeeSanderson/Lamina/issues/22) and [WireMock.Net capabilities](https://github.com/LeeSanderson/Lamina/issues/19).

**Packages.** `Lamina.Stubs` is backend-neutral. It has `LaminaStub` and the `AddStub<T>()` builder extension; core knows nothing about stubs. A stub names its SUT endpoint by overriding `Resource` (e.g. `payment-provider`), so `AddStub<T>()` takes no name. Stubs are scoped, one per spec, and take collaborators by constructor injection like DSLs. `Lamina.Stubs.WireMock` adds `WireMockStub`, which drives WireMock's admin REST API with raw HTTP and its own System.Text.Json model, not `WireMock.Net.RestClient` (RestEase plus Newtonsoft). The same code drives a container or an in-process server.

**Team stubs.** Teams write a typed stub class per external system on top of this, e.g. `PaymentProviderStub.WillDecline(card)`. That class is domain-aware, so it belongs to the team, not to Lamina. Lamina's building blocks are **protected**, so DSLs and specs never see WireMock words: `When(request).Respond(...)`, `Journal(request)`, `Default(id, request, response)` and the faults below.

**Faults**, named for what really happens:

- `WillFail(status, times)` answers `status` N times, then falls through to the spec's other rules or the run default.
- `WillAnswerEmpty(status, times)` and `WillAnswerMalformed(status, times)` answer with the status and an empty or garbage body. Folio's C3 "the answer was lost" is `WillAnswerEmpty(201, 1)`. It's instant, and the journal sees the request at once.
- `WillTimeOut()` and `WillDelay(d, then)` hold the answer back. A timeout costs a full client timeout, and WireMock.Net journals a delayed request only when the delay ends, so it's invisible to the journal during the wait `[spike]`.
- There's no connection-drop fault, because WireMock.Net has none `[spike]`.

**Run-level defaults.** A team stub's `InstallDefaults()` runs once per run, after the SUT is ready and before any spec, through a run-start hook (§6.7). It posts its rules under fixed IDs, so a rerun against a long-running `aspire run` replaces them. Defaults can't wait for first use: in C2, the SUT calls the provider before the spec touches the stub. Priorities: faults 1, spec rules 5, run defaults 1000.

**Callbacks.** Several external systems call the SUT back (payment webhooks, carrier tracking). Lamina sends the callback from the test process: `SendWebhook(endpoint, path, body)` posts to a SUT endpoint with the spec's baggage. So a spec can say `PaymentProvider.ConfirmsPayment(card: "visa")`: the team stub waits through `Eventually` for an accepted create for that card in the journal, then sends the webhook with values taken from it.

**`Lamina.Stubs.WireMock`** pins the WireMock container image tag with `WithImageTag`. `WireMock.Net.Aspire` defaults to an unpinned `:latest` image, so start-up time and behaviour could change without a code change `[spike]`. The image also lags NuGet (`latest` was 2.30.0 when NuGet had 2.31.0) `[spike]`, so an integration test checks the admin client against the pinned image.

**`Lamina.Stubs.Oidc`** (phase 2; [A minimal OIDC issuer for tests](https://github.com/LeeSanderson/Lamina/issues/53), [Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60)). Two parts, so no issuer dependency reaches users' test projects:

- **`Lamina.Stubs.Oidc.Issuer`**, an ASP.NET Core host built from scratch on Microsoft.IdentityModel (MIT), shipped as a container image with no in-process mode. Duende IdentityServer is out: its licence forbids redistribution `[spike]`. OpenIddict (Apache-2.0) was the fallback and wasn't needed. In phase 2 Folio's AppHost runs the issuer from source with `AddProject`; publishing the image waits for phase 5. It supports discovery and JWKS; `/authorize` with code, S256 PKCE and `form_post`; `/token` with `authorization_code`; and `end_session` with `id_token_hint` and a checked `post_logout_redirect_uri`, keeping no server session. Tokens are signed with an RSA key generated in memory at start-up, which the SUT trusts through discovery and JWKS, so there's no shared key. It serves plain HTTP. Clients (`client_id`, secret, exact redirect URIs) are configured by the AppHost at start-up, never per test, and a mismatch fails with an error naming it. No refresh grant until phase 3.
- **`Lamina.Stubs.Oidc`**, a thin client: `OidcStub : LaminaStub` drives the issuer's admin API with raw HTTP. The admin API needs the `Lamina-Secret` header (§6.8); the protocol endpoints stay open.
- **Pre-arranged sign-in.** `OidcStub.WillSignIn(alias, roles, claims?)` registers `(testId, alias) → roles/claims`, under the usual alias guard and per-test cleanup. Each session (a Playwright context or a cookie-jar `HttpClient`) carries the extra baggage entry `lamina.user=<alias>`, and `/authorize` approves at once when the `(testId, user)` pair is registered, otherwise it shows an error page. No login UI and no SUT change. The id token carries `sub` and `name` (the alias), `email` (`<alias>@folio.test` by default) and one `role` claim per role; `claims` can override or add.
- **Journal.** The issuer records its `/authorize` and `/token` attempts by test ID with their outcomes and serves them through the admin API, so `OidcStub` attaches `<resource>-journal.json` like any stub ([Phase 2 package test strategy](https://github.com/LeeSanderson/Lamina/issues/66)).
- A test-only grant for real bearer APIs waits for phase 4 (Mobile BFF). The password grant is never offered `[spike]`.

### 6.6 Time and temporal isolation (`Lamina.Dsl` `TimeDsl`, `Lamina.Runtime`)

Three strategies, from most to least preferred. They're concepts for the docs, not API: effective-date operations and event backdating work through the team's domain DSLs (an "as at" job, an import, `at:` on an injected event), and `TimeDsl` means a per-test offset. There's no declaration: no `[Temporal(...)]` and no suite default ([Temporal strategies and TimeDsl](https://github.com/LeeSanderson/Lamina/issues/107)). A fourth, moving a shared clock, was cut ([Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111); see below). A spec may mix strategies: L5 injects events and moves its offset.

| Strategy | How it works | Needs runtime? | Lane |
|---|---|---|---|
| **Effective-date operations** | The domain accepts historic data through real interfaces: imports, corrections, jobs run "as at" a date | No | Parallel |
| **Event backdating** | Publish upstream events with a historic `occurred-at` header into the context's inputs | No | Parallel |
| **Per-test offset** | The spec's time offset travels as baggage; the SUT's `TimeProvider` applies it per request and per message | Yes | Parallel |

**No shared clock; scheduled work** ([Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111)). Lamina doesn't move a global clock and ships no scheduler. A moved clock fires a schedule only if the scheduler reads it, notices the jump, and fires again after the clock moves back. None of the .NET schedulers checked does all three: Quartz.NET comes closest but keeps its stored fire time after a backward jump, and Hangfire, NCronJob, Coravel, TickerQ and the Azure Functions timer can't be driven without heavy glue or a fork ([ADR 0012](docs/adr/0012-no-scheduler-document-workarounds-for-external-scheduler-libraries.md)). A shared clock would also force those specs into a serial lane. Work that no request or event reaches is tested through the domain instead:

- **The job's logic is a domain operation that takes an effective date.** The scheduler's job is a thin shim that calls it with the time of its scheduled slot, not "now".
- **A team-owned endpoint runs the same operation "as at" a date**, for operations staff re-running a missed or failed run, and for specs. The spec's baggage reaches it like any request, so its output is correlated (S3).
- **The schedule lives in configuration** (cron expression and time zone), and a unit test asserts its next occurrences, including DST and month and year boundaries: after 2026-12-31T23:59Z comes 2027-01-01T00:00 Europe/London.
- **Durations** such as retry back-offs are shortened by configuration (Folio's acceptance profile uses 50 ms), not by moving a clock.
- **An "as at" run** must be safe to run concurrently with itself and again for the same effective date, because parallel specs trigger it. It may act on all data; anything it sends out about a subject (an email, an event) carries that subject's stored context (context carry), not the triggering spec's.

**Workers that serve every spec** ([Loyalty's technical shape and its suite](https://github.com/LeeSanderson/Lamina/issues/115)). A poller, a dispatcher or a batch run serves every spec at once, so it has no test context of its own, and no trigger could give it one: a single context is wrong for the other specs' subjects, and one clock for all of them is the cut shared clock.

- Anything it does about a subject carries that subject's stored context. Loyalty's statement rows copy the member's context from their latest purchase.
- An instant it stores in order to compare later is stamped on the clock that will compare it: its own, outside any restored context. Otherwise a row stamped under a spec's offset is compared on real time, and under `+P730D` it falls due two years late. Notifications writes a new outbox row as due now (`NextAttemptAt` null) and computes each back-off after the row's snapshot is disposed.
- An offset never shortens a wait. Retry and back-off timing is tested by shortening durations in configuration (F2), or by a unit test on `FakeTimeProvider`.

`user-docs/` gives one row per scheduler (Quartz.NET 3 and 4, Hangfire, Coravel, TickerQ, NCronJob, Cronos plus a `BackgroundService`, the Azure Functions timer): where the shim gets the effective date, how to unit-test the schedule, how that host exposes the endpoint (for Functions, an HTTP-triggered function) and its caveats (Hangfire's storage and LGPL, TickerQ's commercial licence from 10.5.0, NCrontab's lack of time zones, `WEBSITE_TIME_ZONE` on Linux Consumption plans, and Quartz.NET 4's reading of the DI `TimeProvider`: a trigger built inside a request, such as `StartNow()`, is computed on the spec's offset clock, so a spec at `+P730D` schedules it two years out; Folio's endpoints insert run rows instead).

**The spec clock on the test side.** The spec clock and the offset live on `SpecScope` in core `Lamina`; `TimeDsl` writes them. Once a spec has called `Time.Is` or `Time.Advance`, every path that sends `lamina.test` also sends `lamina.offset` (an ISO 8601 duration), read per send: `SpecBaggageHandler` (typed clients, sessions, the publisher push, and arrangement DSLs, which share the spec's scope), `SutKafka.PublishAsync` and `LaminaStub.SendWebhook`. Before that, the wire is unchanged and the SUT sees real time. Open Playwright contexts subscribe to the spec clock's change notification, and `Time` awaits them: each calls `SetExtraHTTPHeadersAsync` and sets the `lamina-offset` cookie before `Time` returns. Times written into payloads come from the spec clock by explicit argument: `SutKafka`'s `at:` has no default, and Folio's feeds and stubs pass `Scope.Clock.GetUtcNow()`.

- **Not retroactive.** A change of offset applies to later sends only. Work already inside the SUT (a message being consumed, a queued booking, an outbox row) keeps the offset it left with. `Time` doesn't wait for the SUT to go quiet, so a spec that needs "earned, then 29 days later" confirms the earning before it advances. Documented, not enforced.
- **Refused without the runtime.** `Time.Is` and `Time.Advance` fail at once unless the suite calls `.ExpectRuntime(...)` and the run-start runtime check passed, with a message naming both ways forward: add the runtime check, or express time through the domain.
- **Real time test-side.** `Eventually` and stub journals stay on real time. The diagnostics footer adds `· offset: P730D` when the spec moved time.

**`LaminaTimeProvider : TimeProvider`.** Registered by `Lamina.Runtime` with `Replace` in place of `TimeProvider.System`, only when the runtime is enabled; when disabled nothing is registered. `GetUtcNow()` returns system time plus the per-test offset, if any. It reads the per-test offset from `lamina.offset` in `Baggage.Current` on every call (the canonical store, ADR 0005), parsed through a one-entry cache keyed by the string. A value that fails to parse there counts as no offset, so `GetUtcNow` never throws; entry points have already validated it (§6.8). `GetTimestamp` stays real, timers keep real durations (the base `CreateTimer`), and `LocalTimeZone` is the system's ([TimeProvider timers when the clock jumps](https://github.com/LeeSanderson/Lamina/issues/105); [Per-test offset in Lamina.Runtime](https://github.com/LeeSanderson/Lamina/issues/109)).

**Where per-test time can't reach.** `[reasoning]` Anything that reads time outside the application's `TimeProvider` won't see a per-test offset. The plan documents these explicitly and the demo shows the workaround for each:

- **Redis TTLs** expire on real time. Folio stores `fetchedAt` with cached values and checks freshness with `TimeProvider`. Never compute an absolute expiry (`EXPIREAT`) from `TimeProvider`: under a forward offset the key lives far too long, and under a backward one it's deleted at once `[spike]`. A relative TTL is only a real-time memory bound.
- **Database `now()` defaults.** Folio sets timestamps in application code.
- **Kafka broker timestamps.** Consumers use the `occurred-at` header, not broker time. Never set the message timestamp from `TimeProvider`: the broker rejects timestamps more than 1 hour ahead by default, and a backdated record forces a segment roll and is deleted at the next retention check, within 5 minutes by default `[spike]`. So `Lamina.Drivers.Kafka`'s `at:` sets only `occurred-at` (§6.4), and Folio never sets the broker timestamp ([Kafka probe mechanics](https://github.com/LeeSanderson/Lamina/issues/54)).
- **Token lifetimes.** `[spike]` Cookie authentication honours the DI `TimeProvider` (every ASP.NET Core handler takes one since .NET 8). JWT bearer and OIDC lifetime validation don't: they delegate to Microsoft.IdentityModel, whose `TimeProvider` is internal, so they run on real time. The workaround is a custom `TokenValidationParameters.LifetimeValidator` that reads the app's `TimeProvider`, but only for tokens issued on the offset clock, such as those from `Lamina.Stubs.Oidc`. Tokens from a real identity provider keep real-time validation. Under Folio's cookie BFF (phase 2), session lifetime follows the cookie handler's `TimeProvider`, so the workaround matters only for bearer-API expiry. Phase 2 has no refresh: a session lasts as long as its cookie. The refresh grant, the BFF's token refresher under an offset, and the `LifetimeValidator` move to phase 3 ([Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60)).
- **In-process queues and hosted services.** Work handed to a `Channel` and drained by a `BackgroundService` runs in the worker's own execution context, so it loses the offset **and the test ID** `[spike]`. `Lamina.Runtime` provides **context carry**: `LaminaTestContext.Capture()` on enqueue, `snapshot.Restore()` on dequeue (§6.8). The snapshot round-trips as a W3C baggage string, so a stored row can carry it across a restart. Folio's Fulfilment booking queue and Notifications' outbox rows use it (§7.1).
- **Browser clock.** `[reasoning]` Blazor WebAssembly code that reads the clock runs on the browser's real time; baggage never reaches it. Render times the server sends, or set the browser clock per context with Playwright's clock API. Blazor WebAssembly's `DateTime`, `TimeProvider.System`, timers and thread pool all run on the browser's `Date.now()` and `setTimeout`, so Playwright's clock reaches them: call `SetFixedTimeAsync` or `SetSystemTimeAsync` (UTC) before the first navigation; never `PauseAtAsync` (it freezes Blazor), and never `FastForwardAsync` across a jump (it fires in-flight `HttpClient` timeouts) ([Playwright's clock API and Blazor WebAssembly](https://github.com/LeeSanderson/Lamina/issues/106)). No phase 3 spec needs it, so `TimeDsl` doesn't touch the browser clock.
- **Schedulers.** A schedule fires on real time whatever the spec's offset. Tested through the domain: see "No shared clock; scheduled work" above.
- **Long-lived work started inside a request.** `[spike]` Timers and `Task.Run` capture the execution context, so a timer created on first use, a lazily started singleton or a cache refresher keeps the first spec's test ID and offset for as long as it runs. Documented, not guarded: an analyzer can't tell long-lived work from request-scoped work, and suppressing flow in `CreateTimer` would miss `Task.Run` and strip request-scoped callbacks. The fix is to start such work at host start-up, or create it inside `using (TestContextSnapshot.Empty.Restore())` or `ExecutionContext.SuppressFlow()`.
- **Shared singletons that store instants.** `[spike]` Polly's circuit breaker stores its break-until instant from the DI `TimeProvider`, so a breaker opened under `+P730D` blocks every other spec for about 730 days. Documented, not worked around: `AddLaminaRuntime` doesn't rewire resilience pipelines. Folio's fault specs (C3, F2) hit clients with no resilience pipeline, so no breaker opens under an offset; a spec that faults an internal service would need to revisit this.

Analyzer rule LAM004 (§6.9) catches direct wall-clock reads in SUT code.

### 6.7 System under test (`Lamina.Sut.*`)

```csharp
public interface ISystemUnderTest : IAsyncDisposable
{
    Uri Endpoint(string name);                 // "web-bff", "payments", "payment-provider"; an unknown name throws, listing the known ones
    string ConnectionString(string name);      // phase 2: "kafka"; non-HTTP resources
    IReadOnlyCollection<string> ConnectionStringNames { get; }  // phase 2; checked at run start like endpoints
    IReadOnlyDictionary<string, string> Metadata { get; }  // provider, versions, environment
    Task WaitUntilReadyAsync(CancellationToken ct);
}

public interface ISutProvider                  // "start or locate"; called once per run
{
    Task<ISystemUnderTest> StartAsync(CancellationToken ct);
}

public interface IRunStartHook                 // after readiness, before any spec; e.g. stub defaults
{
    Task OnRunStartAsync(ISystemUnderTest sut, CancellationToken ct);
}
```

See [SUT providers: Aspire and Deployed](https://github.com/LeeSanderson/Lamina/issues/23).

**Choosing the provider.** `Lamina:Sut:Provider` names it: `aspire` or `deployed`. Each package registers a named provider (`.Aspire<T>(args)`, `.OrDeployed()`, or `.Deployed()` for a team without Aspire), and neither package references the other. With only one provider registered, it's the default; with Aspire registered, `aspire` is. Nothing is inferred from which configuration is present. A name that isn't registered fails the run with a message listing the ones that are.

- **`Lamina.Sut.Aspire`.** Starts the AppHost through `DistributedApplicationTestingBuilder` `[official docs]`, passing the suite's arguments straight through. Lamina doesn't know the AppHost's conventions, so Folio passes `--Profile acceptance`. In that profile the AppHost swaps every external system for a WireMock or OIDC stub container and, from phase 2, enables the runtime packages through configuration. Because Aspire testing is closed-box `[official docs]`, all substitution happens in the AppHost, which suits the model: the SUT really runs as separate processes. An endpoint name is an Aspire resource name, resolved to that resource's `http` endpoint. A connection string (phase 2) is resolved with `GetConnectionStringAsync` while the run starts, and cached; Aspire's Kafka resource exposes only a `tcp` endpoint `[spike]`. Ports are random, so it can run while an `aspire run` is going.
- **`Lamina.Sut.Deployed`.** Reads `Lamina:Sut:Deployed:Endpoints:<name>` (URLs, named like the Aspire resources), `Readiness:<name>` (a path polled until it answers 2xx), `ConnectionStrings:<name>` (phase 2) and `Metadata:*`. A needed endpoint or connection string that's missing fails the run at once ([Lamina.Drivers.Kafka API](https://github.com/LeeSanderson/Lamina/issues/63)). A name with no readiness path isn't checked; there's no `/health` default, because the service-defaults template maps it only in Development. This is the pipeline mode: deploy with the real deployment mechanism, then point the suite at it. It's also the fast local loop: keep `aspire run` going and set `Lamina__Sut__Provider=deployed`, rather than starting the system per run.
- **`Lamina.Sut.Compose`.** Later, for teams not on Aspire.

`[spike]` The acceptance profile of the phase 0 skeleton (Kafka, Postgres, Redis, a WireMock stub and three services) is healthy in 22–23 s on a fresh GitHub-hosted runner with no images present, and in 5–13 s warm. So `Sut.Aspire` per run is the default in CI, and `Sut.Deployed` against `aspire run` is a convenience, not a necessity. Don't cache container images in CI: pulling them is faster than restoring a cache.

**Readiness.** In phase 1, `Sut.Aspire` waits until every resource is healthy, through Aspire's resource notifications, and `Sut.Deployed` polls its configured paths. `Lamina:Sut:ReadyTimeout` defaults to 120 s for Aspire and 60 s for Deployed, scaled by `Lamina:TimeoutMultiplier`.

**Runtime check** (phase 2; [Lamina.Runtime correlation](https://github.com/LeeSanderson/Lamina/issues/57)). Built once in core and opt-in: `.ExpectRuntime("web-bff", "payments")`. A suite against a black-box SUT names nothing and the check doesn't run. It runs after `WaitUntilReadyAsync` and before run-start hooks, under the same `ReadyTimeout`, retrying probes until they answer. Each named endpoint gets a header probe and a cookie probe to `GET /_lamina/echo` with `lamina.test=readiness-<guid>`. A failure gives one line per service: 404 means the runtime isn't enabled or mapped, 401 means the secret doesn't match, and a missing or wrong ID means baggage was lost. The run-start line lists the services checked, and their time counts toward time-to-ready. Suites name only endpoints they already address (Commerce: `web-bff` and `payments`; Fulfilment: `fulfilment` and `notifications`); inner services are proved by the specs, such as C7 through Ordering's produce. From phase 3 time control is always part of the check, not a separate opt-in: both probes also send `lamina.offset=P1000D`, and a service passes only when the echo's `timeProvider` is `LaminaTimeProvider`, its `offset` is `P1000D`, and `utcNow − systemUtcNow` is within 1 s of it (both read on the server, so clock skew doesn't matter). The added failure lines: `time control off: TimeProvider is SystemTimeProvider. Call AddLaminaRuntime after AddServiceDefaults.`, `offset lost: sent P1000D by cookie, service saw none.` and `offset not applied: LaminaTimeProvider returned real time.` ([Per-test offset in Lamina.Runtime](https://github.com/LeeSanderson/Lamina/issues/109)).

**Run start and failure.** The adapter builds DI, calls `ISutProvider.StartAsync`, waits for readiness, runs the runtime check if the suite asked for one, then runs every `IRunStartHook` in turn. If any step throws, every spec fails with that one error; under Aspire, the message names each unhealthy resource with its state and its last ~20 log lines. Start-up is never retried. Teardown disposes in reverse order; Deployed does nothing. One diagnostic line at run start gives the provider, each endpoint name and URL, the metadata and the time to ready. Under Aspire, Lamina also logs the teardown time.

### 6.8 Runtime packages (inside the SUT)

```csharp
// Program.cs of every Folio service
builder.AddLaminaRuntime();  // on IHostApplicationBuilder: inert unless Lamina:Runtime:Enabled = true
...
app.UseLaminaRuntime();      // first in the pipeline, before authentication; no-op when disabled
app.MapLaminaEndpoints();    // maps nothing when disabled
```

`builder.AddLaminaRuntime()` takes the whole builder, not just `Services`, because the fence needs the environment. Phase 2 is correlation only; per-test time arrives in phase 3. The design is on [Lamina.Runtime correlation](https://github.com/LeeSanderson/Lamina/issues/57).

**Where the test context lives.** In OpenTelemetry's `Baggage.Current`, mirrored onto `Activity.Current` when there is one. Every place Lamina sets the context writes both, so `Lamina.Runtime` depends on `OpenTelemetry.Api` (Apache-2.0). Aspire's Kafka producer writes `baggage` from `Baggage.Current`, not `Activity.Baggage`, so baggage set only on the `Activity` is dropped on produce `[spike]` ([ADR 0005](docs/adr/0005-test-context-lives-in-opentelemetry-baggage.md)).

When enabled:

- **Inbound context.** Reads `lamina.test` (and, from phase 3, `lamina.offset`) from W3C baggage. If ASP.NET Core didn't extract the `baggage` header, which happens when no OpenTelemetry listener is registered, the middleware parses it itself with the BCL W3C propagator. A cookie bridge in every service turns the `lamina-test` cookie into the same context (`lamina-offset` waits for phase 3); the `baggage` header wins over the cookie. Outbound propagation needs the SUT's own OpenTelemetry tracing, a documented prerequisite; Lamina registers no `ActivityListener`. From phase 3 the offset is an ISO 8601 duration (`P730D`, `-PT15M`): an offset rather than an absolute time, so time keeps flowing within a spec, and it needs no escaping in baggage `[spike]`. Only day and time forms are accepted (`[-]P[nD][T[nH][nM][n.nS]]`); `Y` and month `M` are refused because `XmlConvert` reads them as 365 and 30 days, not calendar units. The magnitude is bounded to ±100 years so adding it to system time can't overflow. The context comes from **one source as a whole**: the ambient context, else the `baggage` header if it carries `lamina.test` or `lamina.offset`, else the `lamina-test` and `lamina-offset` cookies read together, so a stale cookie never mixes with a header. A bad value over HTTP, header or cookie, gets a **400** problem details naming `lamina.offset`, the value and the accepted form. `lamina.offset` without `lamina.test` is honoured ([Per-test offset in Lamina.Runtime](https://github.com/LeeSanderson/Lamina/issues/109)).
- **Logging scope.** A `TestId` `ILogger` scope opens wherever Lamina sets the context (the middleware, the Kafka restore, context carry), only when a test ID is present.
- **Time** (phase 3). Registers `LaminaTimeProvider`. It **replaces** any existing `TimeProvider` registration, because service defaults have usually registered `TimeProvider.System` already, so `AddLaminaRuntime` must be called after them `[spike]`.
- **Endpoints**, `AllowAnonymous` and guarded only by the secret filter: `GET /_lamina/echo` (phase 2) answers 200 with `{ "service": "<ApplicationName>", "testId": "<id or null>" }` and calls nothing onward. From phase 3 it adds `offset` (the parsed offset written back in ISO form, or null), `timeProvider` (the type name of the `TimeProvider` resolved from DI), `utcNow` and `systemUtcNow`, read in the same request; the runtime check uses them (§6.7). There's no jobs or clock endpoint ([Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111)).
- **Context carry.** `LaminaTestContext.Capture()` returns a `TestContextSnapshot`, empty when the runtime is disabled or there's no context. `snapshot.Restore()` returns an `IDisposable` that sets both baggage stores and the log scope, and puts back the previous context when disposed. The snapshot round-trips as a W3C baggage string, so a stored row can carry it. From phase 3 it carries `lamina.offset` like `lamina.test`, with no new types, and may hold an offset with no test ID. The `TestId` log scope gets no offset field: logs stay on real time. `TestContextSnapshot.Empty.Restore()` clears the context for a scope, the documented way to start long-lived work (§6.6). `Restore()` and the Kafka restore, which take the offset from the message's `baggage` header, can't refuse a bad offset: they log an error with the test ID, drop the offset and keep the test ID. There's no channel wrapper: a queue holds `(item, snapshot)` (§6.6). Without it, a `BackgroundService` loses the test ID and the offset `[spike]`.
- **Kafka** (`Lamina.Runtime.Kafka`). The **consumer restore** always ships: `using var _ = result.Message.Headers.RestoreLaminaContext();` before the handler runs. It starts an `Activity` on a `Lamina.Runtime` `ActivitySource`, parented from `traceparent` or as a root, sets both baggage stores even when no listener creates the `Activity`, and opens the log scope. Repeated `baggage` headers are joined with `,`, and nothing leaks into the next message. Producer inject (`headers.InjectLaminaContext()`, `baggage` only) is an **opt-in** helper for producers with no OpenTelemetry Kafka instrumentation, such as plain Confluent.Kafka. Aspire's Kafka client already writes `traceparent` and `baggage` on produce, so using the helper there would write a second pair `[spike]`. Folio doesn't use it.

**Safety fence.**

- Disabled unless `Lamina:Runtime:Enabled` is `true`. When disabled, `Use` and `Map` do nothing and the context API returns empty.
- When enabled, `AddLaminaRuntime` throws if `IHostEnvironment.IsProduction()` is true or `Lamina:Runtime:Secret` is missing or empty. There's no override. Synthetic monitoring in production uses the black-box route and needs no runtime.
- **Shared secret.** The SUT and the suite both read `Lamina:Runtime:Secret`, and requests carry it in the `Lamina-Secret` header, checked with a constant-time comparison. `Sut.Aspire` doesn't inject it. Folio commits a non-secret value in the AppHost's appsettings, passes it to every project with `WithEnvironment`, and commits it in the suites' appsettings: the fence, not the secret, keeps the runtime out of production. A real deployed environment sets it from pipeline secrets.

### 6.9 `Lamina.Analyzers`

| Rule | Severity | Catches |
|---|---|---|
| LAM000 | Warning | `LaminaLayer` is set to a value other than `Spec`, `Dsl` or `Driver` (phase 2) |
| LAM001 | Error | Spec or DSL code uses an infrastructure namespace: `Microsoft.Playwright`, `System.Net.Http`, `System.Net.WebSockets`, `WireMock`, `Confluent.Kafka`, `OpenQA.Selenium` (covers Appium) or `Lamina.Drivers` |
| LAM002 | Error | `Thread.Sleep`, any `Task.Delay` overload or Playwright's `WaitForTimeoutAsync` in spec, DSL or driver code. Use `Eventually` |
| LAM003 | Warning | A public member of a `LaminaDsl` subclass exposes a capability or an infrastructure type (`IPage`, `HttpResponseMessage`) |
| LAM004 | Warning | `DateTime.Now`/`UtcNow`/`Today` or `DateTimeOffset.Now`/`UtcNow` in any project that references `Lamina.Runtime`; from phase 3 also in DSL and driver projects, where `TimeProvider.System` is flagged too |

Projects are classified by an MSBuild property (`<LaminaLayer>Spec</LaminaLayer>`), set by the templates. Phase 2 ships LAM000–LAM004; the design is on [Roslyn analyzer mechanics for layer rules](https://github.com/LeeSanderson/Lamina/issues/55) and [Lamina.Analyzers in phase 2](https://github.com/LeeSanderson/Lamina/issues/65).

- **Layers.** `Spec`, `Dsl` or `Driver`, compared case-insensitively and read through `CompilerVisibleProperty`. With no value the project isn't a layer and every layer rule is silent; SUT projects get none. Generated code is skipped.
- **LAM001** checks symbol uses and declarations (fields, parameters, returns, locals, base types, generic arguments), never `using` directives, because the SDK's implicit usings include `System.Net.Http` `[spike]`. Namespaces match by whole-segment prefix from a fixed list that can't be configured in phase 2, so `Lamina.Stubs.WireMock` passes. In Spec projects everything inside a `LaminaSuite` subclass is exempt, nested types and lambdas included. Nothing in DSL projects is exempt, stubs included. A suite's own driver namespace isn't on the list, so "specs reference DSLs only" stays a convention.
- **LAM002** has no exemptions. Package code has no layer, so `Eventually` and the readiness probe are unaffected.
- **LAM003** checks only `LaminaDsl` subclasses' public members, recursing into generic arguments and arrays, and skipping overrides, explicit implementations and accessors. A capability is any constructor-parameter type of a `LaminaDsl` subclass in the compilation. LAM001 doesn't check those signatures, so each location is reported once.
- **LAM004** applies whatever the layer. In SUT projects `TimeProvider.System` isn't flagged, because registering it is the right pattern. From phase 3 the rule also covers `Dsl` and `Driver` projects, and there it flags `TimeProvider.System` as well: test-side times come from the spec clock ([Temporal strategies and TimeDsl](https://github.com/LeeSanderson/Lamina/issues/107)).
- **Packaging.** `Lamina.Analyzers` ships its props under `buildTransitive/`, and `Lamina` and `Lamina.Runtime` depend on it with `PrivateAssets="none"`, so every layer project and every SUT using the runtime gets the rules without its own reference `[spike]`. Release tracking needs `AnalyzerReleases.Shipped.md` and `AnalyzerReleases.Unshipped.md` (RS2008). Tests use Microsoft.CodeAnalysis.CSharp.Analyzer.Testing (MIT) under xUnit v3.
- **Folio in-repo.** `folio/Directory.Build.targets` adds the analyzer `ProjectReference` (`OutputItemType="Analyzer"`, `ReferenceOutputAssembly="false"`) and `<CompilerVisibleProperty Include="LaminaLayer" />` to every Folio project, and each acceptance csproj sets its own `LaminaLayer`. Folio builds with warnings as errors, so all five rules fail its build. When a packaging stage builds Folio against the local feed, the transitive props prove the package route.

`[reasoning]` Analyzers also give coding agents fast, local feedback on layering mistakes, which matters as more spec and driver code is written with agents.

### 6.10 `Lamina.Tool`

A `dotnet tool` that orchestrates `dotnet test`. It doesn't run tests itself.

- `lamina run`: run the parallel lane, then optional lanes such as `mobile`, using framework filters. One summary at the end. Microsoft.Testing.Platform exits with code 8 when no tests ran; `lamina run` treats that as success when a channel or lane filter excludes a whole project.
- `lamina shard --index 2 --total 8`: deterministic partitioning by stable hash of test class name, output as a filter.
- `lamina flakes`: ingest TRX or JUnit results over many runs, compute flake rate per spec, maintain a quarantine file that the adapters honour. Quarantined specs still run and report, but don't fail the build. There's no automatic retry.
- `lamina doctor`: check SUT readiness, the runtime check (§6.7) and runtime configuration, and print what's wrong in plain words.

---

## 7. The demo application: Folio

Folio is an online bookshop with a loyalty scheme. The domain is deliberately familiar so attention goes to the testing, not the business rules. The design is driven by the cases the demo must show: upstream and downstream external systems, callbacks, caches, asynchronous messaging, several channels, and rules that depend on years of history.

### 7.1 Services and deployable units

| Deployable unit | Services | Stores | Notes |
|---|---|---|---|
| **Commerce** | Catalogue, Ordering, Payments, Customers | Postgres per service; Redis for Catalogue's title and price cache (from phase 2) | Stock reservations expire after 15 minutes |
| **Fulfilment** | Fulfilment | Postgres | Booking is queued in-process with a stored context snapshot and sent by a background worker, which retries with back-off when the carrier is down |
| **Loyalty** | Loyalty | Postgres (purchases, run results, Quartz's job store) | Points, tiers, statements emailed through Notifications, legacy migration import; Quartz.NET schedules the runs |
| **Notifications** | Notifications | Postgres (outbox, with a stored context snapshot per row) | Email via an external gateway |
| **Edge** | Web BFF (a cookie BFF hosting the Blazor WebAssembly app from phase 2), Mobile BFF | none | Authentication via external OIDC |

Services talk over HTTP inside a unit and over Kafka between units. Locally Kafka is the `apache/kafka` image (Apache-2.0), one KRaft node, pinned to `apache/kafka:4.4.0` because `latest` lags `[spike]`. Swapping the broker image is a one-line AppHost edit, with no setting for it: `apache/kafka-native` is a faster-starting drop-in, and Redpanda also works but starts slowest cold and is under a source-available licence `[spike]`.

**Phase 1 shape.** Phase 1 builds only Commerce and the Web BFF's API, which is the `api` channel. The detail is on [Folio Commerce behaviour for C1–C3](https://github.com/LeeSanderson/Lamina/issues/16) and [Folio phase 1 tech shape](https://github.com/LeeSanderson/Lamina/issues/17). In short:

- **Customers** maps a token subject to a customer ID. Ordering resolves it at placement and stores the ID on the order.
- **Stores.** One Postgres container with a database per service. EF Core, with checked-in migrations applied at start-up. No Redis, Blazor app or Kafka.
- **Stock** is reserved at placement, then released on rejection or committed on confirmation.
- **Payments** records the payment before calling the provider. An unknown outcome leaves the order Pending, and a `TimeProvider`-driven worker retries with the same `Idempotency-Key`. The provider client has no resilience handler and a 5 s timeout. Every internal call is idempotent, so Aspire's resilience defaults stay on for them.
- **The webhook** goes straight to Payments, which tells Ordering over idempotent HTTP.
- **Identity.** The BFF trusts a fixed test JWT signing key from configuration, and refuses to start if one is configured in Production. It passes the subject to services in a header. Phase 2 replaces this (below).
- **AppHost.** The `Profile` setting is required, and `acceptance` is its only value in phase 1. The payment provider stub is the resource `payment-provider`. The AppHost pins host ports for `web-bff`, `payments` and `payment-provider`, so `aspire run` matches the suite's committed `Sut.Deployed` configuration ([SUT providers: Aspire and Deployed](https://github.com/LeeSanderson/Lamina/issues/23)).

**Phase 2 shape.** Phase 2 adds the web front end, Kafka, Redis, Fulfilment, Notifications, the publisher push and OIDC. The design is on the [Phase 2: channels, messaging and correlation fully specified](https://github.com/LeeSanderson/Lamina/issues/51) map. In short:

- **AppHost.** One AppHost with a `Units` setting next to `Profile` (`--Profile acceptance --Units commerce,edge`), which adds only those deployable units' projects and what they need; with no `Units`, every unit starts. The acceptance profile enables `Lamina.Runtime` on every Folio project and passes the committed non-secret `Lamina:Runtime:Secret` (§6.8). It pins host ports for whatever a suite addresses, now including `catalogue`, `fulfilment`, `notifications`, `carrier`, `email-gateway` and Kafka ([Folio Fulfilment and Notifications for F1 and F2](https://github.com/LeeSanderson/Lamina/issues/64)).
- **Kafka** ([Folio messaging shape](https://github.com/LeeSanderson/Lamina/issues/58)). One `AddFolioKafka` extension: `apache/kafka:4.4.0`, KRaft single node, `KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS=0`. Topics are created explicitly before any service starts, and services wait for that step. Two topics, one partition each, keyed by order ID: `folio.commerce.orders` (`OrderCompleted`; `OrderRefunded` in phase 3) and `folio.fulfilment.shipments` (`ShipmentCollected`). Phase 3 adds `folio.loyalty.statements` (`StatementIssued`), keyed by customer ID.
  - **Events.** JSON via System.Text.Json, camelCase, with `RespectNullableAnnotations` and `RespectRequiredConstructorParameters`. Records, topic names and header names live in `Folio.Events`, referenced by services only, never by acceptance suites (§7.4). Evolution is additive only; a breaking change is a new event type. Every event carries `event-type`, `event-id` (Guid v7) and `occurred-at` (ISO 8601 `"O"`, from `TimeProvider` at the business fact), plus `traceparent` and `baggage` from Aspire's producer. Time lives only in `occurred-at`, and Folio never sets the broker timestamp.
  - **`OrderCompleted`.** Ordering publishes it directly when payment is confirmed, with no outbox. It re-publishes on every Confirmed outcome it receives, including for an order already Confirmed, so delivery is at least once and consumers deduplicate by order ID. A rejected order emits nothing. Payload: `orderId`, `customerId`, `customerEmail`, `lines: [{ bookId, quantity, unitPrice }]`, `total` (at the placement price, after any override or publisher change) and `currency` (always `GBP`). No delivery address.
- **Catalogue cache and publisher push** ([Folio catalogue cache and publisher push for C5](https://github.com/LeeSanderson/Lamina/issues/59)). Catalogue owns a read-through Redis cache of each book's title and price (Aspire StackExchange.Redis client, pinned image). Stock is never cached. Every price write commits to Postgres, then removes the cache entry. An entry stores `fetchedAt` and counts as fresh for 5 minutes on `TimeProvider`, a backstop for a missed removal (proved by a Catalogue unit test: a correct Catalogue never misses a removal through its public interfaces, so no spec can see the backstop, [Proving C5's cache backstop](https://github.com/LeeSanderson/Lamina/issues/114)); a longer relative Redis TTL is only a memory bound. Books gain an opaque, unique ISBN given at `AddBook`. Catalogue receives `POST /webhooks/publisher` (`{ type: "price.changed", isbn, price, currency: "GBP" }`) synchronously, with no authentication: commit, remove, 204. An unknown ISBN is logged and answered 204, another currency 400, another `type` 204 and ignored. The last push received wins, and staff override and publisher push are last-write-wins on the same current price. Placed orders keep their placement price.
- **Identity** ([Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60)). The Web BFF becomes a cookie BFF: a confidential client with code + PKCE, tokens in the encrypted cookie, `/login` and `/logout`, and `staff` still a role policy. There's no test-only auth code in the SUT: the acceptance profile points `Authority` at `Lamina.Stubs.Oidc.Issuer` and sets `Authentication:RequireHttpsMetadata=false`, and the BFF refuses to start with that setting in Production (replacing the phase 1 test-key fence). The `email` claim becomes `customerEmail`. `TestJwt` and Folio's `TestTokenAuthentication` are deleted. The api driver signs in through the same code flow headlessly, so api and web share one auth path.
- **Web front end** ([Folio web front end](https://github.com/LeeSanderson/Lamina/issues/61)). `Folio.Web` is a standalone Blazor WebAssembly project served by the BFF as static files, with a fallback to `index.html` for every route but `/api/*`, `/login` and `/logout`. No prerendering and no server render mode (D13). Plain components, no component library. Pages, each reached by URL: a header (`header-sign-in` or `header-user`, plus a staff-only link), `/books/{id}` (title, price, order form; a 400, 404 or 409 shows in `book-order-error`), `/orders/{id}` (status, reason, amount; polls about once a second while Pending), `/staff/books/{id}` (price override) and a not-authorised view for non-staff on `/staff`. No catalogue listing. Signed-in state comes from `GET /api/me`. The session cookie is `HttpOnly` and `SameSite=Lax`, and `/api` takes no anti-forgery header, a deliberate demo simplification. Test IDs are kebab-case `data-testid` named `<page>-<thing>`, only on elements the driver reads or acts on, rendered only once their data has loaded so Playwright's auto-wait is the readiness check, and written as literals in both app and driver. Prices use a fixed `en-GB` culture. The app shows no times, holds no business rules, keeps nothing a spec depends on in browser storage and calls no origin but the BFF.
- **Fulfilment** ([Folio Fulfilment and Notifications for F1 and F2](https://github.com/LeeSanderson/Lamina/issues/64)). Consumes `OrderCompleted` (group `fulfilment`, `RestoreLaminaContext()`) and inserts a `Shipment` row as `Queued`, unique on order ID and storing the context snapshot, then enqueues `(Booking, TestContextSnapshot)` on a `Channel`. A `BackgroundService` restores the snapshot and calls the carrier. On a 5xx, timeout or no answer it retries with exponential back-off on `TimeProvider` (`FirstBackOff`, ×2, capped at `MaxBackOff`; 50 ms and 1 s in the acceptance profile) and never gives up; a 4xx sets `BookingFailed`. The carrier client has no resilience handler. `Queued` rows are re-enqueued with their snapshots on start-up. `GET /shipments/{orderId}` returns `{ status, trackingReference }` (`Queued`, `Booked`, `Collected`, `BookingFailed`), unauthenticated like the other inner services. `/webhooks/carrier` acts only on `shipment.collected` (other types 200 and ignored; unknown shipment 404; not yet `Booked` 409) and emits `ShipmentCollected` (`orderId`, `shipmentId`, `trackingReference`, `customerEmail`; `occurred-at` from the carrier's `occurredAt`) on every such webhook, at least once, with no outbox.
- **Notifications.** Consumes `ShipmentCollected` (group `notifications`, `RestoreLaminaContext()`) and, in one transaction, inserts an outbox row unique on `(orderId, kind)` with the context snapshot. A dispatcher `BackgroundService` polls the outbox on `TimeProvider`, restores each row's snapshot, sends `POST /messages { to, template: "shipment-collected", data: { orderId, trackingReference } }` to the email gateway, then marks the row sent; failures retry with the same back-off shape. There's no order confirmation email in phase 2.

**Phase 3 shape: Loyalty** ([Loyalty's technical shape and its suite](https://github.com/LeeSanderson/Lamina/issues/115)).

- **AppHost.** A new unit `loyalty` (`Folio.Loyalty`, `loyalty-db`, host port 5191), which needs Kafka. EF Core with migrations at start-up, as elsewhere.
- **Consuming.** Group `loyalty` on `folio.commerce.orders`, with Fulfilment's consumer shape (`RestoreLaminaContext()`, filter on `event-type`, retry each message until taken). `OrderCompleted` inserts a **purchase** row: `order_id` as primary key (a duplicate is skipped), `customer_id`, `total`, `completed_at` from `occurred-at`, a stored `expires_at` (completion plus 24 London calendar months), `customer_email`, and `test_context` captured at consumption. `OrderRefunded` sets `refunded_at` once; a refund for an unknown order is logged and dropped. In the same transaction the consumer maintains `member_year_spend (customer_id, london_year, net)`: a completion adds in its year, a refund subtracts in its year. Loyalty never reads `TimeProvider` while consuming.
- **Derived, not stored.** There's no members table: a member is any customer with a purchase, and lots, expiry and reversals are derived from purchases. Only run results are stored: `tiers (customer_id, year, tier)` and `statements`, each replaced by a re-run.
- **Runs.** `POST /tier-reviews { year }` and `POST /statements { month: "yyyy-MM" }` answer 202 with `Location: /runs/{id}`, and `GET /runs/{id}` gives `pending`, `running`, `completed` or `failed`. A bad year or month is a 400. Each period has at most one running and one pending run. A request joins the pending run, never the running one, because the running one may have started before the caller's events were consumed. A `RunWorker` claims pending runs with `FOR UPDATE SKIP LOCKED` and works through members in keyset batches of about 5,000 per transaction, with set-based tier upserts from `member_year_spend`. It has no test context. The endpoints are unauthenticated, like the other inner services; a real deployment puts them behind network policy or an ops role.
- **Schedules.** Quartz.NET 4 with the clustered ADO job store in `loyalty-db` (its schema applied by an EF migration). Two cron triggers from configuration, `0 0 0 1 1 ?` (review) and `0 0 0 1 * ?` (statement), both `Europe/London`, misfire `FireOnceNow`. Each job is a shim that takes its period from `ScheduledFireTimeUtc` (the London year; the London month before) and requests a run. A unit test builds the triggers from configuration and checks their next fire times across a year boundary, a month boundary and a BST month.
- **Statements.** The statements table is Loyalty's outbox. A run writes a row per member with a movement in the month, copying the email and `test_context` of the member's latest purchase, and with a new `statementId` only when the body's hash changed. A publisher `BackgroundService` restores each unsent row's context, publishes `StatementIssued` (`statementId`, `customerId`, `customerEmail`, `month`, `opening`, `movements`, `closing`), and marks the row published outside the restore. Notifications consumes it in its existing group, dedups its outbox on `statementId`, and sends the `loyalty-statement` template. A re-run with an unchanged statement sends nothing.
- **Reads.** `GET /members/{customerId}/balance?asAt=` gives `{ balance, lots: [{ orderId, earnedAt, points, state, refundedAt }] }`, with every lot and its state (`live`, `expired`, `reversed`); the balance sums the live ones. `asAt` is a full point in time (later purchases and refunds don't count, expiry is judged at it); without it, `TimeProvider` now. `GET /members/{customerId}/tiers/{year}` gives `{ year, tier }`. An unknown member or a year never reviewed is a 404.

**Front ends.**

- **Web:** Blazor WebAssembly, served from the Web BFF's origin. The browser calls the BFF over HTTP, so correlation headers and cookies flow on every call with no CORS preflight (§12, D13).
- **Mobile:** .NET MAUI app talking to the Mobile BFF. Its acceptance build reads the test ID from launch arguments.
- **Staff area:** part of the web app, behind a `staff` role. Used for price overrides and refunds.

### 7.2 External systems

| External system | Direction | Interaction | Why it's in the demo |
|---|---|---|---|
| **Publisher feed** | Upstream | Pushes new titles and price changes to a webhook; Folio also pulls a nightly catalogue file. Phase 2 builds only the `price.changed` push; the new-title push and the nightly pull wait until a spec needs them | Upstream data entering the system; cache invalidation |
| **FX rates provider** | Upstream | Folio polls rates and caches them with a 1-hour freshness rule | Cache plus time; Redis TTL limitation (§6.6) |
| **Payment provider** | Downstream and callback | Folio creates a payment; the provider declines at once, or accepts it as pending and confirms by webhook | Async callbacks; declines; lost answers and retries |
| **Carrier** | Downstream and callback | Folio books a shipment (`POST /shipments` with the order ID as reference and as `Idempotency-Key`, the recipient's email and the item count, and deliberately no address); the carrier posts tracking events (`shipment.collected` in phase 2) | Fault injection, retries, upstream callbacks |
| **Email gateway** | Downstream | HTTP send API: a template name plus data | Asserting outputs at the boundary |
| **Identity provider** | Downstream | OIDC sign-in for customers and staff; `Lamina.Stubs.Oidc.Issuer` in the acceptance profile | User accounts and roles; token lifetimes vs. time travel |
| **Legacy loyalty system** | Upstream (one-off) | Export file of members with years of history | Effective-date import path |

When Payments loses the provider's answer (a timeout, a dropped connection, or a 2xx with an unreadable body), it treats the outcome as unknown. The order stays Pending, and the retry worker resubmits with the same `Idempotency-Key` ([Folio Commerce behaviour for C1–C3](https://github.com/LeeSanderson/Lamina/issues/16), [Stub abstraction over WireMock](https://github.com/LeeSanderson/Lamina/issues/22)).

From phase 4, in the `dev` profile, the AppHost runs Keycloak and WireMock with canned data, so a developer can click around; no phase 2 spec needs it, so it moved with the adoption work. In the `acceptance` profile, every external system is a Lamina-controlled stub and, from phase 2, the runtime packages are enabled. Phase 2's stubs are `payment-provider`, `carrier` and `email-gateway` (WireMock, keyed on aliased card tokens and recipient emails) and the OIDC issuer; the publisher is a party the suite plays itself, pushing to Catalogue's webhook.

### 7.3 The temporal and data-heavy rules

These rules exist to make time and history unavoidable:

- **Reservation expiry.** Unpaid orders release stock after 15 minutes.
- **Points expiry.** Points expire 24 months after they were earned.
- **Tier review.** On 1 January, a member's tier is set from the previous calendar year's spend. Gold needs £1,000 or more. A member keeps Gold only after two consecutive qualifying years.
- **Monthly statement.** Emailed on the 1st, covering the previous calendar month. Transactions on the boundary must land in the right month.
- **FX freshness.** Prices in non-GBP currencies use a rate no older than one hour, or the currency is hidden.
- **Returns window.** Refunds within 30 days of order completion reverse the points earned.
- **Legacy migration.** Imported members keep their tier and unexpired points, calculated from their imported history.

The Commerce rules in detail ([Folio Commerce time rules for C4 and C6](https://github.com/LeeSanderson/Lamina/issues/112)). Both are applied when read or written, on `TimeProvider`, with nothing in the background, so a spec's offset only touches the book or order it reads.

- **Reservation expiry.** An order is unpaid while Pending, whatever state Payments is in. Ordering passes `heldUntil` (`PlacedAt` + 15 minutes) when it reserves, and Catalogue stores it on the reservation. At that instant the reservation lapses: it no longer counts against `AvailableQuantity`, committing it gets a 409, and the order reads as `Rejected` with reason `ReservationExpired`. Any payment outcome after the deadline settles the order that way and releases the reservation. A late Confirmed outcome leaves Payments Confirmed and the order Rejected, logs a warning and emits no `OrderCompleted`. The customer's money isn't returned: a demo simplification.
- **FX freshness.** Catalogue polls the `fx-rates` stub (`GET /rates?base=GBP` → `{ base, rates: { EUR } }`) from a hosted service started at host start-up, so it has no test context. Polls run every `Fx:PollInterval` (10 minutes by default, 1 s in acceptance). Each poll stores `{ rate, fetchedAt }` in Redis with a 2-hour relative TTL. A failed poll keeps the last rate. There's no poll endpoint, because a poll under a spec's offset would poison a cache every spec shares. `GET /books/{id}` (Catalogue and BFF) adds `eurPrice` = price × rate, rounded to 2 dp away from zero, or null when the rate is more than an hour old on `TimeProvider`. The web shows it as `book-price-eur` (`en-IE` currency format), rendered only when present. Customers don't choose a currency, and orders stay in GBP. The stub's single rate (1.1700) is a run-level default.

The loyalty rules in detail ([Folio Loyalty rules for L1–L5](https://github.com/LeeSanderson/Lamina/issues/108)). Every calendar rule falls in `Europe/London`.

- **Members and tiers.** A customer becomes a member when Loyalty first sees one of their orders; there is no sign-up. There are two tiers, Member and Gold. A tier is a status only, and is set for a whole year.
- **Earning.** Each order earns 1 point per whole pound of `OrderCompleted.total`, rounded down. The points are earned at the event's `occurred-at`, and Loyalty deduplicates by order ID. Points can't be spent in phase 3.
- **Lots and expiry.** Each order's points are one lot, which expires at its earned instant plus 24 calendar months. At that instant the lot no longer counts. Expiry is computed when read, from `TimeProvider`, with no expiry job. The balance is the sum of the lots that are neither expired nor reversed.
- **Tier review.** A year qualifies when its net spend is £1,000 or more. Net spend is the year's completed orders minus the year's refunds, each placed by its own `occurred-at`. The review for year *Y* sets Gold when both *Y*−1 and *Y*−2 qualify, and Member otherwise. This applies to new members and lapsed Gold members alike.
- **Refunds.** Phase 3 has full-order refunds only. `OrderRefunded` names the order and the customer, and Loyalty takes the amount from that order's `OrderCompleted`. A refund for an order Loyalty never saw is ignored. A refund reverses the order's lot only when its `occurred-at` is earlier than completion plus 30 days. Loyalty compares the two events' times and never reads its own clock for this. A later refund keeps the points but still lowers spend.
- **Statement.** Each member with at least one movement in the month gets a statement. It has an opening balance, then each movement (earned, reversed or expired) with its London date and order, then a closing balance.
- **Re-runs.** A review or a statement is a pure function of history. Running it again replaces the year's tier or the month's statement.
- **Legacy import.** The import carries an effective date. The member's tier is the review for that date's year, and their lots are those not yet expired at that date. After the import, the lots age like any others.
- **What specs read.** For each member, specs read two things: the balance and its lots (with an optional "as at" instant, which only L4 uses), and the tier for a given year. The statement is read from the email gateway's journal, where it arrives as the member receives it.

Done naively, the tier and expiry rules need two or more years of order data per spec. The demo shows all three strategies from §6.6 solving them, with at least one rule implemented under two strategies for comparison.

### 7.4 Suites

The demo applies the scaling advice in miniature:

| Suite | System under test | Everything else is |
|---|---|---|
| `Folio.Commerce.Acceptance` | Commerce plus Edge | Stubbed. Emitted events are checked through the Kafka probe |
| `Folio.Loyalty.Acceptance` | Loyalty plus Notifications (L3 ends at the email) | Commerce is replaced by injected `OrderCompleted` and `OrderRefunded` events; email gateway stubbed |
| `Folio.Fulfilment.Acceptance` | Fulfilment plus Notifications (F1 ends at the email) | Commerce events injected through Kafka; carrier and email gateway stubbed |
| `Folio.Journeys` | Everything | Only true third parties are stubbed. Three journeys, run after deployment |
| `Folio.Contracts` | — | PactNet consumer contracts for BFF→service calls; schema compatibility checks for Kafka events |
| `Folio.Naive` (optional, phase 5) | Everything | A deliberately naive suite for comparison: shared seed data, database inserts, sleeps, UI-only |

Each suite starts only its own deployable units (`--Units commerce,edge`, `--Units fulfilment,notifications`). The Fulfilment suite has one channel, `api` (Fulfilment's `GET /shipments/{orderId}`), and needs no sign-in. Suites share no code in phase 2 ([Sharing code between the Commerce and Fulfilment suites](https://github.com/LeeSanderson/Lamina/issues/69)): each suite's Drivers project declares `internal` copies of the events it reads or sends, with only the fields it uses and literal topic and header names, and never references `Folio.Events`. A breaking event change then fails a spec the way it would fail a real consumer, and the test stays honest against a deployed SUT built from an older commit. `Folio.Acceptance.Shared` arrives in phase 3, when Loyalty becomes the second suite injecting `OrderCompleted`.

The Loyalty suite ([Loyalty's technical shape and its suite](https://github.com/LeeSanderson/Lamina/issues/115)) runs `--Units loyalty,notifications` with `.ExpectRuntime("loyalty", "notifications")` and the email gateway stub, and joins the CI matrix at Repeat=50. It has one channel, `api`, which calls Loyalty directly, and no sign-in. Its DSLs are `Commerce` (`CompletesOrder(member, total, at:)`, `RefundsOrder(member, total, at:)`, which finds the member's order by total and fails if that's ambiguous), `Points`, `Tiers`, `Statements` and `Time`. Specs name members, each an alias with a fresh customer ID, never IDs. `at:` is required unless the spec has moved time. `Tiers.Review(year)` and `Statements.Issue(month)` first wait until every event the spec injected shows on its members' lots, then request the run and wait for it to complete. `Statements.ConfirmStatement` asserts the latest statement email for the member and month: under Repeat=50 another spec's run can email a partial statement before this spec's own run corrects it.

`Folio.Naive` exists to produce evidence for talks and client work: wall-clock time and flake rate under parallelism, measured against the Lamina suites on the same specs.

---

## 8. Demo spec catalogue

Each spec exists to exercise something specific. Version 1 is complete when every phase 1–3 spec passes reliably.

| ID | Spec | Suite | Channels | Exercises | Phase |
|---|---|---|---|---|---|
| C1 | Order is rejected and stock released when payment is declined | Commerce | api, web, mobile | Downstream stub, aliasing, channel expansion, arrangement pinning (from phase 2) | 1 |
| C2 | Order is confirmed when the provider confirms payment by webhook | Commerce | api, web | Stub callback, `Eventually`, async state | 1 |
| C3 | Order stays pending when the provider's answer is lost, then confirms on retry | Commerce | api | Fault injection, retries | 1 |
| C4 | Unpaid reservation is released after 15 minutes | Commerce | api | Per-test time offset | 3 |
| C5 | Publisher price change shows in the catalogue before the cached price expires | Commerce | api, web | Upstream push, Redis cache invalidation, external-party DSL. Proves the removal; the 5-minute freshness backstop is proved by a Catalogue unit test, not a spec ([Proving C5's cache backstop](https://github.com/LeeSanderson/Lamina/issues/114)) | 2 |
| C6 | Euro price is hidden when the FX rate is more than an hour old | Commerce | api, web | Upstream poll, cache freshness via `TimeProvider`, not Redis TTL | 3 |
| C7 | Placing an order emits `OrderCompleted` with the right total | Commerce | api | Kafka probe filtered by correlation; asserts `total` and `currency` | 2 |
| C8 | Staff can override a price; customers can't | Commerce | api, web | OIDC stub, aliased users with roles, an actor DSL split from an arrangement DSL | 2 |
| F1 | Shipment is booked and the customer is emailed when the carrier confirms collection | Fulfilment | api | Event injection, downstream stub, upstream tracking webhook, email journal, context carry through an in-process queue and an outbox row | 2 |
| F2 | Booking is retried with back-off while the carrier returns 503 | Fulfilment | api | Fault injection, `Eventually` across retries, context carry. Counts attempts, doesn't time them | 2 |
| L1 | Gold is kept after two qualifying years | Loyalty | api | **Event backdating** plus job run "as at" 1 January | 3 |
| L2 | Points expire 24 months after they were earned | Loyalty | api | **Per-test offset** | 3 |
| L3 | Monthly statement puts boundary transactions in the right month | Loyalty | api | Key examples at 23:59 and 00:00; email journal; context carry from a batch run's stored per-member context | 3 |
| L4 | Migrated member keeps tier and unexpired points | Loyalty | api | **Effective-date import** | 3 |
| L5 | Refund within 30 days reverses earned points | Loyalty | api | Event injection, per-test offset | 3 |
| J1–J3 | Sign up and buy; buy, ship and receive; buy, return and refund | Journeys | web | Whole system, post-deploy | 4 |

Phase 3's strategies ([Temporal strategies and TimeDsl](https://github.com/LeeSanderson/Lamina/issues/107)): C4, C6, L2 and L5 use a per-test offset; L1 and L3 backdate events and run a job "as at" a date; L4 uses the effective-date import. Points expiry runs under two strategies (L2 and L3), as §7.3 asks. The schedules that fire the review and the statement are unit-tested in Loyalty, not proved by a spec ([Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111)).

The Commerce key examples ([Folio Commerce time rules for C4 and C6](https://github.com/LeeSanderson/Lamina/issues/112)):

- **C4** (api): with stock 1, an order the provider holds as pending. After 14 minutes it's still pending and stock is 0. After 15 minutes it's rejected with `ReservationExpired` and stock is 1. A confirmation webhook after 15 minutes leaves it rejected, with stock still 1.
- **C6** (api, web): £9.99 at rate 1.1700 shows €11.69. After 59 minutes it still shows. After 61 minutes the euro price is hidden and £9.99 still shows.
- The Commerce suite's runtime check adds `catalogue` and `ordering`.

The loyalty key examples ([Folio Loyalty rules for L1–L5](https://github.com/LeeSanderson/Lamina/issues/108)) use fixed dates, and the first example of each spec is its headline:

- **L1** (review as at 1 January 2027):
  - net spend of exactly £1,000.00 in 2025 and £1,200 in 2026 gives Gold
  - £1,200 in 2025 and £999.99 in 2026 gives Member
  - £1,500 in 2025 with a £600 order refunded the same year, and £1,200 in 2026, gives Member
  - only 2026 qualifying gives Member
- **L2:**
  - a £50 order at 2025-01-15T10:00Z leaves a balance of 50 at 2027-01-15T09:59Z and 0 at 10:00Z
  - lots of £50 (2025-01-15) and £30 (2025-06-15) leave 30 at 2027-02-01
- **L3:**
  - an order at 31 May 2026 22:59 UTC (23:59 BST) is on May's statement, and one at 23:00 UTC (00:00 BST) is on June's
  - a lot earned 2024-05-10 shows as expired on May 2026's statement
  - a reversal shows in the refund's month
- **L4** (import as at 2026-03-01):
  - spend of £1,100 in 2024 and £1,050 in 2025 gives Gold; a £300 lot from 2024-02-15 has expired, and a £200 lot from 2024-04-01 has not
  - only 2025 qualifying gives Member
- **L5:**
  - a refund of an £80 order 29 days after completion leaves a balance of 0
  - a refund at exactly 30 days leaves 80

In phase 2, C1 and C2 stay in `CheckoutSpecs`, now `[Channels(Api, Web)]`. C3 and "a repeated confirmation webhook commits the stock once" move to an api-only `PaymentRecoverySpecs` ([Playwright driver and web channel wiring](https://github.com/LeeSanderson/Lamina/issues/62)). The phase 2 specs read like this ([Folio catalogue cache and publisher push for C5](https://github.com/LeeSanderson/Lamina/issues/59), [Identity in phase 2](https://github.com/LeeSanderson/Lamina/issues/60), [Folio Fulfilment and Notifications for F1 and F2](https://github.com/LeeSanderson/Lamina/issues/64)):

```csharp
// C5 (api, web)
await Catalogue.AddBook(ABook("Dune").WithPrice(10.00m));
await Shopping.AsCustomer("Chris");
await Shopping.ConfirmPrice("Dune", 10.00m);   // the cache now holds it
await Publisher.ChangesPrice("Dune", 8.00m);
await Shopping.ConfirmPrice("Dune", 8.00m);    // within Eventually's 5 s

// C8 (api, web): staff can override; customers can't (a 403 on api, the staff area unreachable on web)
await Catalogue.AddBook("Dune", price: 10.00m);
await Pricing.AsStaff("Sam");
await Pricing.OverridePrice("Dune", 7.50m);
await Shopping.AsCustomer("Chris");
await Shopping.ConfirmPrice("Dune", 7.50m);

await Catalogue.AddBook("Dune", price: 10.00m);
await Pricing.AsCustomer("Chris");
await Pricing.ConfirmOverrideRefused("Dune");

// F1
await Commerce.CompletesOrder("alice");
await Shipments.ConfirmBooked("alice");
await Carrier.CollectsShipment("alice");
await Email.ConfirmShipmentCollectedSentTo("alice");

// F2
await Carrier.IsUnavailableFor("alice", attempts: 3);
await Commerce.CompletesOrder("alice");
await Shipments.ConfirmBooked("alice");
await Carrier.ConfirmBookingAttempts("alice", 4);   // three 503s, then one 201
```

C7 ends with `Fulfilment.ConfirmOrderReceived(total: ...)`, which recalls the order ID and asserts `total` and `currency`. `Commerce.CompletesOrder(customer, items)` makes a fresh order ID, sets `customerEmail` to the aliased customer at `folio.test`, and publishes with `event-type`, `event-id`, `occurred-at` and the order ID as key; specs name the customer, never the order ID.

---

## 9. Repository layout

The packages and the demo live side by side, but they're kept apart: they have different audiences, solutions and release cycles.

```
lamina/
├─ packages/                          # everything that ships to NuGet
│  ├─ src/                            # one folder per package in §5
│  │  ├─ Lamina/
│  │  ├─ Lamina.XunitV3/              # includes the channel generator
│  │  ├─ Lamina.TUnit/  Lamina.NUnit/  Lamina.Reqnroll/
│  │  ├─ Lamina.Dsl/
│  │  ├─ Lamina.Drivers.Http/  Lamina.Drivers.Playwright/  Lamina.Drivers.Appium/  Lamina.Drivers.Kafka/
│  │  ├─ Lamina.Stubs/  Lamina.Stubs.WireMock/  Lamina.Stubs.Oidc/  Lamina.Stubs.Oidc.Issuer/  # the issuer host, shipped as an image
│  │  ├─ Lamina.Sut.Aspire/  Lamina.Sut.Deployed/  Lamina.Sut.Compose/
│  │  ├─ Lamina.Runtime/  Lamina.Runtime.AspNetCore/  Lamina.Runtime.Kafka/
│  │  ├─ Lamina.Analyzers/
│  │  ├─ Lamina.Templates/
│  │  └─ Lamina.Tool/
│  ├─ tests/
│  │  ├─ Lamina.Tests/                # one test project per package: Lamina.<Package>.Tests
│  │  ├─ Lamina.XunitV3.Tests/        # includes generator snapshot tests and adapter-level tests
│  │  ├─ Lamina.XunitV3.Tests.Samples/  # sample specs the adapter tests run; not a test project
│  │  ├─ Lamina.Analyzers.Tests/      # one passing and one failing case per rule
│  │  ├─ ...
│  │  ├─ Lamina.Aspire.IntegrationTests/      # Docker: SUT providers, stubs, the runtime check (renamed from Lamina.IntegrationTests in phase 2)
│  │  ├─ Lamina.Kafka.IntegrationTests/       # Docker: the Kafka driver and the runtime relay (phase 2)
│  │  ├─ Lamina.Playwright.IntegrationTests/  # installed Chromium, no Docker (phase 2)
│  │  ├─ Lamina.IntegrationTests.AppHost/     # tiny AppHost shared by the Aspire and Kafka projects
│  │  └─ Lamina.IntegrationTests.Service/
│  └─ Lamina.slnx
├─ folio/                             # the demo application and its tests
│  ├─ src/
│  │  ├─ Folio.AppHost/               # Profile: acceptance (phase 1), dev (phase 4); Units (phase 2)
│  │  ├─ Folio.ServiceDefaults/
│  │  ├─ Folio.Catalogue/  Folio.Ordering/  Folio.Payments/  Folio.Customers/
│  │  ├─ Folio.Fulfilment/  Folio.Loyalty/  Folio.Notifications/
│  │  ├─ Folio.WebBff/  Folio.Web/  Folio.MobileBff/  Folio.Mobile/
│  │  └─ Folio.Events/                # event records, topic and header names; services only, never acceptance suites
│  ├─ tests/
│  │  ├─ unit/                        # Folio.<Service>.Tests, where a service has logic the specs can't reach cheaply
│  │  ├─ Folio.Acceptance.Shared/     # phase 3: DSLs and drivers shared across suites, starting with CommerceDsl and its feed
│  │  ├─ Commerce/                    # Folio.Commerce.Acceptance.{Specs,Dsl,Drivers}
│  │  ├─ Loyalty/                     # Folio.Loyalty.Acceptance.{Specs,Dsl,Drivers}
│  │  ├─ Fulfilment/                  # Folio.Fulfilment.Acceptance.{Specs,Dsl,Drivers}
│  │  ├─ Journeys/
│  │  ├─ Contracts/
│  │  ├─ Naive/
│  │  └─ Violations/                  # Folio.Violations: one file per analyzer rule; outside Folio.slnx (phase 2)
│  ├─ Directory.Build.targets         # wires Lamina.Analyzers into every Folio project (phase 2)
│  └─ Folio.slnx
├─ docs/                              # internal: for people building Lamina
│  ├─ adr/                            # architecture decision records
│  ├─ design/                         # this plan and later design notes
│  ├─ spikes/                         # phase 0 findings, one file per spike
│  └─ releasing.md
├─ user-docs/                         # external: for people using Lamina
│  ├─ getting-started/                # first suite in 15 minutes, against Folio
│  ├─ concepts/                       # the four layers, channels, aliases, lanes, temporal strategies
│  ├─ guides/                         # setup per test framework, Aspire, deployed SUTs, runtime wiring, CI, Reqnroll
│  ├─ examples/                       # walkthroughs of Folio specs, one per technique
│  ├─ reference/                      # packages, configuration keys, analyzer rules LAM001–LAM004
│  └─ troubleshooting/                # lamina doctor output, common failures
├─ .github/workflows/
├─ .github/scripts/                   # CI helpers as BCL-only .NET file-based apps (*.cs), from phase 2
├─ Directory.Build.props
├─ Directory.Packages.props           # central package management; coding standards (§9.1)
├─ .config/dotnet-tools.json          # local tools, including dotnet-outdated-tool (§9.2)
├─ global.json                        # pins the .NET 10 SDK; selects the Microsoft.Testing.Platform runner
├─ README.md
└─ LICENSE
```

**Folio consumes the packages two ways.** Day to day, Folio uses project references into `packages/src`, so a change to Lamina is exercised by the demo straight away. In CI, from a later phase (phase 1 has no packing stage), a separate job packs the packages to a local feed and builds Folio against the `.nupkg` files, which proves the published packages work on their own.

**Docs split.** `docs/` is internal: ADRs, design notes, spike findings, release process. The decisions in §12 become the first ADRs. `user-docs/` is everything a user of Lamina reads, and is the source for the documentation site in phase 5. Examples in `user-docs/examples/` link to real Folio specs rather than copying code, so they can't drift.

**Test platform.** `dotnet test` runs in Microsoft.Testing.Platform (MTP) mode across the repository: `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`. On the .NET 10 SDK, xunit.v3 refuses the older VSTest mode and TUnit supports only MTP, and the mode is all-or-nothing per solution, so NUnit projects set `EnableNUnitRunner` too `[spike]`. This uses the platform, not a custom runner (D1).

**Acceptance suite projects.** Each suite has three projects so analyzers can enforce the layers: `*.Specs` (`LaminaLayer=Spec`), `*.Dsl` (`LaminaLayer=Dsl`) and `*.Drivers` (`LaminaLayer=Driver`). Specs reference DSLs only; DSLs reference capabilities only; drivers reference everything. Capabilities, including the interfaces external-party DSLs use, are declared in the Dsl project and implemented in Drivers, so Drivers references Dsl and never the other way round (§6.3).

**Tests of the packages and the demo.** Decided in [Package test strategy](https://github.com/LeeSanderson/Lamina/issues/25):

- Every test project in both solutions uses xUnit v3 on Microsoft.Testing.Platform. Assertions use Shouldly; Lamina's packages never depend on it.
- Generator snapshot tests use Verify.SourceGenerators and Verify.XunitV3. `.verified.cs` files are committed, nothing is auto-accepted in CI, and each test also compiles the output with warnings as errors.
- One unit test project per phase 1 package. `Eventually` tests use `FakeTimeProvider` (Microsoft.Extensions.TimeProvider.Testing), and `Lamina.Stubs.WireMock.Tests` runs against an in-process WireMock.Net, with no Docker.
- Adapter-level tests run `Lamina.XunitV3.Tests.Samples` through `xunit.v3.runner.utility` and check the results: the failure footer, `Lamina:Repeat` expansion, discovery of the generated channel classes, and a start-up failure failing every spec.
- `Lamina.IntegrationTests` needs Docker. It holds only `Sut.Aspire` against `Lamina.IntegrationTests.AppHost`, plus one smoke test of the pinned WireMock image. No Folio code is used.
- Folio's phase 1 unit tests are `Folio.Payments.Tests` only: the retry worker, an unreadable 2xx treated as unknown, and the provider timeout.
- Phase 1 has no coverage threshold and no mutation testing.

Phase 2 keeps all of that and adds, per [Phase 2 package test strategy](https://github.com/LeeSanderson/Lamina/issues/66):

- **A unit test project per new package**, with no Docker and no browser. `Lamina.Runtime.Tests` (fence, `Capture`/`Restore`, snapshot round trip), `Lamina.Runtime.AspNetCore.Tests` on `Microsoft.AspNetCore.TestHost` (middleware, cookie bridge, secret filter, echo), `Lamina.Runtime.Kafka.Tests` on Confluent `Headers` objects, `Lamina.Drivers.Playwright.Tests` and `Lamina.Drivers.Kafka.Tests` behind small internal seams (a fake launcher; a buffer fed `ConsumeResult`s), `Lamina.Stubs.Oidc.Tests` hosting the issuer in-process with a real OpenIdConnect cookie handler completing a sign-in, and `Lamina.Analyzers.Tests` (a passing and a failing case per rule, plus LAM000, layer scoping, the suite exemption, generated code and an implicit-using file).
- **Additions to existing projects.** `Lamina.Tests`: `LaminaBaggage`, `ConnectionStringNames`, the runtime check against fake handlers. `Lamina.XunitV3.Tests`: evidence attached and written under `<Lamina:Evidence:Path>/<test id>/`, a throwing source adding a footer line, nothing collected on a pass, evidence collected before the footer and the dispose. `Lamina.Sut.Deployed.Tests`: connection strings. `Lamina.Stubs.WireMock.Tests`: journal evidence. `Lamina.Drivers.Http.Tests`: `TestJwt` tests removed, the cookie-jar session added.
- **Integration tests split by technology**, each named `Lamina.<Technology>.IntegrationTests`, with no Folio code. `Lamina.Aspire.IntegrationTests` (renamed) adds connection-string resolution and the runtime check against `IntegrationTests.Service`. `Lamina.Kafka.IntegrationTests` covers the end-offset snapshot, a missing topic, `ExpectAsync` and `PublishAsync` against raw clients, and a relay through the Service (consume with `RestoreLaminaContext()`, produce through Aspire's client) that proves context survives the Aspire producer without Folio. Kafka and the relay join the shared AppHost only with a `--with-kafka` argument. `Lamina.Playwright.IntegrationTests` serves a test page from in-process Kestrel and checks headers on navigation, `fetch` and the WebSocket handshake, the cookie's origin, two actors' contexts, and evidence on failure.
- **Folio unit tests.** `Folio.Fulfilment.Tests` (the booking worker's back-off, 4xx, start-up re-enqueue), `Folio.Notifications.Tests` (the dispatcher) and `Folio.WebBff.Tests` (the Production fence on `RequireHttpsMetadata`). No bUnit: C1, C2 and C8 on web cover the Blazor app.
- Still no coverage threshold and no mutation testing.

**Pipeline (GitHub Actions).** Commit stage: build both solutions, package tests, Folio unit tests, analyzers, contracts. Packaging stage: pack to a local feed and build Folio against it. Acceptance stage: start the SUT through Aspire, run the parallel lane sharded across runners. Mobile lane: nightly on an Android emulator. Journeys: after deploying to a shared environment. Every build also runs the dependency check described below.

**Phase 1 pipeline.** A minimal subset, decided in [Proving the phase 1 acceptance criteria](https://github.com/LeeSanderson/Lamina/issues/24) and [Package test strategy](https://github.com/LeeSanderson/Lamina/issues/25). It has no packing stage, no sharding and no lanes.

- `ci.yml` runs on push to `main`, on pull requests, nightly and by hand. `build` (both solutions, warnings as errors) and `outdated` (§9.2) run first, in parallel. Then `unit-tests`, `integration-tests`, `acceptance-aspire` and `acceptance-deployed` run in parallel, each rebuilding.
- `acceptance-aspire` runs the Commerce suite through `Sut.Aspire` with `Lamina__Repeat=50`, then runs the deliberately broken spec on its own and checks its failure message.
- `acceptance-deployed` starts the AppHost in the background with `dotnet run` and runs the same suite with `Lamina__Sut__Provider=deployed`. The provider's own readiness polling does the waiting.
- `soak.yml` runs only by hand. It loops 20 full Repeat=50 runs, stops at the first failure, uploads that run's results and writes "N/20 passed" to the job summary.

**Phase 2 pipeline** ([Proving the phase 2 acceptance criteria and CI](https://github.com/LeeSanderson/Lamina/issues/67)). Still no packing stage, sharding or lanes.

- `build` ends by building `Folio.Violations` with SARIF output, expecting failure, and asserting the reported rule IDs are exactly {LAM001, LAM002, LAM003, LAM004}.
- `integration-tests` becomes a matrix over the three integration projects, each with its own results artifact; only the Playwright entry installs Chromium. `unit-tests` is unchanged, matching only `*.Tests.csproj`.
- `acceptance-aspire` becomes a matrix over the `commerce` and `fulfilment` suites, both at `Lamina__Repeat=50`, web specs included. The Commerce Specs project caps `maxParallelThreads` at 10 (conservative), because every web spec copy boots `Folio.Web` in a fresh browser context and 100 boots at once starved the runner and the SUT ([#82](https://github.com/LeeSanderson/Lamina/issues/82)). The Broken, `broken-web` and `channels` checks run on `commerce` only. `acceptance-deployed` is the same suite matrix: each entry starts the AppHost with `--Profile acceptance --Units <units>` and runs that suite through `Sut.Deployed`, web included, and its `commerce` entry runs the `channels` check too. The `channels` check covers C1, C2, C5 and C8 (staff and customer).
- Every job has a `timeout-minutes` of a few times its usual duration (build, unit and integration tests 15, `outdated` 10, the acceptance jobs 45), and `run-xunit` kills the runner and fails when it prints nothing for 10 minutes (`RUN_XUNIT_IDLE_MINUTES`). A hang never counts as the expected failure under `--expect-failure`.
- Acceptance jobs set `Lamina__Evidence__Path=$TEST_RESULTS/evidence`, so evidence files are uploaded with the results.
- Every job that needs a browser runs `pwsh <bin>/playwright.ps1 install --with-deps --only-shell chromium` after building. No cache to start with; one keyed on the Playwright version is added only if install takes more than about 60 s.
- The soak stays `workflow_dispatch` only; each iteration runs both suites at Repeat=50. It isn't phase 2 evidence.
- **Scripts.** Everything in `.github/scripts` (`check-results`, `run-xunit`, `soak`, `verify-exemption`) becomes a .NET 10 file-based app, one file per tool, run as `dotnet run .github/scripts/<tool>.cs -- <args>`. Python and our own `.sh` and `.ps1` files go; the only `.ps1` is Playwright's generated `playwright.ps1`. Any workflow step with branching or a loop moves into a script; one-line commands stay inline. That adds `collect-logs` (container, Aspire CLI and DCP logs after a failure), `outdated` (the §9.2 check) and `unit-tests`, `run-xunit --expect-failure` runs the Broken spec, and `verify-exemption --open-issue` opens the renewal issue. BCL only, with no `#:package`, so the scripts stay outside central package management and `dotnet outdated`. No shared library and no tests for the scripts, but every check mode fails if it finds zero matching results. `check-results` keeps `repeat` and `broken` and gains `channels`, `broken-web` and `violations`.

### 9.1 Coding standards

Both solutions use [Opinionated.DotNet.CodingStandards](https://www.nuget.org/packages/Opinionated.DotNet.CodingStandards) for coding standards. Lamina doesn't maintain its own `.editorconfig` or analyzer set.

`[vendor]` The package bundles Meziantou.Analyzer, Microsoft.CodeAnalysis.NetAnalyzers, BannedApiAnalyzers, SonarAnalyzer.CSharp and StyleCop.Analyzers, a curated editorconfig, and MSBuild props. It enables nullable reference types, treats all warnings as errors, and bans groups of APIs such as culture-sensitive string comparison, `Math.Round` without a `MidpointRounding`, and Newtonsoft.Json. Each ban group can be switched off with an MSBuild property. The package itself is MIT-licensed. `[spike]` SonarAnalyzer.CSharp, which it brings in, has been under the SONAR Source-Available License since 10.x. The owner has accepted that licence for this repository; it's development-only and never ships. If that changes, an MSBuild target can remove Sonar (`ExcludeAssets` can't).

How it's used:

- **One reference for the whole repository.** A `GlobalPackageReference` in the root `Directory.Packages.props`, which the package's own documentation recommends. Every project in `packages/` and `folio/` gets it, with no per-project edits.
- **Pinned to one version**, written as a plain version rather than an exact range such as `[0.0.21]`, because `dotnet outdated` never reports updates for an exact range `[spike]`. It's pre-1.0 (0.0.21 at the time of writing), so every update is reviewed as a deliberate change, with the `dotnet outdated` check (§9.2) flagging new releases.
- **It never reaches users of Lamina.** It's a development dependency, so it doesn't flow into the published Lamina packages. Teams using Lamina keep their own standards. `Lamina.Templates` doesn't add it either.
- **Opt-outs are recorded.** Switching off a ban group or suppressing a rule repository-wide needs an ADR in `docs/adr/`. One-off suppressions need a justification comment.
- **Generated code stays clean.** Source generator output is marked `// <auto-generated/>` so it's excluded from style analysis, and generator snapshot tests compile that output with warnings as errors. Banned-API rules still apply to generated code `[spike]`, so generator output must use only allowed APIs.
- **Project-type exceptions.** Spec and test projects turn off S4261 (Sonar's `Async` suffix rule), because every spec is async (D4) and spec names describe behaviour. Generator and analyzer projects target `netstandard2.0` and use PolySharp for language polyfills.

One useful overlap: its ban on `DateTime.Now` and `DateTimeOffset.Now` (not `UtcNow`) pushes Folio's services towards `TimeProvider`, which per-test time needs anyway (§6.6). LAM004 closes the `UtcNow` gap in projects that use the runtime `[spike]`. `Lamina.Analyzers` (§6.9) stays separate. It enforces the four-layer rules in users' suites, which a general coding-standards package can't know about.

### 9.2 Outdated dependency check

Every CI build runs [`dotnet outdated`](https://github.com/dotnet-outdated/dotnet-outdated) against both solutions.

- **Installed as a local tool.** `dotnet-outdated-tool` is listed in `.config/dotnet-tools.json` and restored with `dotnet tool restore`, so CI and developers run the same version.
- **Run with `--fail-on-updates`** `[primary]`, which returns a non-zero exit code when any dependency has a newer version, and `--output-format markdown`, with the report written to the GitHub Actions job summary.
- **Blocking on `main` and on a nightly build; a warning on pull requests.** A new upstream release shouldn't block an unrelated pull request. But `main` must not stay red, so outdated dependencies get fixed promptly in their own pull request.
- **Exceptions are explicit.** A dependency held back on purpose, such as a major upgrade that needs work, is excluded with `--exclude` in a checked-in script, with the reason in a comment and an issue to remove the exclusion.
- **Packages for newer .NET versions are skipped automatically.** The tool has no target-framework option, and doesn't need one `[primary]`. For each project it offers only package versions that support that project's target framework, so a release built only for `net11.0` isn't reported against our `net10.0` projects. It also skips versions that add a `net11.0` build plus a `netstandard` build that blocks older .NET Core versions with an MSBuild error. The gap: a package whose 11.x release still ships a `net10.0` or `netstandard` build, as `Microsoft.Extensions.*` packages usually do, is reported, because it is compatible. To keep those on the 10.x line, run the check twice: once for the .NET-versioned packages (`--include`) with `--version-lock Major`, and once for everything else (`--exclude`) with no lock. Don't use `--version-lock Major` or `--maximum-version` across all packages, because either would also hide upgrades we want, such as Aspire 17. Not needed yet; add the second run only if 11.x releases of this kind start failing the build.

---

## 10. Build plan

Each phase ends with something that runs. Phase 0 blocked everything else, because each spike tested an assumption the design depends on.

### Phase 0: Spikes (done: go for phase 1)

Every spike passed and no fallback in §11 was needed. The go/no-go is recorded in [Phase 1 go/no-go](https://github.com/LeeSanderson/Lamina/issues/11).

| Spike | Question | Acceptance criterion | Result |
|---|---|---|---|
| S1 | Does generator-based channel expansion work across frameworks and IDEs? | Generated per-channel classes run with readable names under `dotnet test`, Visual Studio, Rider and VS Code, for xUnit v3, TUnit and NUnit. TUnit inheritance requirement confirmed | Pass. [Finding](docs/spikes/s1-channel-generator.md) |
| S2 | Does correlation survive every hop? | One request from Playwright → Blazor WebAssembly → Web BFF → Ordering → Kafka → Loyalty consumer → email stub appears in the stub journal with the right test ID | Pass. [Finding](docs/spikes/s2-correlation.md) |
| S3 | Does a per-test time offset reach everywhere it must? | The offset is honoured over HTTP, in a Kafka consumer and in a job triggered through `/_lamina/jobs`. Every place it isn't honoured is written down | Pass. [Finding](docs/spikes/s3-time-offset.md) |
| S4 | Is the Aspire acceptance profile fast enough? | Skeleton Folio starts with all stubs in under 60 seconds on a GitHub-hosted runner. Record the figure either way | Pass: 22–23 s cold, 5–13 s warm on `ubuntu-latest` with `apache/kafka`. [Finding](docs/spikes/s4-aspire-startup.md) |
| S5 | Can the mobile lane run in CI? | MAUI app plus Appium on an Android emulator runs one spec on a hosted runner. Decide: per-commit, nightly or local only | Deferred to the start of phase 4, where mobile first appears; R5's fallback is cheap |
| S6 | Do the `[verify]` claims hold? | Each `[verify]` tag in this document is either confirmed against source or rewritten | Done by three research tickets (§15); every tag is now `[spike]` or rewritten |
| S7 | Do the coding standards and the outdated check work with this repository's set-up? | The coding-standards package builds the skeleton with zero warnings, including generated code. `dotnet outdated` reports correctly with central package management and `.slnx` solutions | Pass. [Finding](docs/spikes/s7-repo-scaffold.md) |

### Phase 1: Walking skeleton

**Packages:** `Lamina`, `Lamina.XunitV3`, `Lamina.Dsl`, `Lamina.Drivers.Http`, `Lamina.Stubs`, `Lamina.Stubs.WireMock`, `Lamina.Sut.Aspire`, `Lamina.Sut.Deployed`.
**Demo:** Catalogue, Ordering, Payments and Customers with the Web BFF API; payment provider stub (§7.1, "Phase 1 shape").
**Specs:** C1–C3 on the `api` channel.
**CI:** the minimal phase 1 pipeline (§9).

The design decisions are recorded on the [Phase 1: walking skeleton fully specified](https://github.com/LeeSanderson/Lamina/issues/15) map.

Acceptance criteria:

- C1–C3 run in parallel with 50 copies of each, with zero failures over 20 consecutive runs.
- A deliberately broken spec fails with last-observed state, test ID and aliases in the message.
- The same suite runs against `Sut.Aspire` and against `Sut.Deployed` pointed at a running `aspire run`, with no code changes.

How each is proved ([Proving the phase 1 acceptance criteria](https://github.com/LeeSanderson/Lamina/issues/24)):

1. Every `ci.yml` run uses `Lamina__Repeat=50`, and the hand-run `soak.yml` loops 20 of those runs.
2. A permanent spec with the `Broken` trait is left out of normal runs. A CI step runs it on its own, expects it to fail, and checks its message for the last-observed state, the test ID and an alias.
3. The `acceptance-deployed` CI job runs against the AppHost started with `dotnet run`. Locally, it's `aspire run` plus `Lamina__Sut__Provider=deployed`.

Phase 1 is done when each criterion has a "Result" line here, linking its evidence: a green soak run for the first, and a `ci.yml` run on `main` for the other two.

Phase 1 is done ([#27](https://github.com/LeeSanderson/Lamina/issues/27)):

1. Result: pass. [Soak run](https://github.com/LeeSanderson/Lamina/actions/runs/45205062658) at `ba391e9`: 20 consecutive runs of the Commerce specs with `Lamina__Repeat=50`, zero failures. Every `ci.yml` run since repeats each spec 50 times, including [run 45210807870](https://github.com/LeeSanderson/Lamina/actions/runs/45210807870) after the review fixes.
2. Result: pass. The `acceptance-aspire` job of [run 45210807870](https://github.com/LeeSanderson/Lamina/actions/runs/45210807870) runs `StockNeverReachesWhatTheSpecExpects` on its own, sees it fail, and finds the last-observed state, the test ID and an alias in its message.
3. Result: pass. The `acceptance-aspire` and `acceptance-deployed` jobs of [run 45210807870](https://github.com/LeeSanderson/Lamina/actions/runs/45210807870) run the same Specs project, unchanged, against `Sut.Aspire` and against `Sut.Deployed` pointed at the running AppHost.

### Phase 2: Channels, messaging, correlation

**Packages:** `Lamina.Drivers.Playwright`, `Lamina.Drivers.Kafka`, `Lamina.Stubs.Oidc` (with the `Lamina.Stubs.Oidc.Issuer` host, run from source), `Lamina.Runtime` (correlation only), `Lamina.Runtime.AspNetCore`, `Lamina.Runtime.Kafka`, `Lamina.Analyzers` (LAM000–LAM004). Core gains the runtime check, the failure evidence hook, `LaminaBaggage` and connection strings.
**Demo:** Blazor web front end, Kafka, Redis catalogue cache, Fulfilment, Notifications, publisher price push, OIDC, the `Units` setting, and the `Folio.Fulfilment.Acceptance` suite (§7.1, "Phase 2 shape").
**Specs:** C1–C2 on `web` as well; C5, C7, C8 (api and web), F1, F2.
**CI:** the phase 2 pipeline (§9).

The design decisions are recorded on the [Phase 2: channels, messaging and correlation fully specified](https://github.com/LeeSanderson/Lamina/issues/51) map.

Acceptance criteria:

- C1 and C2 pass on both channels from one source file.
- A failing web spec attaches a Playwright trace and the stub journal for that test only.
- Each analyzer rule fails the demo build when violated, shown by a test project of deliberate violations.

How each is proved ([Proving the phase 2 acceptance criteria and CI](https://github.com/LeeSanderson/Lamina/issues/67)):

1. C1 and C2 are `[Channels(Api, Web)]` in one class, so the normal `acceptance-aspire` Commerce run covers both. The `check-results channels` mode asserts each named spec ran and passed on both `Channel=api` and `Channel=web`. CI names C5 and C8 as well, which are `[Channels(Api, Web)]` too.
2. A second permanent `Broken` spec, web only, checks out (so it uses the payment stub) and then fails in `Eventually`. CI runs it alone at `Lamina__Repeat=5`, so five copies with their own test IDs share the stub. The `broken-web` check asserts every copy failed and carries a Playwright trace, a screenshot, a URL and a non-empty payment-stub journal holding only that copy's test ID, read from the attachments embedded in the `-result-xml` report, not the loose files.
3. The `build` job's violations step (§9).

Phase 2 is done when each criterion has a "Result" line here linking a green `ci.yml` run on `main`: the `channels` check, the `broken-web` check and the violations step. The soak isn't phase 2 evidence.

Phase 2 is done ([#70](https://github.com/LeeSanderson/Lamina/issues/70)):

1. Result: pass. The `acceptance-aspire (commerce)` job of [run 47589576382](https://github.com/LeeSanderson/Lamina/actions/runs/47589576382) at `41106a1` runs the Commerce suite with `Lamina__Repeat=50` (700 spec copies passed), then its "Check that C1, C2, C5 and C8 passed on both channels" step (`check-results channels`) finds C1, C2, C5 and both C8 specs passed 50 times on `api` and 50 times on `web`. The `acceptance-deployed (commerce)` job of the same run passes the same check through `Sut.Deployed`.
2. Result: pass. The "Run the Broken web spec 5 times over on its own and check each copy's evidence" step of the `acceptance-aspire (commerce)` job of [run 47589576382](https://github.com/LeeSanderson/Lamina/actions/runs/47589576382) runs `OrderNeverConfirmsWithoutThePaymentWebhook` at `Lamina__Repeat=5`; the `broken-web` check finds all 5 copies failed, each carrying a trace, a screenshot, a URL and a payment-provider journal holding only its own test ID.
3. Result: pass. The `build` job of [run 47589576382](https://github.com/LeeSanderson/Lamina/actions/runs/47589576382) builds `Folio.Violations`, sees the analyzers fail it, and its "Check that exactly LAM001-LAM004 failed it" step (`check-results violations`) reports that exactly LAM001, LAM002, LAM003 and LAM004 failed the build.

### Phase 3: Time and history (version 1)

**Packages:** time support in `Lamina.Runtime` and `TimeDsl`.
**Demo:** Loyalty, FX rates, legacy import. Carried from phase 2: the OIDC refresh grant, the BFF refresher under an offset and the `LifetimeValidator` workaround; `Folio.Acceptance.Shared`, once Loyalty also injects `OrderCompleted`; whether Blazor WebAssembly's `DateTime.Now` follows Playwright's clock.
**Specs:** C4, C6 and L1–L5.

Acceptance criteria:

- Every per-test-offset spec runs in the parallel lane alongside the rest of the suite.
- L1 runs in under 5 seconds, despite covering two years of history.
- `user-docs/concepts/` compares the three temporal strategies using L1, L2 and L4.

### Phase 4: Scale, mobile and adoption

**Spike first:** S5 (mobile lane in CI), deferred from phase 0. Its answer sets whether the mobile lane runs per commit, nightly or locally only.
**Packages:** `Lamina.TUnit`, `Lamina.NUnit`, `Lamina.Reqnroll`, `Lamina.Drivers.Appium`, `Lamina.Templates`, `Lamina.Tool`.
**Demo:** split into per-context suites; contracts; journeys; MAUI app; the AppHost `dev` profile (Keycloak and canned WireMock); a test-only grant on the OIDC issuer for the Mobile BFF's bearer API.

Acceptance criteria:

- The Commerce suite runs on all three test frameworks from the same spec source.
- C1 passes on `mobile`.
- `lamina run` runs every lane and prints a single summary; `lamina shard` splits the parallel lane across four runners with no spec run twice or missed.
- `dotnet new lamina-suite` produces a three-project suite that builds and passes a sample spec against Folio.

### Phase 5: Publish

- Documentation site built from `user-docs/`: the model, a getting-started guide, setup guides, worked examples and one page per temporal strategy.
- `Folio.Naive` comparison with measured results.
- NuGet prefix reservation, SemVer, release automation, licence (MIT proposed).
- Optional: an agent skill that explains the layers and the analyzer rules, for teams writing specs and drivers with coding agents.

---

## 11. Risks

| # | Risk | Validation | Fallback |
|---|---|---|---|
| R1 | Generated subclasses confuse test explorers, or a framework needs extra discovery hooks | S1: **validated** under `dotnet test`, Visual Studio, Rider and VS Code. TUnit needed reflection discovery (§6.2) | Framework-native class-level data sources per adapter. Keep `[Channels]` as the authoring surface. Not needed |
| R2 | Correlation is lost on some hop: Blazor Server circuits, background work, third-party SDKs | S2: **validated** across browser, HTTP and Kafka. S3 found one gap, in-process queues, now covered by a runtime helper (§6.8) | Cookie route as well as headers; Blazor WebAssembly rather than Server (D13); document unsupported hops |
| R3 | Per-test time doesn't reach infrastructure time: Redis TTL, database `now()`, broker timestamps, token lifetimes | S3: **validated** for HTTP, Kafka consumers and triggered jobs. Every unreached clock is listed in §6.6 with its workaround | The workarounds in §6.6 and analyzer LAM004. Scheduled work is tested through the domain; there's no shared clock ([Lamina.Runtime.Jobs](https://github.com/LeeSanderson/Lamina/issues/111)) |
| R4 | Aspire start-up is too slow for a local loop | S4: **not triggered**. 22–23 s cold on a hosted runner against a 60 s limit | `Sut.Deployed` against a long-running `aspire run`. Kept as an optional fast loop (§6.7), not a fallback |
| R5 | Mobile automation is too slow or unreliable for CI | S5, at the start of phase 4 | Nightly lane; mobile covered mainly by BFF contracts |
| R6 | Lamina grows into a framework that knows about domains | Review each package against principles 2 and 9 | Delete the package |
| R7 | Someone takes the `Lamina` name or prefix before we publish | Name confirmed free | Ask nuget.org to reserve the `Lamina.*` prefix as soon as convenient, by email to `account@nuget.org` naming the prefix and the owning account ([ID prefix reservation](https://learn.microsoft.com/nuget/nuget-org/id-prefix-reservation)). It blocks no phase. If refused while the name is unknown, ask again once the first packages are published (phase 5) |
| R8 | A dependency changes to a commercial licence | Licence check in CI. Phase 1 adds Shouldly (BSD-3-Clause), Verify.SourceGenerators and Verify.XunitV3 (MIT), Microsoft.Extensions.TimeProvider.Testing (MIT), Microsoft.IdentityModel.JsonWebTokens (MIT) and Aspire.Npgsql.EntityFrameworkCore.PostgreSQL (MIT; Npgsql under the PostgreSQL licence). Verify 33 added an open source maintenance fee, enforced at build time (SC021); Lamina claims its OpenSource exemption, renewed at most 12 months at a time in `Directory.Build.props` (#48). Phase 2 adds Microsoft.Playwright (MIT), Confluent.Kafka (Apache-2.0), OpenTelemetry.Api (Apache-2.0), Microsoft.AspNetCore.TestHost (MIT), Microsoft.CodeAnalysis.CSharp.Analyzer.Testing (MIT) and Aspire's StackExchange.Redis client (MIT), and builds the OIDC issuer on Microsoft.IdentityModel (MIT). Duende IdentityServer was rejected because its licence forbids redistribution `[spike]` | Keep dependencies few and replaceable. `[practitioner]` FluentAssertions (v8), MassTransit (v9) and MediatR moved to commercial licences in 2025, so none of them is used, even in the demo |
| R9 | The coding-standards package is pre-1.0 and its rules change between releases, breaking the build because warnings are errors | Pinned version (§9.1) | Update it in a dedicated pull request; turn off a new rule by ADR if it conflicts with a Lamina decision |
| R10 | `dotnet outdated` doesn't handle central package management or `.slnx` correctly | S7: **validated**, provided no package is pinned with an exact range (§9.1) | Run it per project; or replace it with `dotnet list package --outdated`, which is part of the SDK. Not needed |

---

## 12. Decision register

| # | Decision | Rationale | Rejected |
|---|---|---|---|
| D1 | No custom test runner | Frameworks already handle discovery, IDE integration, filtering and parallelism. A runner would cost more than everything else combined. The repository runs `dotnet test` in Microsoft.Testing.Platform mode (§9), which is the frameworks' own platform, not a Lamina runner | Own runner; Microsoft.Testing.Platform extension in v1 (reconsider after phase 4) |
| D2 | Channel expansion by source generator | One mechanism across all frameworks; each channel is a visible, filterable test class | Native data sources per framework (three implementations, uneven class-level support); one run per channel via environment variable (loses side-by-side reporting) |
| D3 | Channels are open strings with typed constants | Teams have channels Lamina can't predict: CLI, partner API, back office | Built-in enum |
| D4 | Specs and DSLs are async | Every driver technology is async. `await` is the one piece of plumbing allowed in specs | Synchronous wrappers (deadlock risk, hidden blocking) |
| D5 | Arrangement DSLs pinned to the default channel, whole DSLs at a time, signing in as their own arranging user | Keeps UI channels for the behaviour under test; large speed gain. Pinning whole DSLs lets a spec see which steps are pinned ([Arrangement pinning](https://github.com/LeeSanderson/Lamina/issues/56)) | Arrange through the current channel; pinning per capability; a per-spec opt-out |
| D6 | Correlation as W3C baggage, with a cookie fallback | `[official docs]` .NET 10's default propagator uses W3C baggage, so most hops work without Lamina code. The cookie covers browsers and WebSockets | Custom headers only |
| D7 | Three temporal strategies, no shared clock | Matches the preference order: domain paths first. A shared clock only fires a schedule when the scheduler reads it, which most .NET schedulers don't, and it forces a serial lane; scheduled work is tested through an "as at" endpoint plus a unit-tested schedule ([ADR 0012](docs/adr/0012-no-scheduler-document-workarounds-for-external-scheduler-libraries.md)) | One global clock for everything; a fourth, shared-clock strategy in a serial lane |
| D8 | Runtime inert by default and refuses Production | Test hooks in production code are a real risk; the fence must be on by default | Compile-time exclusion only (needs a separate build for acceptance) |
| D9 | Stub rules keyed by alias; cleanup per test only | Parallel specs must never see each other's rules; global resets break running specs | Reset stubs between tests |
| D10 | `net10.0` only; .NET 8 and 9 not supported | `[official docs]` .NET 8 and 9 are out of support. One target keeps the generator, analyzers and runtime simple, and lets the code rely on .NET 10 behaviour such as W3C baggage propagation by default. The one exception: source generator and analyzer projects target `netstandard2.0`, because Roslyn components must | Multi-targeting `net8.0`/`net9.0` |
| D11 | xUnit v3 adapter first, TUnit and NUnit in phase 4 | `[reasoning]` xUnit is the most common choice in the .NET teams we work with. Prove the core on one framework first | All three at once |
| D12 | Demo uses Kafka directly (the `apache/kafka` image) and its own `TimeProvider` scheduler | Avoids commercial-licence messaging libraries and schedulers that don't use `TimeProvider`. `apache/kafka` is Apache-2.0; Redpanda, the original choice, is under BSL 1.1, and phase 0 showed `apache/kafka` starts fast enough (§6.7). `kafka-native` and Redpanda remain one-line swaps | MassTransit; Quartz.NET or Hangfire in v1; Redpanda as the default broker |
| D13 | Web front end is Blazor WebAssembly hosted by the Web BFF | Browser calls carry headers and cookies on every request, same origin, no preflight. Blazor Server runs UI logic inside a circuit, outside the request that carried the correlation | Blazor Server; separate React SPA (adds a toolchain unrelated to the point) |
| D14 | Version 1 is the sixteen packages phases 1–3 need, and no more | Principle 9: every package must be needed by the demo | Shipping every package in §5 at once |
| D15 | Coding standards come from Opinionated.DotNet.CodingStandards, applied repository-wide and never passed to users | One maintained bundle of analyzers and style rules instead of our own; warnings as errors from day one | A hand-maintained `.editorconfig` and analyzer list; adding the package to user templates |
| D16 | `dotnet outdated` on every CI build: blocking on `main` and nightly, a warning on pull requests | Dependencies stay current without unrelated pull requests failing | Dependabot alone (doesn't fail a build); checking only on a schedule |

---

## 13. Deliberately excluded

- **Discovery and collaboration tooling.** Example Mapping and specification workshops are where a lot of the value is. They're human practices; tooling would get in the way.
- **A Gherkin engine.** Reqnroll exists. `Lamina.Reqnroll` lets its users keep layers 2–4.
- **Domain DSLs or a "generic driver".** Principle 2.
- **Automatic retries of failed specs.** They hide real race conditions. Flake tracking and quarantine instead.
- **Direct database seeding helpers.** They bypass the system's invariants. State is set up through public interfaces.
- **Performance and capacity testing.** A different question with different tooling.
- **Contract testing.** PactNet and schema checks do this. Lamina's stubs should be verified by them, not replace them.
- **Later, if asked for:** RabbitMQ and Azure Service Bus drivers and runtime packages, a gRPC driver, `Lamina.Sut.Compose`, living-documentation generation from spec metadata, querying OpenTelemetry backends for failure traces.

---

## 14. Open items

1. **Name.** Confirmed free on NuGet. Reserve the `Lamina.*` prefix (R7 says how; it blocks no phase) and check the GitHub organisation or repository name.
2. **Second framework.** TUnit or NUnit first in phase 4? Decide on client demand.
3. **Gherkin positioning.** How prominent should the Reqnroll adapter be in documentation? Some clients will only adopt through Gherkin.
4. **Stub abstraction.** Resolved: keep `Lamina.Stubs`. The keying guard, per-spec cleanup, run-start defaults and webhooks sent from the test process are backend-neutral, and the WireMock specifics stay in `Lamina.Stubs.WireMock` (§6.5; [Stub abstraction over WireMock](https://github.com/LeeSanderson/Lamina/issues/22)).
5. **Living documentation.** What format, and is it worth building, given spec names and generated channel classes already read well in test reports?
6. **Licence and ownership.** MIT under a Codurance GitHub organisation, or personal?

---

## 15. References

**The model**

- Dave Farley, *Continuous Delivery* (with Jez Humble, 2010), chapter 8 "Automated Acceptance Testing", for the application driver layer `[primary]`; *Modern Software Engineering* (2021); and his ATDD training and Continuous Delivery channel talks for the four-layer framing `[primary]`.

**Platform facts**

- [.NET 10 breaking change: default trace context propagator is W3C](https://learn.microsoft.com/en-ie/dotnet/core/compatibility/core-libraries/10.0/default-trace-context-propagator) `[official docs]`
- [Aspire testing overview](https://aspire.dev/testing/overview/) `[official docs]`
- [.NET 8 and .NET 9 end of support, 10 November 2026](https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/) `[official docs]`

**Tooling**

- [Opinionated.DotNet.CodingStandards on NuGet](https://www.nuget.org/packages/Opinionated.DotNet.CodingStandards) `[vendor]`
- [dotnet-outdated on GitHub](https://github.com/dotnet-outdated/dotnet-outdated) `[primary]`

**Dependency licences**

- [InfoQ: Fluent Assertions v8 licence change](https://www.infoq.com/news/2025/01/fluent-assertions-v8-license) `[practitioner]`
- [Milan Jovanović: MediatR and MassTransit going commercial](https://milanjovanovic.tech/blog/mediatr-and-masstransit-going-commercial-what-this-means-for-you) `[practitioner]`
- [MassTransit v9 announcement](https://masstransit.io/introduction/v9-announcement) `[primary]`

**Checked in phase 0** (the sources behind `[spike]` tags)

- TUnit `[InheritsTests]` requirement: confirmed by test in [S1](docs/spikes/s1-channel-generator.md); first seen in [TUnit PR #3061](https://github.com/thomhurst/TUnit/pull/3061).
- `TimeProvider` in ASP.NET Core authentication: [ASP.NET Core authentication and TimeProvider](https://github.com/LeeSanderson/Lamina/issues/8) (findings on branch `research/auth-timeprovider`).
- Boa Constrictor and other Screenplay libraries: [Boa Constrictor's current scope](https://github.com/LeeSanderson/Lamina/issues/10) (branch `research/boa-constrictor`).
- Licences of every dependency and bundled analyzer: [Licences of dependencies and bundled analyzers](https://github.com/LeeSanderson/Lamina/issues/9) (branch `research/dependency-licences`). All MIT, Apache-2.0 or BSD except SonarAnalyzer.CSharp (accepted, §9.1) and Redpanda (replaced, D12).
- `dotnet outdated` with central package management and `.slnx`: [S7](docs/spikes/s7-repo-scaffold.md).
- Correlation, time offset and start-up time: [S2](docs/spikes/s2-correlation.md), [S3](docs/spikes/s3-time-offset.md), [S4](docs/spikes/s4-aspire-startup.md).

**Checked for phase 2** (research tickets; findings on unmerged `research/*` branches)

- Playwright on xUnit v3, tracing, attachments, headers and cookies, browsers in CI: [Playwright for .NET on xUnit v3](https://github.com/LeeSanderson/Lamina/issues/52) (branch `research/playwright-xunit-v3`).
- Build vs library for the OIDC issuer, the BFF flow, sign-in without a login UI: [A minimal OIDC issuer for tests](https://github.com/LeeSanderson/Lamina/issues/53) (branch `research/minimal-oidc-issuer`).
- Probe consumer, baggage on Kafka, broker timestamps, topics: [Kafka probe mechanics](https://github.com/LeeSanderson/Lamina/issues/54) (branch `research/kafka-probe-mechanics`).
- Reading `LaminaLayer`, symbol-based rules, generated code, analyzer testing and packaging: [Roslyn analyzer mechanics for layer rules](https://github.com/LeeSanderson/Lamina/issues/55) (branch `research/roslyn-analyzer-mechanics`).
