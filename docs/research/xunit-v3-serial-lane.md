# Running a serial lane on xUnit v3

Research for [Running a serial lane on xUnit v3](https://gh.ali360.cloudns.ch/LeeSanderson/Lamina/issues/104), part of the map [Phase 3: time and history fully specified](https://gh.ali360.cloudns.ch/LeeSanderson/Lamina/issues/103). The question: how can a `Lane=serial` spec class (a `[Temporal(SharedClock)]` spec, Plan.md §6.6) run with nothing else running at the same time, while the rest of the suite runs in parallel mode `all`? And how can `TimeDsl` tell, at run time, that a spec is **not** in the serial lane?

Date: 2026-12-19. Sources were read at these revisions:

- xunit.v3 **4.0.4**, the version pinned in `Directory.Packages.props`. Source tag `v3-4.0.4`, commit [`bc682a7`](https://gh.ali360.cloudns.ch/xunit/xunit/tree/bc682a75656bb3858e8726ac8e219c256943d5ea), released 2026-12-04.
- The xUnit issues [#3629](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3629) and [#3630](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3630), both fixed in 4.0.2.
- This repo's `xunit.runner.json`, `global.json` (MTP runner) and `RepeatingDiscoverer`.
- Background: [xUnit v3 extension points](https://gh.ali360.cloudns.ch/LeeSanderson/Lamina/blob/research/xunit-v3-extension-points/docs/research/xunit-v3-extension-points.md) (4.0.3). The scheduler and runner files did not change between 4.0.3 and 4.0.4 in the parts used here, except as noted.

Source links below are at commit `bc682a7`. In the links, `core/` means `src/xunit.v3.core/`. **From source** means I read the code but didn't run it. **Run** means a throwaway experiment confirmed it (section 6).

## Answers

1. **Recommended: a collection with `DisableParallelization = true`.** Put every serial-lane spec class in one collection whose definition has `[CollectionDefinition(..., DisableParallelization = true)]`. Under mode `all` **and** mode `collections`, xUnit runs that collection after every parallel collection has finished, through a scheduler gate that lets no other test in. Inside it, tests run one at a time. Lamina doesn't need the generator for this. `[Temporal(SharedClock)]` can itself implement xUnit's `ITraitAttribute` (to emit `Lane=serial`) and `ICollectionAttribute` (to name the collection). xUnit finds attributes by interface, and through base classes. The one thing Lamina can't ship from a package is the definition class. xUnit looks for it only among the **public** types of the test assembly.
2. **Class-level opt-out (`[TestClass(DisableParallelization = true)]`, new in 4.0) also isolates the spec, but only in mode `all`.** In mode `collections` it is silently ignored, and the spec runs next to other collections (**run**). It also runs at an unpredictable point in the run, often first.
3. **Separate `dotnet test` runs by trait filter** isolate only if the serial run also sets `--parallel none` and nothing else uses the SUT at the same time. They cost a second SUT start (20–40 s on the S4 numbers) and give no in-process guard: a run without the filter runs shared-clock specs in parallel, and nothing notices.
4. **Every xUnit option guarantees exclusion only for test code.** That is the test class constructor, `InitializeAsync`, `Before` attributes, the test method, `After` attributes and `DisposeAsync`. It doesn't cover fixture setup and teardown, fixture lifecycle notifications, or work the SUT is still doing for tests that have already finished.
5. **`Lamina:Repeat` copies of a serial spec run one after another**, so a serial spec costs N times its duration. Nothing overlaps it, so all of that is added to the wall-clock time.
6. **Detection.** Reliable in every mode: `TestContext.Current.TestCollection is IXunitTestCollection { DisableParallelization: true }`. Add the `Lane` trait check (`TestContext.Current.Test.Traits`) for a clear message. A process-wide count of live spec scopes is a useful backstop, but on its own it is a flaky detector.

## 1. How xUnit 4.0.4 serialises a test in mode `all`

### The scheduler gate

All tests in one assembly share one `ExecutionScheduler`. It has a gate with two counters, `parallelCount` and `sequentialCount` ([core/Framework/ExecutionScheduler.cs L109-L154](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Framework/ExecutionScheduler.cs#L109-L154)):

- A **parallel** task gets in if `parallelCount > 0 || sequentialCount == 0`.
- A **sequential** task gets in only if `parallelCount == 0 && sequentialCount == 0`.

So while a sequential task holds the gate, no parallel task can get in, and no other sequential task can either. The doc comment says the same: a sequential task "will not be run at the same time as any other parallel or sequential task" (L188-L200). The xUnit docs promise: "Any test which is opted out of parallelism will be guaranteed not to run in parallel against any other test" ([Running tests in parallel](https://xunit.net/docs/running-tests-in-parallel)).

Two side effects, from source:

- **A sequential task can starve.** New parallel tasks still get in while `parallelCount > 0`, so a waiting sequential task waits until the parallel count falls to zero.
- **When the gate empties, every waiter wakes** (L159-L168, the fix for [#3630](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3630)). Whichever takes the lock first wins. So a sequential task can run at the start of the run or in a lull in the middle, not only at the end.

### Where the gate sits

In mode `all`, every **test** goes through `Scheduler.RunParallelTask` ([core/Runners/Core/CoreTestRunner.cs L56-L69](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestRunner.cs#L56-L69)). That wraps steps 4-9 of the per-test order in the extension-points research: constructor, `InitializeAsync`, `Before`, the method, `After`, and `DisposeAsync`.

Each level (assembly, collection, class, method, test case) does the same thing in mode `all`. It starts every child that hasn't opted out at once. It waits for them. Then it runs each opted-out child through `Scheduler.RunSequentialTask`, one after another:

- assembly → collections: [CoreTestAssemblyRunner.cs L83-L129](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestAssemblyRunner.cs#L83-L129)
- collection → classes: [CoreTestCollectionRunner.cs L64-L108](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestCollectionRunner.cs#L64-L108)
- class → methods: [CoreTestClassRunner.cs L65-L110](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestClassRunner.cs#L65-L110)
- method → test cases: [CoreTestMethodRunner.cs L58-L102](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestMethodRunner.cs#L58-L102)
- test case → tests: [CoreTestCaseRunner.cs L57-L101](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestCaseRunner.cs#L57-L101)

Inside an opted-out collection, class or test, the context's `ParallelMode` becomes `None` ([CoreTestCollectionRunnerContext.cs L46-L51](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestCollectionRunnerContext.cs#L46-L51), the same in [CoreTestClassRunnerContext.cs L46-L51](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestClassRunnerContext.cs#L46-L51) and [CoreTestRunnerContext.cs L47-L52](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestRunnerContext.cs#L47-L52)). So everything below it runs in sequence and doesn't go through the gate again.

### What the gate does not cover

These run **outside** the gate, so they can overlap a serial test (from source):

- Class fixture and collection fixture creation and disposal for other classes and collections. For example, class A's last test leaves the gate, a serial test gets in, and class A's class fixture is disposed while the serial test runs.
- Fixture `OnTestStarting` and `OnTestFinished` notifications (steps 2 and 10) and result reporting.
- Anything the SUT is still doing for earlier tests: Kafka consumers, outbox relays, hosted services and scheduled jobs. xUnit knows nothing about these.

Lamina has only an assembly fixture (`LaminaFixture<TSuite>`), created before the first test and disposed after the last. So the first two points don't matter for Lamina today. The third point is a question for the SUT side (see **Surprises**).

### A bug fixed in 4.0.2

[#3629](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3629), "`DisableParallelization` tests can run concurrently", reported against 4.0.1, is exactly this ticket's scenario. It was fixed in `4.0.2-pre.6`, so the pinned 4.0.4 has the fix. Never pin Lamina below 4.0.2.

## 2. The options

### A. Separate `dotnet test` runs selected by trait filter

The repo runs tests through Microsoft.Testing.Platform (`global.json` `"test": {"runner": "Microsoft.Testing.Platform"}`). xUnit's MTP options include `--filter-trait`, `--filter-not-trait`, the VSTest `--filter "Lane!=serial"`, the query language `--filter-query`, and `--parallel none|collections|all` ([src/common/MicrosoftTestingPlatform/CommandLineOptionsProvider.cs L88-L93, L138-L215, L427-L434](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/common/MicrosoftTestingPlatform/CommandLineOptionsProvider.cs#L427-L434)). Filter types can't be combined.

- **Guaranteed exclusion?** Only with all of these:
  - The serial run also passes `--parallel none`. Without it, `xunit.runner.json`'s `"parallelMode": "all"` applies, and the shared-clock specs run in parallel with **each other**.
  - The two runs are sequential.
  - No other process uses the same SUT at the same time. `dotnet test` on a solution runs test projects in parallel, so this matters with a deployed SUT.
  - Nothing inside the process enforces any of this. A plain `dotnet test` with no filter runs shared-clock specs in the parallel lane, and nothing notices.
- **Wall-clock cost:** the serial specs' total time plus a second process and a second SUT start. That is 20–40 s per suite on the [S4 spike numbers](../spikes/s4-aspire-startup.md), more than any realistic serial lane. CI also needs two steps and two result files.
- **`Lamina:Repeat`:** each run expands separately. With `--parallel none`, copies run one after another.
- **Detection:** the trait is there, but the spec can't see whether the run used `--parallel none` (see section 4).

### B. A collection with `DisableParallelization = true` (recommended)

```csharp
[CollectionDefinition("Lamina serial lane", DisableParallelization = true)]
public sealed class LaminaSerialLane;   // must be public, in the test assembly
```

- **How xUnit finds the definition.** The test class names the collection through any attribute that implements `ICollectionAttribute` (`Name`, `Type`). `TestCollectionFactoryBase` looks the name up in `TestAssembly.CollectionDefinitions` and copies `DisableParallelization` from the definition ([core/Framework/TestCollectionFactoryBase_reflection.cs L23-L43](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Framework/TestCollectionFactoryBase_reflection.cs#L23-L43)). If no definition is found, the collection is made with `disableParallelization: false`, **silently**. Definitions come from `testAssembly.GetExportedTypes()` ([core/Utility/ExtensibilityPointFactory.TestCollection_reflection.cs L102-L129](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Utility/ExtensibilityPointFactory.TestCollection_reflection.cs#L102-L129)). So the class must be **public** and in the **spec assembly**. A definition inside `Lamina.XunitV3.dll` is not seen.
- **Guaranteed exclusion?** Yes, for test code (section 1). The assembly runner splits off opted-out collections in **any** mode except `none` (`CoreTestAssemblyRunner.RunTestCollections`, L89-L91, L101-L102). In mode `none`, everything runs in sequence anyway. **Run:** with `-parallelMode all -maxThreads unlimited`, `all -maxThreads 10` (this repo's setting) and `collections`, a live-scope counter read 1 throughout every serial test.
- **Wall-clock cost:** the sum of the serial specs' durations, plus the tail of the parallel lane. The serial collection starts only once every parallel collection's task has finished (L112-L126), so it always runs **last**, and nothing overlaps it. The last parallel tests then run alone, without other work in parallel. In the experiment, 4 serial tests of about 0.3 s each added about 1.25 s to a 0.2 s parallel lane.
- **`Lamina:Repeat`:** inside the collection, `ParallelMode` is `None`, so all copies run one after another: N × the spec's duration. `RepeatingDiscoverer` copies the test case's own `DisableParallelization`. The collection flag doesn't come from the test case, so the copies stay in the lane.
- **Ordering:** the serial lane runs last, by its own rules, and each serial test runs alone. A shared-clock spec must still reset the clock in `DisposeAsync`, but no parallel spec ever runs after it in the same assembly.
- **Interaction with user `[Collection]`:** a class with two `ICollectionAttribute`s throws "More than one collection attribute was found" (L37-L40). A shared-clock spec can't also join a user collection.

### C. Class-level opt-out: `[TestClass(DisableParallelization = true)]`, or any attribute implementing `ITestClassAttribute`

- `XunitTestClass.DisableParallelization` reads the first `ITestClassAttribute` on the class ([core/ObjectModel/Reflection/XunitTestClass_reflection.cs L40, L85-L86](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/ObjectModel/Reflection/XunitTestClass_reflection.cs#L85-L86)).
- **Only honoured in mode `all`.** The interface's doc comment says: "This value is only used when the test project ParallelMode is All" ([core/Abstractions/Attributes/ITestClassAttribute_reflection.cs](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Abstractions/Attributes/ITestClassAttribute_reflection.cs)). `CoreTestCollectionRunner.RunTestClasses` only splits classes when the mode is `all` (L70-L71). **Run:** with `-parallelMode collections`, all 4 serial tests failed the "nothing else is live" assertion.
- The parallel mode is a runner setting. The command line beats `xunit.runner.json`, which beats the assembly attribute ([core/Runners/Core/CoreTestAssemblyRunnerContext.cs L66-L72](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Runners/Core/CoreTestAssemblyRunnerContext.cs#L66-L72)). So anyone who runs `--parallel collections` loses the isolation without a warning.
- **Wall-clock cost:** the same total as option B, but the serial class's collection starts at once. It asks for the sequential gate straight away, and often gets it **before** the parallel tests do. **Run:** in every run the serial tests ran first, and the parallel tests waited behind them (this is [#3630](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3630)'s shape). Where in the run they land depends on timing.
- **`Lamina:Repeat`:** as B. Copies run one after another.

### D. Method- or row-level opt-out: `[Fact(DisableParallelization = true)]`, `TheoryDataRow.DisableParallelization`

Same gate, only in mode `all`. It doesn't fit: it is per method, the spec author writes the `[Fact]`, and a plain `[Fact]` silently stays parallel.

### E. Custom orderers or a custom collection factory

The orderers (`ITestCollectionOrderer`, `ITestClassOrderer`, `ITestMethodOrderer`, `ITestCaseOrderer`) only set the **start** order. In mode `all`, everything that isn't opted out starts at once, so an orderer gives no exclusion. A custom `IXunitTestCollectionFactory` (through `CollectionBehavior`) could put serial specs in a disabled collection without a definition class. But it replaces xUnit's collection-per-class behaviour for every class, and it gives nothing that option B with a public definition class doesn't.

### F. `ParallelMode.None` for the whole assembly, or a separate serial assembly

Mode `none` isolates trivially and throws away the parallel lane. A separate test project for shared-clock specs is option A with its own SUT start. It has no advantage over B.

## 3. Lamina can do it without the generator

xUnit finds attributes by **interface**, not by concrete type: `FindCustomAttributes<T>` keeps any attribute whose type `typeof(T).IsAssignableFrom` ([src/xunit.v3.common/Extensions/ReflectionExtensions_reflection.cs L69-L88](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.common/Extensions/ReflectionExtensions_reflection.cs#L69-L88)). Type attributes are read with inheritance: base classes are walked, and attributes whose `AttributeUsage.Inherited` is true are kept (L120-L152). Both class traits (`ITraitAttribute`, via `ExtensibilityPointFactory.GetClassTraits`) and the collection attribute (`ICollectionAttribute`) are found this way.

So one attribute on the abstract spec class can do the whole job for every generated channel subclass:

```csharp
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class TemporalAttribute(TemporalStrategy strategy) : Attribute, ITraitAttribute, ICollectionAttribute
{
    // Lane=serial only for SharedClock; the parallel strategies emit nothing here
    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() => ...;
    public string Name => "Lamina serial lane";   // problem: see below
    public Type? Type => null;
}
```

**Run:** a `SharedClockAttribute : ITraitAttribute, ICollectionAttribute` on an abstract base, with two sealed subclasses, gave `Lane=serial` in `-list traits` and in `TestContext.Current.Test.Traits`. With a public `[CollectionDefinition("Lamina serial lane", DisableParallelization = true)]` in the test assembly, the tests ran last, alone, in modes `all` and `collections`.

Problem: `ICollectionAttribute.Name` is a property, so a `[Temporal(PerTestOffset)]` class would also join the serial collection. There are three ways out:

- Use a separate `[SharedClock]` attribute.
- Have `[Temporal]` return a per-class default name for the parallel strategies. This needs care: the default per-class collection name is built by `CollectionAttribute.GetCollectionNameForType`, and it must match.
- Have the channel generator emit `[Collection("Lamina serial lane")]` on the subclasses. Plan.md §6.6 already gives the generator the `Lane=serial` trait job.

The definition class still has to be in the spec assembly. The channel generator can emit it, or `Lamina.XunitV3` can add it as a source file through `buildTransitive`. The `TimeDsl` check in section 4 catches a missing definition at once.

## 4. Telling that a spec is not in the serial lane

`TestContext.Current` gives no effective `ParallelMode` (members in [core/ITestContext.cs](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/ITestContext.cs)). `IXunitTestAssembly.ParallelMode` reflects only the assembly attribute, not `xunit.runner.json` or the command line. What a spec can read:

| Check | What it tells | Reliable? |
|---|---|---|
| `TestContext.Current.Test.Traits["Lane"]` contains `serial` | The spec is **declared** serial | Always available, but says nothing about how xUnit runs it |
| `TestContext.Current.TestCollection is IXunitTestCollection { DisableParallelization: true }` | xUnit **will** run the collection through the sequential gate in modes `all` and `collections`; mode `none` is serial anyway | **Yes, deterministic.** It also catches a missing or non-public definition (the flag is then false) |
| `TestContext.Current.TestClass is IXunitTestClass { DisableParallelization: true }` | The class opted out | Only means something in mode `all`; true but useless under `collections` (option C) |
| A process-wide count of live Lamina spec scopes: increment in `LaminaSpec.InitializeAsync`, decrement in `DisposeAsync`, both inside the gate | Whether another spec is live **right now** | A backstop only. A parallel-lane spec that happens to be alone passes, so used alone it fails only some of the time |
| The effective mode from `ITestFrameworkExecutionOptions.ParallelMode()` ([core/Extensions/TestFrameworkOptionsReadExtensions.cs L348-L370](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.core/Extensions/TestFrameworkOptionsReadExtensions.cs#L348-L370)) | The real mode | Only reachable by overriding the executor in `LaminaTestFramework`, which ADR-0003 keeps discovery-only. Not needed with the collection check. Not run |

**Recommended rule for `TimeDsl`** (moving the shared clock):

1. If the `Lane` trait isn't `serial`, fail: "This spec moves the shared clock but isn't marked `[Temporal(SharedClock)]`…".
2. If the collection's `DisableParallelization` is false, fail: "…marked serial, but its collection isn't the serial lane (is the public `LaminaSerialLane` collection definition missing?)".
3. Optional backstop: if the live-scope count is above 1, fail and name the other live test IDs.

## 5. Surprises

- **Exclusion covers test code, not the SUT.** xUnit stops other **tests** from running. It doesn't stop the SUT from processing work that earlier parallel specs started, such as Kafka consumers, outbox relays, booking-queue drains and scheduled jobs. Those can run while a shared-clock spec moves the clock, and they **see** the shared offset (`LaminaTimeProvider` adds it for everyone). Option B helps, because the lane runs last. But the shared clock design needs its own quiescence or tolerance story. This affects "The shared clock and the serial lane" and `Lamina.Runtime.Jobs`: jobs triggered by the schedule see the shared clock (Plan.md §6.6), so a scheduler tick inside the serial window fires against the moved clock.
- **Class-level opt-out is silently ignored in mode `collections`.** One `--parallel collections` on the command line turns the serial lane parallel with no warning.
- **A missing definition fails silently too.** Without a public `[CollectionDefinition]` in the spec assembly, the named collection is just another parallel collection. That is why the `TimeDsl` collection check is needed.
- **Repeat multiplies the serial lane.** `Lamina:Repeat=50` makes each serial spec run 50 times, one after another. A 2 s shared-clock spec adds 100 s. `RepeatingDiscoverer` could skip copies for test methods whose class is in the serial lane. It can see the class's traits and collection at discovery.
- **The repo isn't on unlimited threads.** Both Folio suites' `xunit.runner.json` use `"parallelAlgorithm": "conservative", "maxParallelThreads": 10`, not unlimited as the ticket assumes. Option B behaves the same under both (**run**).
- **Pre-4.0.2 xUnit breaks the guarantee** ([#3629](https://gh.ali360.cloudns.ch/xunit/xunit/issues/3629)). Keep the floor at 4.0.2 or higher.
- **The deprecated in-process switch `-parallel all` means "assemblies and collections"**, so it sets mode `collections` ([src/xunit.v3.runner.common/Parsers/CommandLineParserBase.cs L265-L269, L684-L704](https://gh.ali360.cloudns.ch/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/src/xunit.v3.runner.common/Parsers/CommandLineParserBase.cs#L684-L704)). The MTP `--parallel all` does mean mode `all`. Docs or scripts that run the test exe directly must use `-parallelMode all`.
- **Cross-process exclusion is out of xUnit's reach.** The gate is per test assembly. Two suites against one deployed SUT (`Lamina.Sut.Deployed`) can still overlap.

## 6. Experiment

This was a throwaway console project (not in the repo) on xunit.v3 4.0.4, .NET 10.0.16, run with the in-process runner. It had:

- an abstract base with a custom `ITraitAttribute` + `ITestClassAttribute` (then `ICollectionAttribute`) attribute, and two sealed subclasses with two `[Fact]`s each;
- a 40-row parallel theory;
- a static counter of live tests, incremented in `InitializeAsync` and decremented in `DisposeAsync`. Each serial test asserted it stayed at 1 for 200 ms.

| Variant | `-parallelMode all -maxThreads unlimited` | `all -maxThreads 10` (conservative) | `collections` |
|---|---|---|---|
| Class-level (`ITestClassAttribute`) | pass; the serial tests ran **first** | pass; ran first | **4 of 4 serial tests fail** |
| Collection-level (`ICollectionAttribute` + public definition) | pass; ran **last** | pass; ran last | pass; ran last |

In both variants the `Lane=serial` trait reached `TestContext.Current.Test.Traits`, and the matching `DisableParallelization` flag read true.
