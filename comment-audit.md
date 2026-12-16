# Comment audit

NoComments.Analyzers 0.1.0. Started 2026-12-15 at commit 62840e9.

## Policies

- Legal comments: delete. The LICENSE file covers the repository. The scan found none.
- Documentation comments in the packages/src projects: keep, as the public API docs NuGet users read in IntelliSense. NOC0003 is off for packages/src/**.cs in the root .editorconfig.
- Documentation comments everywhere else (folio/src, folio/tests, packages/tests): audit them like any other comment.
- A comment that defers something on purpose and links an issue is not an Excuse: its knowledge lives in that issue, so the comment is deleted.

## packages/src/Lamina

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0001 | packages/src/Lamina/Aliases.cs:5-7 | NOC0003 | A spec's two-way map between names and the test-unique value… | Documentation | high | editorconfig | suppressed |
| C0002 | packages/src/Lamina/Aliases.cs:19-21 | NOC0003 | Returns each name used with For and its alias, in first-use… | Documentation | high | editorconfig | suppressed |
| C0003 | packages/src/Lamina/Aliases.cs:30-32 | NOC0003 | Returns name-testid, the same value every time within the sp… | Documentation | high | editorconfig | suppressed |
| C0004 | packages/src/Lamina/Aliases.cs:50-52 | NOC0003 | Returns the name an alias or unique value was made from, or… | Documentation | high | editorconfig | suppressed |
| C0005 | packages/src/Lamina/Aliases.cs:61-64 | NOC0003 | Returns text with every alias and unique value in it followe… | Documentation | high | editorconfig | suppressed |
| C0006 | packages/src/Lamina/Aliases.cs:84-86 | NOC0003 | Returns a fresh one-off value starting with prefix. | Documentation | high | editorconfig | suppressed |
| C0007 | packages/src/Lamina/BorrowedSut.cs:3 | NOC0001 | The run owns the SUT and disposes it after the container, so… | Intent | high | code | done |
| C0008 | packages/src/Lamina/CapabilityChannels.cs:6 | NOC0001 | Each capability's driver channels, and the consumers pinned… | Intent | high | code | done |
| C0009 | packages/src/Lamina/ChannelDrivers.cs:5-8 | NOC0003 | The run's capabilities, those registered with LaminaBuilder.… | Documentation | high | editorconfig | suppressed |
| C0010 | packages/src/Lamina/ChannelDrivers.cs:23-26 | NOC0003 | Resolves capability's default channel driver from a spec's s… | Documentation | high | editorconfig | suppressed |
| C0011 | packages/src/Lamina/Eventually.cs:9-17 | NOC0003 | Waits for a condition by probing on a back-off, and fails wi… | Documentation | high | editorconfig | suppressed |
| C0012 | packages/src/Lamina/Eventually.cs:40-44 | NOC0003 | Probes until condition holds for the probed value, and retur… | Documentation | high | editorconfig | suppressed |
| C0013 | packages/src/Lamina/Eventually.cs:52-55 | NOC0003 | Probes until assertion passes for the probed value, and retu… | Documentation | high | editorconfig | suppressed |
| C0014 | packages/src/Lamina/EventuallyFailedException.cs:3-5 | NOC0003 | Thrown when Eventually gives up. The message names the expec… | Documentation | high | editorconfig | suppressed |
| C0015 | packages/src/Lamina/IEvidenceSink.cs:3-5 | NOC0003 | Where failure evidence goes. The test framework adapter supp… | Documentation | high | editorconfig | suppressed |
| C0016 | packages/src/Lamina/IFailureEvidence.cs:3-7 | NOC0003 | Something that can explain a failing spec, such as a browser… | Documentation | high | editorconfig | suppressed |
| C0017 | packages/src/Lamina/IRunStartHook.cs:3-5 | NOC0003 | Run-level set-up that happens once, after the system under t… | Documentation | high | editorconfig | suppressed |
| C0018 | packages/src/Lamina/ISutProvider.cs:3-5 | NOC0003 | Starts or locates the system under test once per run. | Documentation | high | editorconfig | suppressed |
| C0019 | packages/src/Lamina/ISystemUnderTest.cs:3-5 | NOC0003 | The system a suite's specs exercise, seen from outside throu… | Documentation | high | editorconfig | suppressed |
| C0020 | packages/src/Lamina/ISystemUnderTest.cs:10-13 | NOC0003 | Gets the names Endpoint resolves, for the run's start-up dia… | Documentation | high | editorconfig | suppressed |
| C0021 | packages/src/Lamina/ISystemUnderTest.cs:16-19 | NOC0003 | Gets the names ConnectionString resolves. The run fails at s… | Documentation | high | editorconfig | suppressed |
| C0022 | packages/src/Lamina/ISystemUnderTest.cs:22-26 | NOC0003 | Gets how long the provider waits for the SUT to be ready, wh… | Documentation | high | editorconfig | suppressed |
| C0023 | packages/src/Lamina/ISystemUnderTest.cs:31-34 | NOC0003 | Gets the connection string of a SUT resource that isn't an H… | Documentation | high | editorconfig | suppressed |
| C0024 | packages/src/Lamina/Key.cs:5-7 | NOC0003 | Names a value a spec remembers. T makes recalling it typed. | Documentation | high | editorconfig | suppressed |
| C0025 | packages/src/Lamina/LaminaBaggage.cs:5-9 | NOC0003 | The W3C baggage that carries a spec's test ID through the sy… | Documentation | high | editorconfig | suppressed |
| C0026 | packages/src/Lamina/LaminaBaggage.cs:12-14 | NOC0003 | The baggage key whose value is the spec's test ID. | Documentation | high | editorconfig | suppressed |
| C0027 | packages/src/Lamina/LaminaBaggage.cs:17-19 | NOC0003 | The baggage key whose value is the aliased user a session ac… | Documentation | high | editorconfig | suppressed |
| C0028 | packages/src/Lamina/LaminaBaggage.cs:26-29 | NOC0003 | Parses the values of one or more baggage headers, joined wit… | Documentation | high | editorconfig | suppressed |
| C0029 | packages/src/Lamina/LaminaBaggage.cs:41-44 | NOC0003 | Gets the test ID from the values of one or more baggage head… | Documentation | high | editorconfig | suppressed |
| C0030 | packages/src/Lamina/LaminaBuilder.cs:7-9 | NOC0003 | Declares a suite's channels, system under test and services.… | Documentation | high | editorconfig | suppressed |
| C0031 | packages/src/Lamina/LaminaBuilder.cs:62-65 | NOC0003 | Registers TDriver as the TCapability driver on channel, one… | Documentation | high | editorconfig | suppressed |
| C0032 | packages/src/Lamina/LaminaBuilder.cs:75-80 | NOC0003 | Declares that consumer, such as an arrangement DSL, always u… | Documentation | high | editorconfig | suppressed |
| C0033 | packages/src/Lamina/LaminaBuilder.cs:87-90 | NOC0003 | Declares that the suite uses the SUT endpoint name. The run… | Documentation | high | editorconfig | suppressed |
| C0034 | packages/src/Lamina/LaminaBuilder.cs:97-99 | NOC0003 | Declares a needed SUT endpoint whose name comes from the run… | Documentation | high | editorconfig | suppressed |
| C0035 | packages/src/Lamina/LaminaBuilder.cs:106-109 | NOC0003 | Declares that the suite uses the SUT connection string name,… | Documentation | high | editorconfig | suppressed |
| C0036 | packages/src/Lamina/LaminaBuilder.cs:116-121 | NOC0003 | Opts in to the runtime check: once the SUT is ready, and bef… | Documentation | high | editorconfig | suppressed |
| C0037 | packages/src/Lamina/LaminaRun.cs:5-7 | NOC0003 | One run of a suite: its root services, its system under test… | Documentation | high | editorconfig | suppressed |
| C0038 | packages/src/Lamina/LaminaRun.cs:27-29 | NOC0003 | Gets the run's one diagnostic line: the SUT provider, each e… | Documentation | high | editorconfig | suppressed |
| C0039 | packages/src/Lamina/LaminaRun.cs:32-34 | NOC0003 | Gets how long teardown took, once DisposeAsync has finished;… | Documentation | high | editorconfig | suppressed |
| C0040 | packages/src/Lamina/LaminaRun.cs:37-39 | NOC0003 | Creates a spec's scope on channel, or on the default channel… | Documentation | high | editorconfig | suppressed |
| C0041 | packages/src/Lamina/LaminaRun.cs:49-51 | NOC0003 | Tears down in reverse order of start: run services, includin… | Documentation | high | editorconfig | suppressed |
| C0042 | packages/src/Lamina/LaminaRuntimeContract.cs:3-6 | NOC0003 | The names the test side shares with a SUT's Lamina runtime,… | Documentation | high | editorconfig | suppressed |
| C0043 | packages/src/Lamina/LaminaRuntimeContract.cs:9-11 | NOC0003 | The configuration key of the secret the suite shares with th… | Documentation | high | editorconfig | suppressed |
| C0044 | packages/src/Lamina/LaminaRuntimeContract.cs:14-16 | NOC0003 | The request header that carries SecretSetting's value. | Documentation | high | editorconfig | suppressed |
| C0045 | packages/src/Lamina/LaminaRuntimeContract.cs:19-21 | NOC0003 | The cookie that carries the test ID on requests with no bagg… | Documentation | high | editorconfig | suppressed |
| C0046 | packages/src/Lamina/LaminaSuite.cs:5-7 | NOC0003 | A suite's composition root. Override Configure to declare ch… | Documentation | high | editorconfig | suppressed |
| C0047 | packages/src/Lamina/LaminaSuite.cs:10-12 | NOC0003 | Gets the folder that holds appsettings.json and appsettings.… | Documentation | high | editorconfig | suppressed |
| C0048 | packages/src/Lamina/LaminaSuite.cs:15-17 | NOC0003 | Builds the run's services, starts the system under test, wai… | Documentation | high | editorconfig | suppressed |
| C0049 | packages/src/Lamina/LaminaSuite.cs:25-28 | NOC0003 | Reads the suite's configuration: appsettings.json, then apps… | Documentation | high | editorconfig | suppressed |
| C0050 | packages/src/Lamina/RequiredSutNames.cs:3-4 | NOC0001 | The SUT endpoints or connection strings a suite uses, checke… | Intent | high | code | done |
| C0051 | packages/src/Lamina/RequiredSutNames.cs:9 | NOC0001 | A provider that lists no endpoint names can't be checked; a… | Intent | high | code | done |
| C0052 | packages/src/Lamina/RequiredSutNames.cs:12 | NOC0001 | Every provider lists its connection strings, so a SUT that l… | Intent | high | code | done |
| C0053 | packages/src/Lamina/RunServices.cs:7 | NOC0001 | The services every run provides on top of the suite's own: c… | Intent | high | code | done |
| C0054 | packages/src/Lamina/RuntimeCheck.cs:9-10 | NOC0001 | The opt-in run-start probe that proves the test context reac… | Intent | high | code | done |
| C0055 | packages/src/Lamina/RuntimeCheck.cs:13 | NOC0001 | Tests swap the network for fake services by registering a ha… | Intent | high | code | done |
| C0056 | packages/src/Lamina/RuntimeCheck.cs:119 | NOC0001 | Status is null when the service never answered; Problem says… | Intent | high | code | done |
| C0057 | packages/src/Lamina/RuntimeCheck.cs:163 | NOC0001 | An attempt the deadline cut short says less than the failure… | Intent | high | code | done |
| C0058 | packages/src/Lamina/RuntimeCheck.cs:167 | NOC0001 | A service that isn't listening yet, or is failing on its way… | Intent | high | code | done |
| C0059 | packages/src/Lamina/SpecScope.cs:7-9 | NOC0003 | Everything that belongs to one spec: its test ID, aliases, r… | Documentation | high | editorconfig | suppressed |
| C0060 | packages/src/Lamina/SpecScope.cs:35-37 | NOC0003 | Gets the spec's own DI scope: scoped services such as DSLs a… | Documentation | high | editorconfig | suppressed |
| C0061 | packages/src/Lamina/SpecScope.cs:40-42 | NOC0003 | Gets one line naming the test ID, the channel, the aliases i… | Documentation | high | editorconfig | suppressed |
| C0062 | packages/src/Lamina/SpecScope.cs:67-70 | NOC0003 | Adds note, such as page: /orders/7, to the end of Summary. A… | Documentation | high | editorconfig | suppressed |
| C0063 | packages/src/Lamina/SpecScope.cs:79-81 | NOC0003 | Adds source to the evidence collected if this spec fails. En… | Documentation | high | editorconfig | suppressed |
| C0064 | packages/src/Lamina/SpecScope.cs:88-92 | NOC0003 | Asks every enlisted source, and every scoped IFailureEvidenc… | Documentation | high | editorconfig | suppressed |
| C0065 | packages/src/Lamina/SpecScope.cs:112 | NOC0001 | The DI scope tracks this object too, so disposing the DI sco… | Intent | high | code | done |
| C0066 | packages/src/Lamina/SutBuilder.cs:6-9 | NOC0003 | Where SUT packages register their named providers. Lamina:Su… | Documentation | high | editorconfig | suppressed |
| C0067 | packages/src/Lamina/SutBuilder.cs:22-25 | NOC0003 | Returns how long a provider waits for the SUT to be ready: L… | Documentation | high | editorconfig | suppressed |
| C0068 | packages/src/Lamina/SutBuilder.cs:62 | NOC0001 | Aspire starts the system per run, so it's the default whenev… | Intent | high | code | done |
| C0069 | packages/src/Lamina/TimeoutMultiplier.cs:6-8 | NOC0003 | Reads Lamina:TimeoutMultiplier (default 1), which scales eve… | Documentation | high | editorconfig | suppressed |
| C0070 | packages/src/Lamina/TimeoutMultiplier.cs:13-15 | NOC0003 | Returns the configured multiplier, or 1 when it isn't set. T… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Analyzers

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0071 | packages/src/Lamina.Analyzers/DslSurface.cs:14-15 | NOC0001 | The analyzer can't see the suite's registrations, so a capab… | Intent | high | code | done |
| C0072 | packages/src/Lamina.Analyzers/DslSurfaceAnalyzer.cs:8-10 | NOC0003 | LAM003: a public member of a LaminaDsl subclass exposes a ca… | Documentation | high | editorconfig | suppressed |
| C0073 | packages/src/Lamina.Analyzers/InfrastructureAnalyzer.cs:11-15 | NOC0003 | LAM001: Spec or Dsl code uses a type or member from an infra… | Documentation | high | editorconfig | suppressed |
| C0074 | packages/src/Lamina.Analyzers/InfrastructureAnalyzer.cs:70-71 | NOC0001 | A LaminaSuite subclass is the composition root that wires dr… | Intent | high | code | done |
| C0075 | packages/src/Lamina.Analyzers/InfrastructureNamespaces.cs:8-9 | NOC0001 | Matched by whole segments: System.Net.Http.Headers matches S… | Intent | high | code | done |
| C0076 | packages/src/Lamina.Analyzers/LayerAnalyzer.cs:7-9 | NOC0003 | LAM000: LaminaLayer is set to something other than Spec, Dsl… | Documentation | high | editorconfig | suppressed |
| C0077 | packages/src/Lamina.Analyzers/SleepAnalyzer.cs:9-11 | NOC0003 | LAM002: Thread.Sleep, any Task.Delay overload or Playwright'… | Documentation | high | editorconfig | suppressed |
| C0078 | packages/src/Lamina.Analyzers/WallClockAnalyzer.cs:10-12 | NOC0003 | LAM004: a wall-clock read in any project that references Lam… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Drivers.Http

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0079 | packages/src/Lamina.Drivers.Http/HttpProblem.cs:6-9 | NOC0003 | An RFC 9457 problem details response, as ASP.NET Core's Resu… | Documentation | high | editorconfig | suppressed |
| C0080 | packages/src/Lamina.Drivers.Http/HttpProblemException.cs:5-7 | NOC0003 | A response that wasn't the success a driver expected. Holds… | Documentation | high | editorconfig | suppressed |
| C0081 | packages/src/Lamina.Drivers.Http/HttpResponseMessageExtensions.cs:7-9 | NOC0003 | Reads responses the way drivers need them: a success as JSON… | Documentation | high | editorconfig | suppressed |
| C0082 | packages/src/Lamina.Drivers.Http/HttpResponseMessageExtensions.cs:15-18 | NOC0003 | Reads a successful response's JSON body as T. A failed respo… | Documentation | high | editorconfig | suppressed |
| C0083 | packages/src/Lamina.Drivers.Http/HttpResponseMessageExtensions.cs:25-28 | NOC0003 | Reads a failed response's problem details. A successful resp… | Documentation | high | editorconfig | suppressed |
| C0084 | packages/src/Lamina.Drivers.Http/HttpResponseMessageExtensions.cs:32-35 | NOC0003 | Reads a failed response's problem details as the team's own… | Documentation | high | editorconfig | suppressed |
| C0085 | packages/src/Lamina.Drivers.Http/LaminaBuilderHttpExtensions.cs:8-10 | NOC0003 | Registers HttpClients named by SUT endpoint. | Documentation | high | editorconfig | suppressed |
| C0086 | packages/src/Lamina.Drivers.Http/LaminaBuilderHttpExtensions.cs:13-16 | NOC0003 | Registers a client for the SUT endpoint endpoint, such as we… | Documentation | high | editorconfig | suppressed |
| C0087 | packages/src/Lamina.Drivers.Http/LaminaBuilderHttpExtensions.cs:32-35 | NOC0003 | Registers TClient as a scoped typed client for the SUT endpo… | Documentation | high | editorconfig | suppressed |
| C0088 | packages/src/Lamina.Drivers.Http/SpecBaggageHandler.cs:5-7 | NOC0001 | Puts the spec's test ID, and a session's user, in the baggag… | Intent | high | code | done |
| C0089 | packages/src/Lamina.Drivers.Http/SutHttpClients.cs:6-9 | NOC0003 | A spec's HttpClients, one per SUT endpoint registered with L… | Documentation | high | editorconfig | suppressed |
| C0090 | packages/src/Lamina.Drivers.Http/SutHttpClients.cs:29-32 | NOC0003 | Returns a client whose base address is the SUT's URI for end… | Documentation | high | editorconfig | suppressed |
| C0091 | packages/src/Lamina.Drivers.Http/SutHttpClients.cs:37 | NOC0001 | The factory's handler must outlive this client, so the clien… | Intent | high | code | done |
| C0092 | packages/src/Lamina.Drivers.Http/SutHttpClients.cs:41-47 | NOC0003 | Returns user's cookie-jar session on endpointName: a client… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Drivers.Kafka

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0093 | packages/src/Lamina.Drivers.Kafka/KafkaConnection.cs:5 | NOC0001 | The run's one probe reader and one producer, both started by… | Intent | high | code | done |
| C0094 | packages/src/Lamina.Drivers.Kafka/KafkaOptions.cs:5-7 | NOC0003 | The Kafka driver's settings: the topics it probes, its JSON… | Documentation | high | editorconfig | suppressed |
| C0095 | packages/src/Lamina.Drivers.Kafka/KafkaOptions.cs:12-15 | NOC0003 | Gets or sets the System.Text.Json options that SutKafka seri… | Documentation | high | editorconfig | suppressed |
| C0096 | packages/src/Lamina.Drivers.Kafka/KafkaOptions.cs:18-21 | NOC0003 | Gets or sets the header that SutKafka.PublishAsync(string, s… | Documentation | high | editorconfig | suppressed |
| C0097 | packages/src/Lamina.Drivers.Kafka/KafkaOptions.cs:26-29 | NOC0003 | Declares topics the SUT writes, for SutKafka's ExpectAsync.… | Documentation | high | editorconfig | suppressed |
| C0098 | packages/src/Lamina.Drivers.Kafka/KafkaProbe.cs:7-8 | NOC0001 | The run's buffer of every record on the probed topics since… | Intent | high | code | done |
| C0099 | packages/src/Lamina.Drivers.Kafka/KafkaRecord.cs:3-5 | NOC0003 | A record the SUT emitted, as SutKafka's ExpectAsync found it… | Documentation | high | editorconfig | suppressed |
| C0100 | packages/src/Lamina.Drivers.Kafka/KafkaRecord.cs:22-24 | NOC0003 | Gets the record's headers in order, with values decoded as U… | Documentation | high | editorconfig | suppressed |
| C0101 | packages/src/Lamina.Drivers.Kafka/KafkaRecord.cs:31-33 | NOC0003 | Gets the broker timestamp. Lamina never sets it: a record's… | Documentation | high | editorconfig | suppressed |
| C0102 | packages/src/Lamina.Drivers.Kafka/KafkaRecord.cs:36-38 | NOC0003 | Returns the last value of the header name, or null when the… | Documentation | high | editorconfig | suppressed |
| C0103 | packages/src/Lamina.Drivers.Kafka/LaminaBuilderKafkaExtensions.cs:6-8 | NOC0003 | Registers the Kafka driver: one probe consumer and one produ… | Documentation | high | editorconfig | suppressed |
| C0104 | packages/src/Lamina.Drivers.Kafka/LaminaBuilderKafkaExtensions.cs:11-13 | NOC0003 | Registers the Kafka driver against the SUT connection string… | Documentation | high | editorconfig | suppressed |
| C0105 | packages/src/Lamina.Drivers.Kafka/LaminaBuilderKafkaExtensions.cs:16-21 | NOC0003 | Registers the Kafka driver against the SUT connection string… | Documentation | high | editorconfig | suppressed |
| C0106 | packages/src/Lamina.Drivers.Kafka/LaminaBuilderKafkaExtensions.cs:33 | NOC0001 | Everything but the broker connection, so tests can feed the… | Intent | high | code | done |
| C0107 | packages/src/Lamina.Drivers.Kafka/ProbeReader.cs:6-7 | NOC0001 | The probe's one consumer: manual Assign from the end offsets… | Intent | high | code | done |
| C0108 | packages/src/Lamina.Drivers.Kafka/ProbeReader.cs:111 | NOC0001 | A record-level error, such as one bad record: the reader car… | Intent | high | code | done |
| C0109 | packages/src/Lamina.Drivers.Kafka/ProbeSearch.cs:8 | NOC0001 | One look at a spec's slice of the probe's buffer: the first… | Intent | high | code | done |
| C0110 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:8-11 | NOC0003 | A spec's view of the SUT's Kafka: publish records the SUT re… | Documentation | high | editorconfig | suppressed |
| C0111 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:33-36 | NOC0003 | Publishes message as JSON, with the registered options, carr… | Documentation | high | editorconfig | suppressed |
| C0112 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:39-41 | NOC0003 | Publishes message as JSON, with the registered options. See… | Documentation | high | editorconfig | suppressed |
| C0113 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:45-47 | NOC0003 | Publishes the raw bytes message, carrying the spec's test ID… | Documentation | high | editorconfig | suppressed |
| C0114 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:50-55 | NOC0003 | Publishes the raw bytes message and waits for the broker to… | Documentation | high | editorconfig | suppressed |
| C0115 | packages/src/Lamina.Drivers.Kafka/SutKafka.cs:84-88 | NOC0003 | Waits, through Eventually, for a record on topic that carrie… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Drivers.Playwright

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0116 | packages/src/Lamina.Drivers.Playwright/BrowserSessions.cs:7-10 | NOC0003 | A spec's browser sessions: one Playwright context per signed… | Documentation | high | editorconfig | suppressed |
| C0117 | packages/src/Lamina.Drivers.Playwright/BrowserSessions.cs:29-35 | NOC0003 | Opens a browser context for user, an actor's alias such as a… | Documentation | high | editorconfig | suppressed |
| C0118 | packages/src/Lamina.Drivers.Playwright/BrowserSessions.cs:106-107 | NOC0001 | Each piece of evidence is collected on its own, so one that… | Intent | high | code | done |
| C0119 | packages/src/Lamina.Drivers.Playwright/LaminaBuilderPlaywrightExtensions.cs:7-9 | NOC0003 | Registers the run's Chromium browser and each spec's Browser… | Documentation | high | editorconfig | suppressed |
| C0120 | packages/src/Lamina.Drivers.Playwright/LaminaBuilderPlaywrightExtensions.cs:12-15 | NOC0003 | Registers one Chromium browser for the run, launched when a… | Documentation | high | editorconfig | suppressed |
| C0121 | packages/src/Lamina.Drivers.Playwright/PlaywrightBrowser.cs:6 | NOC0001 | The run's one browser, launched the first time a spec opens… | Intent | high | code | done |
| C0122 | packages/src/Lamina.Drivers.Playwright/PlaywrightLauncher.cs:26-30 | NOC0001 | Playwright.CreateAsync sets Console.InputEncoding and Consol… | Intent | user | code | done |

## packages/src/Lamina.Dsl

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0123 | packages/src/Lamina.Dsl/ArrangementDslAttribute.cs:3-7 | NOC0003 | Pins a DSL to the default channel, so the spec's setup is al… | Documentation | high | editorconfig | suppressed |
| C0124 | packages/src/Lamina.Dsl/LaminaBuilderDslExtensions.cs:8-10 | NOC0003 | Registers every concrete LaminaDsl in T's assembly as scoped… | Documentation | high | editorconfig | suppressed |
| C0125 | packages/src/Lamina.Dsl/LaminaDsl.cs:5-7 | NOC0003 | Base for a team's DSLs. Take capabilities by constructor; La… | Documentation | high | editorconfig | suppressed |
| C0126 | packages/src/Lamina.Dsl/LaminaDsl.cs:19-21 | NOC0003 | Returns the spec's alias for name: the same value every time… | Documentation | high | editorconfig | suppressed |
| C0127 | packages/src/Lamina.Dsl/LaminaDsl.cs:24-26 | NOC0003 | Gets the spec's Lamina.Eventually, for waiting on a conditio… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Runtime

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0128 | packages/src/Lamina.Runtime/LaminaRuntimeActivator.cs:6-7 | NOC0001 | Switches the static context API on before any other hosted s… | Intent | high | code | done |
| C0129 | packages/src/Lamina.Runtime/LaminaRuntimeExtensions.cs:7-9 | NOC0003 | Adds the Lamina runtime to a service of the system under tes… | Documentation | high | editorconfig | suppressed |
| C0130 | packages/src/Lamina.Runtime/LaminaRuntimeExtensions.cs:15-19 | NOC0003 | Adds the Lamina runtime, which does nothing unless Lamina:Ru… | Documentation | high | editorconfig | suppressed |
| C0131 | packages/src/Lamina.Runtime/LaminaRuntimeSettings.cs:3 | NOC0001 | Registered only when the runtime is enabled, so its presence… | Intent | high | code | done |
| C0132 | packages/src/Lamina.Runtime/LaminaRuntimeState.cs:5 | NOC0001 | The context API is static, as Baggage.Current is, so whether… | Intent | high | code | done |
| C0133 | packages/src/Lamina.Runtime/LaminaTestContext.cs:3-5 | NOC0003 | The test context of the work in progress: the test ID of the… | Documentation | high | editorconfig | suppressed |
| C0134 | packages/src/Lamina.Runtime/LaminaTestContext.cs:8-10 | NOC0003 | The baggage key whose value is the spec's test ID. | Documentation | high | editorconfig | suppressed |
| C0135 | packages/src/Lamina.Runtime/LaminaTestContext.cs:13-16 | NOC0003 | Captures the current test context, to restore it on the far… | Documentation | high | editorconfig | suppressed |
| C0136 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:5-8 | NOC0003 | A captured test context, carried with a piece of work and re… | Documentation | high | editorconfig | suppressed |
| C0137 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:17-19 | NOC0003 | Gets the snapshot of no context: restoring it changes nothin… | Documentation | high | editorconfig | suppressed |
| C0138 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:22-24 | NOC0003 | Gets the captured test ID, or null when the snapshot is empt… | Documentation | high | editorconfig | suppressed |
| C0139 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:29-32 | NOC0003 | Reads a snapshot from W3C baggage, such as a stored ToBaggag… | Documentation | high | editorconfig | suppressed |
| C0140 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:45-47 | NOC0003 | Writes the snapshot as W3C baggage, empty for an empty snaps… | Documentation | high | editorconfig | suppressed |
| C0141 | packages/src/Lamina.Runtime/TestContextSnapshot.cs:50-54 | NOC0003 | Makes this the current test context, in OpenTelemetry's Bagg… | Documentation | high | editorconfig | suppressed |
| C0142 | packages/src/Lamina.Runtime/TestContextStores.cs:8-9 | NOC0001 | The two places the test context lives (docs/adr/0005-test-co… | Intent | high | code | done |
| C0143 | packages/src/Lamina.Runtime/TestContextStores.cs:16 | NOC0001 | A null test ID clears the context, so work with none never i… | Intent | high | code | done |

## packages/src/Lamina.Runtime.AspNetCore

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0144 | packages/src/Lamina.Runtime.AspNetCore/LaminaRuntimeApplicationExtensions.cs:12-14 | NOC0003 | Wires the Lamina runtime into an ASP.NET Core service. Both… | Documentation | high | editorconfig | suppressed |
| C0145 | packages/src/Lamina.Runtime.AspNetCore/LaminaRuntimeApplicationExtensions.cs:21-25 | NOC0003 | Makes each request's test context current: from its W3C bagg… | Documentation | high | editorconfig | suppressed |
| C0146 | packages/src/Lamina.Runtime.AspNetCore/LaminaRuntimeApplicationExtensions.cs:50-53 | NOC0003 | Maps GET /_lamina/echo, which answers { "service", "testId"… | Documentation | high | editorconfig | suppressed |
| C0147 | packages/src/Lamina.Runtime.AspNetCore/LaminaRuntimeApplicationExtensions.cs:72 | NOC0001 | ASP.NET Core extracts baggage onto the request's Activity on… | Intent | high | code | done |
| C0148 | packages/src/Lamina.Runtime.AspNetCore/LaminaRuntimeApplicationExtensions.cs:78 | NOC0001 | Hashing first gives equal lengths, so the comparison takes t… | Intent | high | code | done |

## packages/src/Lamina.Runtime.Kafka

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0149 | packages/src/Lamina.Runtime.Kafka/LaminaKafkaHeaders.cs:7-9 | NOC0003 | Carries the Lamina test context across Kafka in a message's… | Documentation | high | editorconfig | suppressed |
| C0150 | packages/src/Lamina.Runtime.Kafka/LaminaKafkaHeaders.cs:18-24 | NOC0003 | Makes the message's test context current until the result is… | Documentation | high | editorconfig | suppressed |
| C0151 | packages/src/Lamina.Runtime.Kafka/LaminaKafkaHeaders.cs:39-43 | NOC0003 | Adds a W3C baggage header carrying the current test ID, and… | Documentation | high | editorconfig | suppressed |
| C0152 | packages/src/Lamina.Runtime.Kafka/LaminaKafkaHeaders.cs:56 | NOC0001 | The message's trace is its own: with no traceparent it start… | Intent | high | code | done |

## packages/src/Lamina.Stubs

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0153 | packages/src/Lamina.Stubs/LaminaBuilderStubExtensions.cs:9-12 | NOC0003 | Registers TStub as scoped, one per spec, and as failure evid… | Documentation | high | editorconfig | suppressed |
| C0154 | packages/src/Lamina.Stubs/LaminaBuilderStubExtensions.cs:17 | NOC0001 | A stub names its endpoint on the instance, so one is built,… | Intent | high | code | done |
| C0155 | packages/src/Lamina.Stubs/LaminaStub.cs:7-11 | NOC0003 | Base for a team's typed stub of one external system. Take co… | Documentation | high | editorconfig | suppressed |
| C0156 | packages/src/Lamina.Stubs/LaminaStub.cs:19-21 | NOC0003 | Gets the name of the SUT endpoint this stub stands in for, s… | Documentation | high | editorconfig | suppressed |
| C0157 | packages/src/Lamina.Stubs/LaminaStub.cs:29-31 | NOC0003 | Gets the stub's base address as the test process sees it. | Documentation | high | editorconfig | suppressed |
| C0158 | packages/src/Lamina.Stubs/LaminaStub.cs:70-73 | NOC0003 | Installs run-level rules that match anyone's requests, under… | Documentation | high | editorconfig | suppressed |
| C0159 | packages/src/Lamina.Stubs/LaminaStub.cs:77-80 | NOC0003 | Throws unless query contains this spec's test ID, so a rule… | Documentation | high | editorconfig | suppressed |
| C0160 | packages/src/Lamina.Stubs/LaminaStub.cs:91-93 | NOC0003 | Throws when called inside a spec: a rule that isn't keyed to… | Documentation | high | editorconfig | suppressed |
| C0161 | packages/src/Lamina.Stubs/LaminaStub.cs:104-108 | NOC0003 | Sends a callback from the external system to the system unde… | Documentation | high | editorconfig | suppressed |
| C0162 | packages/src/Lamina.Stubs/LaminaStub.cs:115 | NOC0001 | HttpClient's diagnostics handler writes the current Activity… | Intent | high | code | done |
| C0163 | packages/src/Lamina.Stubs/LaminaStub.cs:128-130 | NOC0003 | Records a rule this spec created, so it is deleted when the… | Documentation | high | editorconfig | suppressed |
| C0164 | packages/src/Lamina.Stubs/LaminaStub.cs:139-142 | NOC0003 | Reports this spec's journal to a failing spec as &lt;resourc… | Documentation | high | editorconfig | suppressed |
| C0165 | packages/src/Lamina.Stubs/LaminaStub.cs:145-147 | NOC0003 | Deletes the given rules from the stub server in one call. Ne… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Stubs.Oidc

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0166 | packages/src/Lamina.Stubs.Oidc/OidcStub.cs:10-15 | NOC0003 | A LaminaStub over the admin API of Lamina.Stubs.Oidc.Issuer,… | Documentation | high | editorconfig | suppressed |
| C0167 | packages/src/Lamina.Stubs.Oidc/OidcStub.cs:21-26 | NOC0003 | Arranges the next sign-ins of alias in this spec. The id tok… | Documentation | high | editorconfig | suppressed |
| C0168 | packages/src/Lamina.Stubs.Oidc/OidcStub.cs:37-40 | NOC0003 | Arranges the next sign-ins of alias in this spec, with the d… | Documentation | high | editorconfig | suppressed |
| C0169 | packages/src/Lamina.Stubs.Oidc/OidcStub.cs:53-56 | NOC0003 | Attaches the issuer's record of this spec's /authorize and /… | Documentation | high | editorconfig | suppressed |
| C0170 | packages/src/Lamina.Stubs.Oidc/OidcStub.cs:76 | NOC0001 | Read on first use and kept: the sign-ins are removed while t… | Intent | high | code | done |

## packages/src/Lamina.Stubs.Oidc.Issuer

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0171 | packages/src/Lamina.Stubs.Oidc.Issuer/AdminEndpoints.cs:6 | NOC0001 | The admin API OidcStub drives. Every call needs the Lamina-S… | Intent | high | code | done |
| C0172 | packages/src/Lamina.Stubs.Oidc.Issuer/AuthorizationCodes.cs:6 | NOC0001 | Codes live in memory for a few minutes of real time and can… | Intent | user | code | done |
| C0173 | packages/src/Lamina.Stubs.Oidc.Issuer/AuthorizeEndpoint.cs:3-4 | NOC0001 | Approves at once when the request's baggage names a pre-arra… | Intent | high | code | done |
| C0174 | packages/src/Lamina.Stubs.Oidc.Issuer/EndSessionEndpoint.cs:7 | NOC0001 | The issuer keeps no session, so signing out only checks wher… | Intent | high | code | done |
| C0175 | packages/src/Lamina.Stubs.Oidc.Issuer/EndSessionEndpoint.cs:47 | NOC0001 | OIDC RP-Initiated Logout §2: the hint may have expired, and… | Intent | high | code | done |
| C0176 | packages/src/Lamina.Stubs.Oidc.Issuer/IssuerClient.cs:3 | NOC0001 | A relying party, configured once at start-up from Issuer:Cli… | Intent | high | code | done |
| C0177 | packages/src/Lamina.Stubs.Oidc.Issuer/Journal.cs:5 | NOC0001 | Every /authorize and /token attempt that can be tied to a te… | Intent | high | code | done |
| C0178 | packages/src/Lamina.Stubs.Oidc.Issuer/Pages.cs:10-11 | NOC0001 | The form_post response mode: a page that posts the response… | Intent | high | code | done |
| C0179 | packages/src/Lamina.Stubs.Oidc.Issuer/ProtocolEndpoints.cs:36-37 | NOC0001 | Tokens name the issuer the caller reached, so the browser an… | Intent | high | code | done |
| C0180 | packages/src/Lamina.Stubs.Oidc.Issuer/ProtocolRequest.cs:5 | NOC0001 | What the protocol endpoints read from a request: its paramet… | Intent | high | code | done |
| C0181 | packages/src/Lamina.Stubs.Oidc.Issuer/SignIns.cs:5 | NOC0001 | Pre-arranged sign-ins, keyed by (test ID, user). /authorize… | Intent | high | code | done |
| C0182 | packages/src/Lamina.Stubs.Oidc.Issuer/SigningKey.cs:6 | NOC0001 | Generated in memory at start-up and never stored: relying pa… | Intent | high | code | done |
| C0183 | packages/src/Lamina.Stubs.Oidc.Issuer/TokenEndpoint.cs:7 | NOC0001 | The authorization_code grant only: no refresh, no other gran… | Intent | user | code | done |
| C0184 | packages/src/Lamina.Stubs.Oidc.Issuer/TokenEndpoint.cs:95 | NOC0001 | RFC 6749 §2.3.1: the ID and secret are form-encoded before t… | Intent | high | code | done |
| C0185 | packages/src/Lamina.Stubs.Oidc.Issuer/Tokens.cs:6 | NOC0001 | Stamped on real time: a cookie BFF validates the id token on… | Intent | high | code | done |

## packages/src/Lamina.Stubs.WireMock

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0186 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:6-8 | NOC0003 | One request WireMock received, with what it answered. | Documentation | high | editorconfig | suppressed |
| C0187 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:22-24 | NOC0003 | Gets the request's JSON body, or null when it had none. | Documentation | high | editorconfig | suppressed |
| C0188 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:27-29 | NOC0003 | Gets the status WireMock answered with, or null when it didn… | Documentation | high | editorconfig | suppressed |
| C0189 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:37-39 | NOC0003 | Gets the JSON body WireMock answered with, or null when it h… | Documentation | high | editorconfig | suppressed |
| C0190 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:42-45 | NOC0003 | Gets a value indicating whether a fault spoiled the answer,… | Documentation | high | editorconfig | suppressed |
| C0191 | packages/src/Lamina.Stubs.WireMock/JournalEntry.cs:53-55 | NOC0003 | Returns the first value of the request header name, ignoring… | Documentation | high | editorconfig | suppressed |
| C0192 | packages/src/Lamina.Stubs.WireMock/StubRequest.cs:7-10 | NOC0003 | What a request looks like: its method, path and body fields.… | Documentation | high | editorconfig | suppressed |
| C0193 | packages/src/Lamina.Stubs.WireMock/StubRequest.cs:25-28 | NOC0003 | Matches requests whose JSON body field field contains value,… | Documentation | high | editorconfig | suppressed |
| C0194 | packages/src/Lamina.Stubs.WireMock/StubResponse.cs:6-8 | NOC0003 | A canned answer: a status and, optionally, a JSON body. | Documentation | high | editorconfig | suppressed |
| C0195 | packages/src/Lamina.Stubs.WireMock/StubResponse.cs:26-29 | NOC0003 | Gets a value indicating whether the body is a Handlebars tem… | Documentation | high | editorconfig | suppressed |
| C0196 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:6-9 | NOC0003 | A rule being built for one request description. Each termina… | Documentation | high | editorconfig | suppressed |
| C0197 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:13-15 | NOC0003 | How long WillTimeOut holds the answer back: longer than any… | Documentation | high | editorconfig | suppressed |
| C0198 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:35-38 | NOC0003 | Answers status with no body times times, then falls through… | Documentation | high | editorconfig | suppressed |
| C0199 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:42-45 | NOC0003 | Answers status with an empty body times times, at once: the… | Documentation | high | editorconfig | suppressed |
| C0200 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:49-52 | NOC0003 | Answers status with a garbage body times times, at once. The… | Documentation | high | editorconfig | suppressed |
| C0201 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:56-59 | NOC0003 | Holds every answer back for TimeOutDelay, so the caller's ow… | Documentation | high | editorconfig | suppressed |
| C0202 | packages/src/Lamina.Stubs.WireMock/StubRule.cs:62-65 | NOC0003 | Holds every answer back for delay, then answers then. The jo… | Documentation | high | editorconfig | suppressed |
| C0203 | packages/src/Lamina.Stubs.WireMock/WireMockImage.cs:3-6 | NOC0003 | The WireMock.Net container image Lamina's admin client is ch… | Documentation | high | editorconfig | suppressed |
| C0204 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:8-11 | NOC0003 | A LaminaStub over WireMock.Net's admin REST API. A team stub… | Documentation | high | editorconfig | suppressed |
| C0205 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:14 | NOC0001 | In WireMock a lower number wins: a spec's rules beat the run… | Intent | high | code | done |
| C0206 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:33-35 | NOC0003 | Starts a rule for this spec. The request must be keyed to th… | Documentation | high | editorconfig | suppressed |
| C0207 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:38-41 | NOC0003 | Returns this spec's requests that match request, oldest firs… | Documentation | high | editorconfig | suppressed |
| C0208 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:49-53 | NOC0003 | Attaches the requests whose URL, body or baggage header hold… | Documentation | high | editorconfig | suppressed |
| C0209 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:79-82 | NOC0003 | Installs a run-level rule that matches anyone's requests, un… | Documentation | high | editorconfig | suppressed |
| C0210 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:116-119 | NOC0003 | Adds a fault for this spec. With times, the fault is a per-s… | Documentation | high | editorconfig | suppressed |
| C0211 | packages/src/Lamina.Stubs.WireMock/WireMockStub.cs:147-148 | NOC0001 | A scenario starts with no state, which is what a mapping wit… | Intent | high | code | done |

## packages/src/Lamina.Sut.Aspire

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0212 | packages/src/Lamina.Sut.Aspire/AspireSut.cs:93 | NOC0001 | Aspire adds hidden helper resources, such as a project's "&lt;n… | Intent | high | code | done |
| C0213 | packages/src/Lamina.Sut.Aspire/AspireSut.cs:134 | NOC0001 | Logs are keyed by the running instance's ID, such as "late-a… | Intent | high | code | done |
| C0214 | packages/src/Lamina.Sut.Aspire/AspireSutProvider.cs:36 | NOC0001 | Resolved once, after start, when every endpoint has its port… | Intent | high | code | done |
| C0215 | packages/src/Lamina.Sut.Aspire/SutBuilderAspireExtensions.cs:5-7 | NOC0003 | Registers the aspire SUT provider, which starts an Aspire Ap… | Documentation | high | editorconfig | suppressed |
| C0216 | packages/src/Lamina.Sut.Aspire/SutBuilderAspireExtensions.cs:13-19 | NOC0003 | Starts TAppHost through DistributedApplicationTestingBuilder… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.Sut.Deployed

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0217 | packages/src/Lamina.Sut.Deployed/SutBuilderDeployedExtensions.cs:3-5 | NOC0003 | Registers the deployed SUT provider, which points the run at… | Documentation | high | editorconfig | suppressed |
| C0218 | packages/src/Lamina.Sut.Deployed/SutBuilderDeployedExtensions.cs:11-14 | NOC0003 | Adds deployed alongside another provider, such as Aspire&lt;… | Documentation | high | editorconfig | suppressed |
| C0219 | packages/src/Lamina.Sut.Deployed/SutBuilderDeployedExtensions.cs:17-23 | NOC0003 | Adds deployed, which reads Lamina:Sut:Deployed:Endpoints:&lt… | Documentation | high | editorconfig | suppressed |

## packages/src/Lamina.XunitV3

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0220 | packages/src/Lamina.XunitV3/ChannelsAttribute.cs:3-6 | NOC0003 | Runs an abstract spec class once per channel. The channel ge… | Documentation | high | editorconfig | suppressed |
| C0221 | packages/src/Lamina.XunitV3/LaminaDiagnosticsException.cs:3-5 | NOC0003 | Carries a failing spec's footer (test ID, channel and aliase… | Documentation | high | editorconfig | suppressed |
| C0222 | packages/src/Lamina.XunitV3/LaminaFixture.cs:5-10 | NOC0003 | The run, as an xUnit assembly fixture. Register it once per… | Documentation | high | editorconfig | suppressed |
| C0223 | packages/src/Lamina.XunitV3/LaminaSpec.cs:8-11 | NOC0003 | Base of every spec class. Each test gets its own spec scope,… | Documentation | high | editorconfig | suppressed |
| C0224 | packages/src/Lamina.XunitV3/LaminaSpec.cs:21-23 | NOC0003 | Gets this spec's scope. It exists from InitializeAsync on, s… | Documentation | high | editorconfig | suppressed |
| C0225 | packages/src/Lamina.XunitV3/LaminaSpec.cs:39-44 | NOC0003 | Writes the spec's footer (test ID, channel and aliases) to t… | Documentation | high | editorconfig | suppressed |
| C0226 | packages/src/Lamina.XunitV3/LaminaSpec.cs:75-77 | NOC0003 | Returns this spec's instance of T. Wrap it in a property on… | Documentation | high | editorconfig | suppressed |
| C0227 | packages/src/Lamina.XunitV3/LaminaTestFramework.cs:6-11 | NOC0003 | xUnit's test framework, plus Lamina:Repeat: when it is N abo… | Documentation | high | editorconfig | suppressed |
| C0228 | packages/src/Lamina.XunitV3/Repeat.cs:6-8 | NOC0003 | Reads Lamina:Repeat: how many copies of each spec discovery… | Documentation | high | editorconfig | suppressed |
| C0229 | packages/src/Lamina.XunitV3/RepeatingDiscoverer.cs:7-12 | NOC0003 | xUnit's discoverer, which hands on copies copies of each tes… | Documentation | high | editorconfig | suppressed |
| C0230 | packages/src/Lamina.XunitV3/XunitEvidenceSink.cs:5-6 | NOC0001 | Attaches evidence to the xUnit result. Files are also writte… | Intent | high | code | done |

## packages/src/Lamina.XunitV3.Generators

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0231 | packages/src/Lamina.XunitV3.Generators/ChannelGenerator.cs:10-13 | NOC0003 | Expands an abstract spec class marked [Channels(...)] into o… | Documentation | high | editorconfig | suppressed |

## packages/tests/Lamina.Analyzers.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0232 | packages/tests/Lamina.Analyzers.Tests/AnalyzerRun.cs:9-12 | NOC0003 | Runs one analyzer over test sources in a project with the gi… | Intent | high | code | done |
| C0233 | packages/tests/Lamina.Analyzers.Tests/AnalyzerRun.cs:30-32 | NOC0003 | Adds a reference to an (empty) assembly named Lamina.Runtime… | Intent | high | code | done |
| C0234 | packages/tests/Lamina.Analyzers.Tests/LayerTests.cs:15 | NOC0001 | The warning belongs to the project, not to a file, so markin… | Intent | high | code | done |
| C0235 | packages/tests/Lamina.Analyzers.Tests/Stubs.cs:3-6 | NOC0003 | Stand-ins for third-party and Lamina types, declared in thei… | Intent | high | code | done |

## packages/tests/Lamina.Aspire.IntegrationTests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0236 | packages/tests/Lamina.Aspire.IntegrationTests/WireMockImageSmokeTests.cs:10 | NOC0001 | Checks Lamina's WireMock admin client against the pinned ima… | Intent | high | code | done |

## packages/tests/Lamina.Drivers.Http.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0237 | packages/tests/Lamina.Drivers.Http.Tests/FakeSut.cs:8-9 | NOC0001 | A real loopback server, so requests go through the same Http… | Intent | high | code | done |
| C0238 | packages/tests/Lamina.Drivers.Http.Tests/HttpSuite.cs:7 | NOC0001 | The fake SUT lists these endpoint names, so the run checks t… | Intent | high | code | done |

## packages/tests/Lamina.Drivers.Kafka.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0239 | packages/tests/Lamina.Drivers.Kafka.Tests/KafkaSuite.cs:6 | NOC0001 | A run with the probe registered but no broker: tests feed th… | Intent | high | code | done |

## packages/tests/Lamina.Drivers.Playwright.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0240 | packages/tests/Lamina.Drivers.Playwright.Tests/FakeBrowser.cs:3 | NOC0001 | Stands in for Chromium behind the launcher seam. Every conte… | Intent | high | code | done |
| C0241 | packages/tests/Lamina.Drivers.Playwright.Tests/FakeBrowser.cs:25 | NOC0001 | Contexts the test set up beforehand, handed out first, in or… | Intent | high | code | done |

## packages/tests/Lamina.IntegrationTests.AppHost

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0242 | packages/tests/Lamina.IntegrationTests.AppHost/AppHost.cs:26 | NOC0001 | A resource that's only a connection string, as a SUT's Kafka… | Intent | high | code | done |
| C0243 | packages/tests/Lamina.IntegrationTests.AppHost/AppHost.cs:30 | NOC0001 | Only the Kafka integration tests pay for a broker. | Intent | high | code | done |
| C0244 | packages/tests/Lamina.IntegrationTests.AppHost/AppHost.cs:35 | NOC0001 | The Service relays only when it has a Kafka connection strin… | Intent | high | code | done |
| C0245 | packages/tests/Lamina.IntegrationTests.AppHost/IntegrationKafka.cs:8 | NOC0001 | The topics the Kafka integration tests use, created before a… | Intent | high | code | done |
| C0246 | packages/tests/Lamina.IntegrationTests.AppHost/IntegrationKafka.cs:11-13 | NOC0001 | apache/kafka ignores its built-in KRaft defaults once any KA… | Intent | high | code | done |

## packages/tests/Lamina.IntegrationTests.Service

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0247 | packages/tests/Lamina.IntegrationTests.Service/Program.cs:18 | NOC0001 | Only the instance the AppHost gives a Kafka reference relays… | Intent | high | code | done |
| C0248 | packages/tests/Lamina.IntegrationTests.Service/Program.cs:27 | NOC0001 | Aspire's producer instrumentation writes traceparent and bag… | Intent | high | code | done |
| C0249 | packages/tests/Lamina.IntegrationTests.Service/Relay.cs:6-7 | NOC0001 | Copies each record from relay.in to relay.out, keeping only… | Intent | high | code | done |

## packages/tests/Lamina.Kafka.IntegrationTests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0250 | packages/tests/Lamina.Kafka.IntegrationTests/KafkaSuite.cs:6 | NOC0001 | The shared integration AppHost with its broker and relay. | Noise | user |  | pending |
| C0251 | packages/tests/Lamina.Kafka.IntegrationTests/KafkaSuite.cs:20 | NOC0001 | One run for every test in a class: each starts the AppHost a… | Intent | high | code | done |
| C0252 | packages/tests/Lamina.Kafka.IntegrationTests/RawClients.cs:6 | NOC0001 | Plain Confluent.Kafka clients, standing in for a SUT's produ… | Intent | high | code | done |

## packages/tests/Lamina.Playwright.IntegrationTests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0253 | packages/tests/Lamina.Playwright.IntegrationTests/BrowserCollection.cs:3 | NOC0001 | The trace test watches the temp folder for Playwright's arti… | Intent | high | code | done |
| C0254 | packages/tests/Lamina.Playwright.IntegrationTests/ConsoleTests.cs:11-14 | NOC0001 | Starting Playwright sets Console.OutputEncoding wherever Con… | Intent | high | code | done |
| C0255 | packages/tests/Lamina.Playwright.IntegrationTests/EvidenceTests.cs:26-27 | NOC0001 | Playwright records each context's trace in a playwright-arti… | Intent | high | code | done |
| C0256 | packages/tests/Lamina.Playwright.IntegrationTests/TestPageSut.cs:10-11 | NOC0001 | A test page on in-process Kestrel that records every request… | Intent | high | code | done |

## packages/tests/Lamina.Runtime.AspNetCore.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0257 | packages/tests/Lamina.Runtime.AspNetCore.Tests/RuntimeApp.cs:9 | NOC0001 | A service of the system under test, hosted in memory, with t… | Intent | high | code | done |
| C0258 | packages/tests/Lamina.Runtime.AspNetCore.Tests/ScopeCapturingLoggerProvider.cs:6 | NOC0001 | Records each message with the TestId of its log scopes, if a… | Intent | high | code | done |

## packages/tests/Lamina.Runtime.Kafka.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0259 | packages/tests/Lamina.Runtime.Kafka.Tests/RuntimeHost.cs:8 | NOC0001 | A running host with the runtime enabled, as in a SUT's accep… | Intent | high | code | done |
| C0260 | packages/tests/Lamina.Runtime.Kafka.Tests/RuntimeHost.cs:45 | NOC0001 | The runtime's state is per process, as it is in a SUT, so th… | Intent | high | code | done |

## packages/tests/Lamina.Runtime.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0261 | packages/tests/Lamina.Runtime.Tests/RuntimeStateCollection.cs:3 | NOC0001 | The runtime's state is per process, as it is in a SUT, so te… | Intent | high | code | done |

## packages/tests/Lamina.Stubs.Oidc.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0262 | packages/tests/Lamina.Stubs.Oidc.Tests/Headless.cs:6 | NOC0001 | What a browser does with the issuer's form_post page, done b… | Intent | high | code | done |
| C0263 | packages/tests/Lamina.Stubs.Oidc.Tests/RawProtocol.cs:10 | NOC0001 | The issuer's protocol endpoints spoken by hand, to get the r… | Intent | high | code | done |
| C0264 | packages/tests/Lamina.Stubs.Oidc.Tests/SignInWorld.cs:15-17 | NOC0001 | The issuer, hosted in-process, and a relying party that sign… | Intent | high | code | done |
| C0265 | packages/tests/Lamina.Stubs.Oidc.Tests/SignInWorld.cs:44-46 | NOC0001 | Each host binds port 0 and reads back the port it got, so no… | Intent | high | code | done |

## packages/tests/Lamina.Stubs.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0266 | packages/tests/Lamina.Stubs.Tests/ReceivingSut.cs:9-11 | NOC0001 | A real loopback server standing in for the system under test… | Intent | high | code | done |
| C0267 | packages/tests/Lamina.Stubs.Tests/RecordingStub.cs:3 | NOC0001 | A stand-in backend: it records what LaminaStub asks of it in… | Intent | high | code | done |
| C0268 | packages/tests/Lamina.Stubs.Tests/StubSuite.cs:9 | NOC0001 | The fake SUT lists these endpoint names, so the run checks t… | Intent | high | code | done |

## packages/tests/Lamina.Stubs.WireMock.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0269 | packages/tests/Lamina.Stubs.WireMock.Tests/FaultTests.cs:33 | NOC0001 | The spec's rule goes in after the fault, so only priority ca… | Intent | high | code | done |
| C0270 | packages/tests/Lamina.Stubs.WireMock.Tests/FaultTests.cs:83 | NOC0001 | Stopping the server waits for the held request, so it stops… | Intent | high | code | done |
| C0271 | packages/tests/Lamina.Stubs.WireMock.Tests/PaymentProviderStub.cs:3 | NOC0001 | A team stub as Folio would write it: domain verbs over WireM… | Intent | high | code | done |
| C0272 | packages/tests/Lamina.Stubs.WireMock.Tests/PaymentProviderStub.cs:51 | NOC0001 | As Folio's ConfirmsPayment starts: wait for the provider to… | Intent | high | code | done |
| C0273 | packages/tests/Lamina.Stubs.WireMock.Tests/ProviderServer.cs:8 | NOC0001 | An in-process WireMock.Net server, and the test's own view o… | Intent | high | code | done |
| C0274 | packages/tests/Lamina.Stubs.WireMock.Tests/ProviderServer.cs:11-13 | NOC0001 | Bound to loopback only. WireMock's default listens on every… | Intent | high | code | done |
| C0275 | packages/tests/Lamina.Stubs.WireMock.Tests/ProviderServer.cs:54 | NOC0001 | Sends any request, as the SUT would, optionally carrying a W… | Intent | high | code | done |
| C0276 | packages/tests/Lamina.Stubs.WireMock.Tests/RecordingSink.cs:3 | NOC0001 | Keeps what failure evidence sources report, as the test fram… | Intent | high | code | done |
| C0277 | packages/tests/Lamina.Stubs.WireMock.Tests/RuleTests.cs:65 | NOC0001 | A second run re-posts the default after the spec's rule, so… | Intent | high | code | done |
| C0278 | packages/tests/Lamina.Stubs.WireMock.Tests/RunDefaultsTests.cs:25 | NOC0001 | First run against a long-running SUT. | Intent | high | code | done |

## packages/tests/Lamina.Sut.Deployed.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0279 | packages/tests/Lamina.Sut.Deployed.Tests/DeployedSuite.cs:15 | NOC0001 | A suite that uses the endpoints in needs, as its HTTP client… | Intent | high | code | done |
| C0280 | packages/tests/Lamina.Sut.Deployed.Tests/DeployedSuite.cs:19 | NOC0001 | A suite that uses the connection strings in needs, as its Ka… | Intent | high | code | done |
| C0281 | packages/tests/Lamina.Sut.Deployed.Tests/FakeService.cs:8 | NOC0001 | A real loopback service whose readiness path fails a set num… | Intent | high | code | done |

## packages/tests/Lamina.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0282 | packages/tests/Lamina.Tests/RuntimeCheckTests.cs:197 | NOC0001 | Services that run the echo endpoint, each of which can be to… | Intent | high | code | done |
| C0283 | packages/tests/Lamina.Tests/TestSuite.cs:16 | NOC0001 | The endpoint names the fake SUT lists; none unless a test se… | Intent | high | code | done |
| C0284 | packages/tests/Lamina.Tests/TestSuite.cs:19 | NOC0001 | The connection strings the fake SUT has; none unless a test… | Intent | high | code | done |

## packages/tests/Lamina.XunitV3.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0285 | packages/tests/Lamina.XunitV3.Tests/ApiChannelRun.cs:3 | NOC0001 | As dotnet test --filter "Channel=api" does. | Intent | high | code | done |
| C0286 | packages/tests/Lamina.XunitV3.Tests/EvidenceRun.cs:5 | NOC0001 | A copy of the samples whose appsettings.local.json points La… | Intent | high | code | done |
| C0287 | packages/tests/Lamina.XunitV3.Tests/EvidenceRun.cs:21 | NOC0001 | The runner may still hold a file open; the temp folder is le… | Intent | high | code | done |
| C0288 | packages/tests/Lamina.XunitV3.Tests/RepeatedApiChannelRun.cs:3 | NOC0001 | A copy of the samples whose appsettings.local.json sets Lami… | Intent | high | code | done |
| C0289 | packages/tests/Lamina.XunitV3.Tests/RepeatedApiChannelRun.cs:17 | NOC0001 | The runner may still hold a file open; the temp folder is le… | Intent | high | code | done |
| C0290 | packages/tests/Lamina.XunitV3.Tests/SamplesRun.cs:8 | NOC0001 | Runs Lamina.XunitV3.Tests.Samples once, out of process, and… | Intent | high | code | done |
| C0291 | packages/tests/Lamina.XunitV3.Tests/SamplesRun.cs:54 | NOC0001 | A subclass can copy the assembly elsewhere first, for exampl… | Intent | high | code | done |
| C0292 | packages/tests/Lamina.XunitV3.Tests/SamplesRun.cs:57 | NOC0001 | Copies the samples into folder with settingsJson as their ap… | Intent | high | code | done |

## packages/tests/Lamina.XunitV3.Tests.Samples

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0293 | packages/tests/Lamina.XunitV3.Tests.Samples/ShelfEvidence.cs:6 | NOC0001 | Reports what's on the shelf, and whether the spec's services… | Intent | high | code | done |

## folio/src/Folio.AppHost

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0294 | folio/src/Folio.AppHost/AppHost.cs:15-16 | NOC0001 | Every unit's services share this server, and each pools up t… | Intent | high | code | done |
| C0295 | folio/src/Folio.AppHost/AppHost.cs:54 | NOC0001 | Pinned so the suites' committed Deployed settings can name i… | Intent | user | code | done |
| C0296 | folio/src/Folio.AppHost/AppHost.cs:93 | NOC0001 | Payments sends payment outcomes to Ordering, and Ordering wa… | Intent | high | code | done |
| C0297 | folio/src/Folio.AppHost/FolioKafka.cs:8 | NOC0001 | Pinned so the suites' committed Deployed settings can name i… | Intent | user | code | done |
| C0298 | folio/src/Folio.AppHost/FolioKafka.cs:11 | NOC0001 | Literal names, not Folio.Events: the acceptance suites refer… | Decision | user | ADR-0010 | done |
| C0299 | folio/src/Folio.AppHost/FolioKafka.cs:13-15 | NOC0001 | apache/kafka ignores its built-in KRaft defaults once any KA… | Intent | high | code | done |
| C0300 | folio/src/Folio.AppHost/FolioKafka.cs:32 | NOC0001 | Aspire runs this before a resource that waits for the broker… | Intent | high | code | done |
| C0301 | folio/src/Folio.AppHost/FolioKafka.cs:43 | NOC0001 | A persistent broker, or a restart of the resource, already h… | Intent | high | code | done |
| C0302 | folio/src/Folio.AppHost/FolioRedis.cs:5 | NOC0001 | Pinned so start-up time and behaviour can't change without a… | Intent | high | code | done |
| C0303 | folio/src/Folio.AppHost/FolioUnits.cs:5-6 | NOC0001 | The deployable units the AppHost starts, from the Units sett… | Intent | high | code | done |
| C0304 | folio/src/Folio.AppHost/FolioUnits.cs:20 | NOC0001 | Commerce publishes OrderCompleted, Fulfilment consumes it an… | Intent | high | code | done |
| C0305 | folio/src/Folio.AppHost/LaminaRuntime.cs:5-6 | NOC0001 | The acceptance profile enables the Lamina runtime in every F… | Intent | user | code | done |
| C0306 | folio/src/Folio.AppHost/OidcIssuer.cs:6-7 | NOC0001 | The acceptance profile's identity provider: Lamina's OIDC is… | Intent | high | code | done |
| C0307 | folio/src/Folio.AppHost/OidcIssuer.cs:33 | NOC0001 | The issuer serves plain HTTP, which only the acceptance prof… | Intent | high | code | done |
| C0308 | folio/src/Folio.AppHost/WireMockStubs.cs:3-4 | NOC0001 | The acceptance profile's third-party stubs: one WireMock con… | Intent | user | code | done |
| C0309 | folio/src/Folio.AppHost/WireMockStubs.cs:9-10 | NOC0001 | Pinned so start-up time and stub behaviour can't change with… | Intent | high | code | done |

## folio/src/Folio.Catalogue

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0310 | folio/src/Folio.Catalogue/Book.cs:9 | NOC0001 | Opaque: the publisher's identifier for the title, never chec… | Intent | user | code | done |
| C0311 | folio/src/Folio.Catalogue/BookCache.cs:6 | NOC0001 | Each book's title and price, read through Redis. Never stock… | Intent | high | code | done |
| C0312 | folio/src/Folio.Catalogue/BookCache.cs:11 | NOC0001 | Redis expires keys on real time, so its TTL only bounds memo… | Intent | high | code | done |
| C0313 | folio/src/Folio.Catalogue/BookPrices.cs:5-6 | NOC0001 | Every price write goes through here: commit to Postgres, the… | Intent | high | code | done |
| C0314 | folio/src/Folio.Catalogue/PublisherWebhook.cs:3 | NOC0001 | The publisher's push, handled synchronously and without auth… | Intent | high | code | done |

## folio/src/Folio.Events

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0315 | folio/src/Folio.Events/FolioHeaders.cs:3 | NOC0001 | Aspire's producer adds traceparent and baggage to these. | Intent | high | code | done |
| C0316 | folio/src/Folio.Events/FolioHeaders.cs:10 | NOC0001 | ISO 8601 round-trip ("O"). Event time lives only here: Folio… | Decision | user | ADR-0009 | done |
| C0459 | folio/src/Folio.Events/FolioHeaders.cs:10 | NOC0001 | ISO 8601 round-trip ("O"). | Intent | high | code | done |
| C0317 | folio/src/Folio.Events/FolioJson.cs:5 | NOC0001 | Changes to the records are additive only; a breaking change… | Decision | user | ADR-0009 | done |
| C0318 | folio/src/Folio.Events/FolioTopics.cs:3 | NOC0001 | Every topic has one partition and is keyed by order ID, so o… | Decision | user | ADR-0009 | done |
| C0319 | folio/src/Folio.Events/OrderCompleted.cs:3 | NOC0001 | Published at least once, so consumers deduplicate by order I… | Decision | high | ADR-0006 | done |
| C0460 | folio/src/Folio.Events/OrderCompleted.cs:3 | NOC0001 | Total is at the placement price. | Intent | high | code | done |
| C0320 | folio/src/Folio.Events/ShipmentCollected.cs:3 | NOC0001 | Published for every collected webhook the carrier sends, so… | Decision | high | ADR-0006 | done |

## folio/src/Folio.Fulfilment

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0321 | folio/src/Folio.Fulfilment/BookingQueue.cs:6 | NOC0001 | Bookings waiting for the worker. Each carries the test conte… | Intent | high | code | done |
| C0322 | folio/src/Folio.Fulfilment/BookingWorker.cs:8-9 | NOC0001 | While the carrier is down, or the answer can't be recorded,… | Intent | high | code | done |
| C0323 | folio/src/Folio.Fulfilment/BookingWorker.cs:19 | NOC0001 | Before the OrderCompleted consumer starts, so a shipment is… | Intent | high | code | done |
| C0324 | folio/src/Folio.Fulfilment/BookingWorker.cs:26 | NOC0001 | A shipment whose booking is cut short by stopping stays Queu… | Intent | high | code | done |
| C0325 | folio/src/Folio.Fulfilment/BookingWorker.cs:118 | NOC0001 | Registers everything that books shipments, but not the Order… | Intent | high | code | done |
| C0326 | folio/src/Folio.Fulfilment/CarrierClient.cs:6 | NOC0001 | Bookings carry no delivery address: OrderCompleted has none. | Intent | user | code | done |
| C0327 | folio/src/Folio.Fulfilment/CarrierClient.cs:11-12 | NOC0001 | A lost answer, an unreadable one or a failure to record it a… | Decision | high | ADR-0007 | done |
| C0328 | folio/src/Folio.Fulfilment/CarrierWebhookEndpoints.cs:12-14 | NOC0001 | The carrier posts {type, shipmentId, reference, occurredAt}… | Decision | high | ADR-0006 | done |
| C0461 | folio/src/Folio.Fulfilment/CarrierWebhookEndpoints.cs:12 | NOC0001 | The carrier posts {type, shipmentId, reference, occurredAt}… | Intent | high | code | done |
| C0329 | folio/src/Folio.Fulfilment/OrderCompletedConsumer.cs:10-11 | NOC0001 | Hears Commerce's completed orders (group fulfilment) and han… | Decision | user | ADR-0006 | done |
| C0462 | folio/src/Folio.Fulfilment/OrderCompletedConsumer.cs:10-11 | NOC0001 | Hears Commerce's completed orders (group fulfilment) and han… | Intent | high | code | done |
| C0330 | folio/src/Folio.Fulfilment/OrderCompletedConsumer.cs:23 | NOC0001 | Consume blocks its thread, so the loop gets one of its own. | Intent | high | code | done |
| C0331 | folio/src/Folio.Fulfilment/Shipment.cs:19 | NOC0001 | The test context of the order's event, as W3C baggage, so a… | Intent | high | code | done |
| C0332 | folio/src/Folio.Fulfilment/Shipment.cs:26 | NOC0001 | False unless the carrier has booked it: a collection can onl… | Intent | high | code | done |
| C0333 | folio/src/Folio.Fulfilment/ShipmentEventPublisher.cs:9-10 | NOC0001 | Publishes straight to Kafka, with no outbox, and waits for t… | Decision | high | ADR-0006 | done |
| C0463 | folio/src/Folio.Fulfilment/ShipmentEventPublisher.cs:9-10 | NOC0001 | Aspire's producer adds traceparent and the current baggage,… | Intent | high | code | done |
| C0334 | folio/src/Folio.Fulfilment/ShipmentIntake.cs:8-9 | NOC0001 | Takes a completed order: records its shipment as Queued, wit… | Decision | high | ADR-0006 | done |
| C0464 | folio/src/Folio.Fulfilment/ShipmentIntake.cs:8 | NOC0001 | Takes a completed order: records its shipment as Queued, wit… | Intent | high | code | done |

## folio/src/Folio.Notifications

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0335 | folio/src/Folio.Notifications/EmailDispatcher.cs:7-9 | NOC0001 | Sends the outbox's due messages, each in the test context it… | Intent | high | code | done |
| C0336 | folio/src/Folio.Notifications/EmailDispatcher.cs:16 | NOC0001 | Stopping cancels the pass in flight; unsent messages stay in… | Intent | high | code | done |
| C0337 | folio/src/Folio.Notifications/EmailDispatcher.cs:102 | NOC0001 | Registers the outbox and everything that sends it, but not t… | Intent | high | code | done |
| C0338 | folio/src/Folio.Notifications/OutboxIntake.cs:8-9 | NOC0001 | Takes a collected shipment: records its email in the outbox,… | Decision | high | ADR-0006 | done |
| C0465 | folio/src/Folio.Notifications/OutboxIntake.cs:8-9 | NOC0001 | Takes a collected shipment: records its email in the outbox,… | Intent | high | code | done |
| C0339 | folio/src/Folio.Notifications/OutboxMessage.cs:3 | NOC0001 | One email waiting to be sent, or already sent. An order gets… | Intent | high | code | done |
| C0340 | folio/src/Folio.Notifications/OutboxMessage.cs:12 | NOC0001 | The kind of message, which is also the email gateway's templ… | Intent | high | code | done |
| C0341 | folio/src/Folio.Notifications/OutboxMessage.cs:19 | NOC0001 | The test context of the event that queued the message, as W3… | Intent | high | code | done |
| C0342 | folio/src/Folio.Notifications/ShipmentCollectedConsumer.cs:9-10 | NOC0001 | Hears Fulfilment's collected shipments (group notifications)… | Decision | user | ADR-0006 | done |
| C0466 | folio/src/Folio.Notifications/ShipmentCollectedConsumer.cs:9-10 | NOC0001 | Hears Fulfilment's collected shipments (group notifications)… | Intent | high | code | done |
| C0343 | folio/src/Folio.Notifications/ShipmentCollectedConsumer.cs:22 | NOC0001 | Consume blocks its thread, so the loop gets one of its own. | Intent | high | code | done |

## folio/src/Folio.Ordering

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0344 | folio/src/Folio.Ordering/Order.cs:11 | NOC0001 | Kept for the events an order emits later (OrderCompleted car… | Intent | high | code | done |
| C0345 | folio/src/Folio.Ordering/OrderBook.cs:69-71 | NOC0001 | OrderCompleted is published with no outbox, so every confirm… | Decision | high | ADR-0006 | done |
| C0467 | folio/src/Folio.Ordering/OrderBook.cs:69 | NOC0001 | A rejected order emits nothing. | Intent | high | code | done |
| C0346 | folio/src/Folio.Ordering/OrderBook.cs:88-89 | NOC0001 | Catalogue first: its release and commit are idempotent, so i… | Intent | high | code | done |
| C0347 | folio/src/Folio.Ordering/OrderEventPublisher.cs:9-10 | NOC0001 | Publishes straight to Kafka, with no outbox, and waits for t… | Decision | high | ADR-0006 | done |
| C0468 | folio/src/Folio.Ordering/OrderEventPublisher.cs:9-10 | NOC0001 | Aspire's producer adds traceparent and the current baggage,… | Intent | high | code | done |
| C0348 | folio/src/Folio.Ordering/ServiceClients.cs:13-14 | NOC0001 | Reserving, settling and creating a payment are all idempoten… | Decision | high | ADR-0007 | done |

## folio/src/Folio.Payments

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0349 | folio/src/Folio.Payments/OrderingClient.cs:7 | NOC0001 | Ordering ignores an outcome for an order that's already sett… | Intent | high | code | done |
| C0350 | folio/src/Folio.Payments/Payment.cs:42 | NOC0001 | False, changing nothing, when the payment was declined. | Intent | high | code | done |
| C0351 | folio/src/Folio.Payments/Payment.cs:56 | NOC0001 | The lease holds the payment back from the retry worker for l… | Intent | high | code | done |
| C0352 | folio/src/Folio.Payments/PaymentEndpoints.cs:48 | NOC0001 | The webhook settled the payment while the create was in flig… | Decision | high | ADR-0008 | done |
| C0353 | folio/src/Folio.Payments/PaymentEndpoints.cs:60 | NOC0001 | Recorded as already submitted once, and leased so the retry… | Intent | high | code | done |
| C0354 | folio/src/Folio.Payments/PaymentProviderClient.cs:88 | NOC0001 | A lost answer must reach the Payments retry worker, which re… | Decision | high | ADR-0007 | done |
| C0355 | folio/src/Folio.Payments/PaymentRetryWorker.cs:6 | NOC0001 | Resubmits payments whose outcome is unknown with the same Id… | Decision | high | ADR-0007 | done |
| C0356 | folio/src/Folio.Payments/PaymentRetryWorker.cs:13 | NOC0001 | Returns when the next payment falls due, or null when none i… | Intent | high | code | done |
| C0357 | folio/src/Folio.Payments/PaymentRetryWorker.cs:62 | NOC0001 | Counted and leased before the call, so a crash mid-call stil… | Intent | high | code | done |
| C0358 | folio/src/Folio.Payments/PaymentRetryWorker.cs:85 | NOC0001 | False when the webhook settled the payment since it was read… | Decision | high | ADR-0008 | done |
| C0359 | folio/src/Folio.Payments/PaymentRetryWorker.cs:132 | NOC0001 | The next payment fell due. | Intent | high | code | done |
| C0360 | folio/src/Folio.Payments/PaymentRetryWorker.cs:137 | NOC0001 | Drain, so one wake-up costs one pass. | Intent | high | code | done |
| C0361 | folio/src/Folio.Payments/PaymentsDbContext.cs:26-27 | NOC0001 | A concurrency token: the retry worker and the webhook both s… | Decision | high | ADR-0008 | done |
| C0362 | folio/src/Folio.Payments/ProviderWebhookEndpoints.cs:13-15 | NOC0001 | The provider redelivers a webhook until it gets a 2xx, so ev… | Intent | high | code | done |
| C0363 | folio/src/Folio.Payments/ProviderWebhookEndpoints.cs:43-45 | NOC0001 | Null when there's no such payment. The retry worker, or anot… | Decision | high | ADR-0008 | done |
| C0469 | folio/src/Folio.Payments/ProviderWebhookEndpoints.cs:43 | NOC0001 | Null when there's no such payment. | Intent | high | code | done |

## folio/src/Folio.ServiceDefaults

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0364 | folio/src/Folio.ServiceDefaults/BackOff.cs:5 | NOC0001 | The back-off of a retry loop that never gives up: First afte… | Intent | high | code | done |
| C0365 | folio/src/Folio.ServiceDefaults/ClientAddresses.cs:7 | NOC0001 | The AppHost sets Clients:&lt;service> to the base address of ea… | Intent | high | code | done |
| C0366 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:6 | NOC0001 | AddServiceDefaults gives every HttpClient the standard resil… | Intent | high | code | done |
| C0367 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:9 | NOC0001 | The circuit breaker requires a sampling duration of at least… | Intent | high | code | done |
| C0368 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:12-13 | NOC0001 | For a client whose caller owns every retry: the standard han… | Intent | high | code | done |
| C0369 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:16 | NOC0001 | RemoveAllResilienceHandlers is experimental; it is the only… | Intent | user | code | done |
| C0371 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:21 | NOC0001 | For a client whose unsafe requests mustn't be sent twice at… | Noise | high |  | pending |
| C0370 | folio/src/Folio.ServiceDefaults/ClientResilience.cs:22-23 | NOC0001 | For a client whose unsafe requests are idempotent: they may… | Intent | high | code | done |
| C0372 | folio/src/Folio.ServiceDefaults/Extensions.cs:35 | NOC0001 | Health endpoints in production have security implications: h… | Intent | high | code | done |

## folio/src/Folio.Web

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0373 | folio/src/Folio.Web/BffClient.cs:7-8 | NOC0001 | The Web BFF's API, the only origin the app calls. A 401 from… | Intent | high | code | done |
| C0374 | folio/src/Folio.Web/Layout/Header.razor:29 | NOC0001 | Full-page navigations: the BFF, not the app, handles these r… | Intent | high | code | done |
| C0375 | folio/src/Folio.Web/Pages/OrderPage.razor:46 | NOC0001 | The payment's outcome can arrive after the page loads, so th… | Intent | high | code | done |
| C0376 | folio/src/Folio.Web/Pages/OrderPage.razor:66 | NOC0001 | The user left the page, or it moved to another order. | Intent | high | code | done |
| C0377 | folio/src/Folio.Web/Shown.cs:5 | NOC0001 | Text written for people. The BFF sends domain values; the we… | Intent | high | code | done |
| C0378 | folio/src/Folio.Web/UserSession.cs:3 | NOC0001 | Who is signed in, as the BFF says. The session itself is the… | Intent | high | code | done |

## folio/src/Folio.WebBff

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0379 | folio/src/Folio.WebBff/BffAuthentication.cs:7 | NOC0001 | A cookie BFF: a confidential OIDC client using code + PKCE,… | Intent | user | code | done |
| C0380 | folio/src/Folio.WebBff/BffAuthentication.cs:57 | NOC0001 | Over plain HTTP the default Secure correlation and nonce coo… | Intent | high | code | done |
| C0381 | folio/src/Folio.WebBff/BffAuthentication.cs:79 | NOC0001 | An open redirect would let any site bounce a signed-in user… | Intent | high | code | done |
| C0382 | folio/src/Folio.WebBff/FolioServiceClients.cs:17-18 | NOC0001 | Placing an order isn't safe to repeat: a retried POST /order… | Intent | high | code | done |
| C0383 | folio/src/Folio.WebBff/FolioServiceClients.cs:24-25 | NOC0001 | Inner services trust the BFF to say who the user is; they ne… | Decision | user | ADR-0011 | done |
| C0470 | folio/src/Folio.WebBff/FolioServiceClients.cs:24 | NOC0001 | A request that passes through more than once, as a retry doe… | Intent | high | code | done |
| C0384 | folio/src/Folio.WebBff/WebAppHosting.cs:3-5 | NOC0001 | Serves Folio.Web, the Blazor WebAssembly app, from the BFF's… | Intent | high | code | done |

## folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0385 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/ApiDrivers.cs:12 | NOC0001 | The drivers sign in through the BFF's real code flow, with a… | Intent | high | code | done |
| C0386 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/ApiSession.cs:3-4 | NOC0001 | Who the spec's actor drivers act as: the user who last signe… | Intent | high | code | done |
| C0387 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/KafkaOrderEventsProbe.cs:6-7 | NOC0001 | Reads Commerce's order events as a real consumer would: from… | Decision | user | ADR-0010 | done |
| C0471 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/KafkaOrderEventsProbe.cs:6 | NOC0001 | Reads Commerce's order events as a real consumer would: from… | Intent | high | code | done |
| C0388 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/KafkaOrderEventsProbe.cs:24 | NOC0001 | Only the fields this suite reads. | Intent | high | code | done |
| C0389 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/OrderEvents.cs:9 | NOC0001 | The probe reads through the suite's SutKafka, so the suite m… | Intent | high | code | done |
| C0390 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Publisher.cs:12 | NOC0001 | The feed posts straight to the catalogue's webhook, so the S… | Intent | high | code | done |
| C0391 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/PublisherFeed.cs:7 | NOC0001 | Pushes to the catalogue's publisher webhook as the publisher… | Intent | high | code | done |
| C0392 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/ShownText.cs:5 | NOC0001 | The web app shows text written for people; specs assert doma… | Intent | high | code | done |
| C0393 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/ShownText.cs:27 | NOC0001 | Prices are shown in pounds, en-GB, whatever the browser's lo… | Intent | high | code | done |
| C0394 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/WebDrivers.cs:12 | NOC0001 | The catalogue has no web driver: it is only ever arranged, a… | Intent | high | code | done |
| C0395 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/WebPricingDriver.cs:6 | NOC0001 | The staff area's book page. Someone who isn't staff never se… | Intent | high | code | done |
| C0396 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/WebSessions.cs:6 | NOC0001 | Each user's page in the web app, and who the spec's web driv… | Intent | high | code | done |
| C0397 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/WebSessions.cs:15 | NOC0001 | The real sign-in flow, as a user clicks through it: the iden… | Intent | high | code | done |
| C0398 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/Web/WebShoppingDriver.cs:46 | NOC0001 | Loads the book page afresh on every read, as a customer relo… | Intent | high | code | done |
| C0399 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/WebBffClient.cs:9 | NOC0001 | The Web BFF's API as its browser client uses it: through eac… | Intent | high | code | done |
| C0400 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/WebBffClient.cs:15 | NOC0001 | The code flow, headless: /login redirects to the issuer, who… | Intent | high | code | done |
| C0401 | folio/tests/Commerce/Folio.Commerce.Acceptance.Drivers/WebBffClient.cs:52 | NOC0001 | The caller reads the answer, including a refusal, and dispos… | Intent | high | code | done |

## folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0402 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/BookBuilder.cs:3 | NOC0001 | Defaults for everything a spec doesn't mention. | Intent | high | code | done |
| C0403 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/BookBuilder.cs:8 | NOC0001 | A name, aliased when the book is added, like the title. | Intent | high | code | done |
| C0404 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/CatalogueDsl.cs:8-9 | NOC0001 | Catalogue setup, and checks the spec's channel needn't make.… | Intent | high | code | done |
| C0405 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/FulfilmentDsl.cs:7 | NOC0001 | The Fulfilment unit, seen from Commerce: an external party t… | Intent | high | code | done |
| C0406 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/ICatalogueDriver.cs:3 | NOC0001 | Acts as the user it signed in, in a session of its own, so i… | Intent | high | code | done |
| C0407 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/ICatalogueDriver.cs:6 | NOC0001 | Signs in through the real sign-in flow; the identity provide… | Intent | high | code | done |
| C0408 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IOrderEventsProbe.cs:3-4 | NOC0001 | What Commerce tells the units downstream of it about orders,… | Intent | high | code | done |
| C0409 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IPricingDriver.cs:3 | NOC0001 | Acts as the spec's actor, the same user the shopping driver… | Intent | high | code | done |
| C0410 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IPricingDriver.cs:6 | NOC0001 | Signs in through the real sign-in flow; the identity provide… | Intent | high | code | done |
| C0411 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IPublisherFeed.cs:3-4 | NOC0001 | The publisher's push to Folio, as the publisher sends it. Im… | Intent | high | code | done |
| C0412 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IShoppingDriver.cs:3 | NOC0001 | Later calls on any driver act as the signed-in user. | Intent | high | code | done |
| C0413 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IShoppingDriver.cs:6 | NOC0001 | Signs in through the real sign-in flow; the identity provide… | Intent | high | code | done |
| C0414 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IShoppingDriver.cs:11 | NOC0001 | The price a customer sees for the book. | Noise | high |  | pending |
| C0415 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/IdentityStub.cs:5 | NOC0001 | Folio's identity provider in the acceptance profile: Lamina'… | Intent | high | code | done |
| C0416 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/PaymentProviderStub.cs:8-10 | NOC0001 | Payments creates a payment with POST /payments {amount (penc… | Intent | high | code | done |
| C0417 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/PaymentProviderStub.cs:28 | NOC0001 | Payments gets a 201 with an empty body, so it can't tell whe… | Intent | high | code | done |
| C0418 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/PricingDsl.cs:7-8 | NOC0001 | Setting the catalogue's prices by hand, as the spec's actor… | Intent | high | code | done |
| C0419 | folio/tests/Commerce/Folio.Commerce.Acceptance.Dsl/PublisherDsl.cs:6 | NOC0001 | The publisher upstream of the catalogue: it pushes price cha… | Intent | high | code | done |

## folio/tests/Commerce/Folio.Commerce.Acceptance.Specs

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0420 | folio/tests/Commerce/Folio.Commerce.Acceptance.Specs/BrokenSpecs.cs:3-4 | NOC0001 | Fails on purpose, to show what a failing spec reports (phase… | Intent | high | code | done |
| C0421 | folio/tests/Commerce/Folio.Commerce.Acceptance.Specs/BrokenWebSpecs.cs:5-8 | NOC0001 | Fails on purpose on the web channel, to show what a failing… | Intent | high | code | done |
| C0422 | folio/tests/Commerce/Folio.Commerce.Acceptance.Specs/FolioSuite.cs:33 | NOC0001 | The payment provider stub's webhooks go to Payments. | Intent | high | code | done |
| C0423 | folio/tests/Commerce/Folio.Commerce.Acceptance.Specs/PaymentRecoverySpecs.cs:5 | NOC0001 | Payment recovery happens behind the user's back, so these sp… | Intent | high | code | done |

## folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Drivers

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0424 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Drivers/KafkaOrderEventsFeed.cs:7-8 | NOC0001 | Sends Commerce's order events as Commerce would: to the topi… | Decision | user | ADR-0010 | done |
| C0472 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Drivers/KafkaOrderEventsFeed.cs:7 | NOC0001 | Sends Commerce's order events as Commerce would: to the topi… | Intent | high | code | done |
| C0425 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Drivers/KafkaOrderEventsFeed.cs:30 | NOC0001 | Everything Fulfilment requires of the event: it reads every… | Intent | high | code | done |
| C0426 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Drivers/OrderEvents.cs:9 | NOC0001 | The feed publishes through the suite's SutKafka, so the suit… | Intent | high | code | done |

## folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0427 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/BookingAttempt.cs:3 | NOC0001 | One booking request the carrier received: what it answered,… | Intent | high | code | done |
| C0428 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/CarrierDsl.cs:17-18 | NOC0001 | Counts attempts and doesn't time them. Each must carry the s… | Intent | high | code | done |
| C0429 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/CarrierStub.cs:8-10 | NOC0001 | Fulfilment books a shipment with POST /shipments {reference… | Intent | high | code | done |
| C0430 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/CarrierStub.cs:34-35 | NOC0001 | Posts {type: "shipment.collected", shipmentId, reference, oc… | Intent | high | code | done |
| C0431 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/CommerceDsl.cs:6 | NOC0001 | The Commerce unit, seen from Fulfilment: an external party t… | Intent | high | code | done |
| C0432 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/CustomerEmail.cs:3 | NOC0001 | A customer's email address is their alias at folio.test, so… | Intent | high | code | done |
| C0433 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/EmailDsl.cs:12 | NOC0001 | The email must carry the spec's test ID, which it only has i… | Intent | high | code | done |
| C0434 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/EmailGatewayStub.cs:7-8 | NOC0001 | Notifications sends an email with POST /messages {to, templa… | Intent | high | code | done |
| C0435 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/IOrderEventsFeed.cs:3-4 | NOC0001 | What Commerce tells Fulfilment about orders, sent as Commerc… | Intent | high | code | done |
| C0436 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/IShipmentsDriver.cs:5 | NOC0001 | Null while Fulfilment has no shipment for the order. | Intent | high | code | done |
| C0437 | folio/tests/Fulfilment/Folio.Fulfilment.Acceptance.Dsl/SentEmail.cs:3-4 | NOC0001 | One email the gateway received: what it answered, what the e… | Intent | high | code | done |

## folio/tests/unit/Folio.Catalogue.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0438 | folio/tests/unit/Folio.Catalogue.Tests/PublisherWebhookTests.cs:94 | NOC0001 | Only the webhook's own log lines: the framework's categories… | Intent | high | code | done |

## folio/tests/unit/Folio.Fulfilment.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0439 | folio/tests/unit/Folio.Fulfilment.Tests/BookingHarness.cs:10-11 | NOC0001 | Fulfilment's booking in a host of its own: an in-memory data… | Intent | high | code | done |
| C0440 | folio/tests/unit/Folio.Fulfilment.Tests/BookingHarness.cs:51 | NOC0001 | As the OrderCompleted consumer hands over an order: one line… | Intent | high | code | done |
| C0441 | folio/tests/unit/Folio.Fulfilment.Tests/BookingHarness.cs:63 | NOC0001 | A shipment left in the database by an earlier run of Fulfilm… | Intent | high | code | done |
| C0442 | folio/tests/unit/Folio.Fulfilment.Tests/BookingHarness.cs:90 | NOC0001 | The worker records the carrier's answer just after the call… | Intent | high | code | done |
| C0443 | folio/tests/unit/Folio.Fulfilment.Tests/CarrierWebhookTests.cs:91 | NOC0001 | A shipment the carrier has an ID for, whatever its status: a… | Intent | high | code | done |
| C0444 | folio/tests/unit/Folio.Fulfilment.Tests/FailingRecordings.cs:6 | NOC0001 | The database refuses the first n saves that record a carrier… | Intent | high | code | done |
| C0445 | folio/tests/unit/Folio.Fulfilment.Tests/FakeCarrier.cs:6 | NOC0001 | The carrier's booking API. It answers the nth call with the… | Intent | high | code | done |
| C0446 | folio/tests/unit/Folio.Fulfilment.Tests/WatchedClock.cs:6 | NOC0001 | A fake clock that tells the test each time something starts… | Intent | high | code | done |

## folio/tests/unit/Folio.Notifications.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0447 | folio/tests/unit/Folio.Notifications.Tests/DispatchHarness.cs:9-10 | NOC0001 | Notifications' outbox and dispatcher in a host of their own:… | Intent | high | code | done |
| C0448 | folio/tests/unit/Folio.Notifications.Tests/DispatchHarness.cs:47 | NOC0001 | Starts the host and waits for the dispatcher's first, empty,… | Intent | high | code | done |
| C0449 | folio/tests/unit/Folio.Notifications.Tests/DispatchHarness.cs:54 | NOC0001 | As the ShipmentCollected consumer hands over an event. | Intent | high | code | done |
| C0450 | folio/tests/unit/Folio.Notifications.Tests/FakeEmailGateway.cs:6 | NOC0001 | The email gateway's API. It answers the nth call with the te… | Intent | high | code | done |
| C0451 | folio/tests/unit/Folio.Notifications.Tests/WatchedClock.cs:6 | NOC0001 | A fake clock that tells the test each time something starts… | Intent | high | code | done |

## folio/tests/unit/Folio.Payments.Tests

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0452 | folio/tests/unit/Folio.Payments.Tests/PaymentRetryWorkerTests.cs:106 | NOC0001 | Nudges the clock in case the worker set its timer just after… | Intent | high | code | done |
| C0453 | folio/tests/unit/Folio.Payments.Tests/ProviderWebhookTests.cs:97 | NOC0001 | Something else settles the payment after the webhook read it… | Intent | high | code | done |
| C0454 | folio/tests/unit/Folio.Payments.Tests/RetryHarness.cs:10-11 | NOC0001 | Payments' retry worker in a host of its own: an in-memory da… | Intent | high | code | done |
| C0455 | folio/tests/unit/Folio.Payments.Tests/RetryHarness.cs:35 | NOC0001 | The fake clock's time when each create reached the provider. | Intent | high | code | done |
| C0456 | folio/tests/unit/Folio.Payments.Tests/RetryHarness.cs:45 | NOC0001 | The answer may act on the harness first, as something else t… | Intent | high | code | done |
| C0457 | folio/tests/unit/Folio.Payments.Tests/RetryHarness.cs:72 | NOC0001 | A payment whose first create lost its answer just now, as Pa… | Intent | high | code | done |
| C0458 | folio/tests/unit/Folio.Payments.Tests/RetryHarness.cs:97 | NOC0001 | What the provider's payment.succeeded webhook does to the pa… | Intent | high | code | done |
