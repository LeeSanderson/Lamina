# Lamina

Lamina is four-layer acceptance testing for .NET: specs in domain language, DSLs, drivers, and the system under test. This glossary holds the terms the project has sharpened; Plan.md §3 holds the rest until they are.

## Language

### System under test

**System under test (SUT)**:
The deployed system a suite's specs exercise, seen only from outside through its endpoints.
_Avoid_: app, environment, target

**SUT provider**:
The part of a suite that starts or locates the system under test once per run and reports its endpoints. Which provider a run uses is chosen by configuration, never by code.
_Avoid_: host, launcher, SUT mode

**Deployable unit**:
A group of services released and started together, such as Commerce or Fulfilment. A suite's system under test is one or more units.
_Avoid_: bounded context, subsystem, app

**Endpoint**:
A named address on the system under test, named after the deployable unit or stub it reaches, such as `web-bff` or `payment-provider`. The same name is used however the system was started.
_Avoid_: service URL, base address

**Run start**:
The moment after the system under test is ready and before any spec runs, when run-level set-up such as stub defaults happens once.
_Avoid_: global setup, bootstrap

### Channels and DSLs

**Default channel**:
The suite's fastest channel, through which arrangement always runs and on which a capability with no driver for the spec's channel falls back.
_Avoid_: primary channel, base channel

**Actor DSL**:
A DSL whose steps run through the spec's own channel, because they are the behaviour under test.
_Avoid_: channel DSL, behaviour DSL

**Arrangement DSL**:
A DSL pinned to the default channel, whatever the spec's channel: it puts the system into the state a spec starts from, and may check outcomes the spec's channel needn't show. It acts as its own arranging user, never as the actor the spec signed in as.
_Avoid_: setup DSL, fixture DSL, pinned DSL

**External-party DSL**:
A DSL that speaks as a system outside the system under test, such as a publisher or another deployable unit, sending it what that party would send. It belongs to no channel, because the outside party never uses one.
_Avoid_: upstream DSL, stub DSL

**Arrangement pinning**:
Running every step of an arrangement DSL through the default channel, so setup stays fast and the spec's channel is spent only on the behaviour under test.
_Avoid_: channel override

### Layers

**Layer**:
One of the four tiers a suite's code is split into (spec, DSL, driver) above the system under test. Each acceptance project belongs to exactly one, and each may lean only on the tier below.
_Avoid_: tier, level

**Capability**:
What a DSL asks of the system through its drivers, stated as an interface the DSL takes in and each channel's driver implements. A DSL never hands a capability on to specs.
_Avoid_: driver interface, port

**Infrastructure**:
The libraries that reach the system under test or a stub directly, such as a browser, an HTTP client, a broker client or Lamina's own drivers. Specs and DSLs never touch it; only the suite class that wires drivers may name it.
_Avoid_: plumbing, transport

### Failures

**Failure evidence**:
The files and text attached to a failing spec to explain it, such as a browser trace, a screenshot or a stub's journal for that spec, gathered only from what the spec used.
_Avoid_: diagnostics, artefacts

### Identity

**Arranging user**:
The identity an arrangement DSL acts as, one per spec. It is never one of the spec's actors and holds whatever roles arranging needs.
_Avoid_: admin, setup user, system user

### Correlation

**Test context**:
The test ID (and, from phase 3, the time offset) that travels with a spec's work through the system under test, so everything that work causes can be traced back to the spec.
_Avoid_: correlation context, ambient context

**Context carry**:
Taking the test context with a piece of work across a hop the platform doesn't propagate on its own, such as an in-process queue, a stored row or a consumed message.
_Avoid_: context flow, propagation

**Runtime check**:
The round trip at run start that proves each named service has the runtime enabled, receives the test context and applies its time offset, before any spec runs.
_Avoid_: echo test, correlation probe

### Time

**Spec clock**:
The time a spec's work sees: real time moved by the spec's own offset, or in a shared-clock spec by the shared clock's. The spec moves it only through the time vocabulary, and everything the test sends on the spec's behalf is stamped from it.
_Avoid_: virtual time, fake clock, test time

**Shared clock**:
A time offset every service applies to its own time, set from outside the system, so it also reaches work that no spec's request or event touches, such as a scheduled run. Moving it moves time for every spec at once, so only a spec in the serial lane may move it.
_Avoid_: global clock, time-travel endpoint

**Serial lane**:
The specs that run after all the others, alone and one at a time, because they change something every spec would see.
_Avoid_: serial collection, sequential tests

### Folio loyalty

Terms from Folio, the demo bookshop, whose loyalty rules exist to make time and history unavoidable. Calendar terms fall in `Europe/London`.

**Member**:
A customer known to Loyalty, from their first completed order on. There is no sign-up.
_Avoid_: account, loyalty customer

**Tier**:
A member's status for a calendar year, Member or Gold, set by the review on 1 January and never changed mid-year.
_Avoid_: level, status

**Qualifying year**:
A calendar year in which a member's net spend (completed orders minus refunds, each by when it occurred) is £1,000 or more. Gold needs the two previous years to both qualify.
_Avoid_: Gold year

**Lot**:
The points one order earned, with the instant they were earned and the instant 24 months later when they expire. A balance is the sum of lots neither expired nor reversed.
_Avoid_: points batch, award

**Returns window**:
The 30 days after an order completes, within which a refund reverses that order's lot. A later refund leaves the points alone.
_Avoid_: refund period, delivery window

**Statement**:
A member's points movements (earned, reversed, expired) in one calendar month, between an opening and a closing balance.
_Avoid_: summary, report
