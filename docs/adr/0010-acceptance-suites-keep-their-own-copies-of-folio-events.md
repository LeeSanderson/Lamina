# Acceptance suites keep their own copies of Folio's events

The acceptance suites never reference `Folio.Events`. Each suite's Drivers project declares `internal` copies of the events it reads or sends, with only the fields it uses and literal topic and header names. The AppHost, which the suites reference, also names Kafka topics literally for the same reason. A breaking event change then fails a spec the way it would fail a real consumer, and a suite stays honest against a deployed SUT built from an older commit ([#69](https://github.com/LeeSanderson/Lamina/issues/69)).

The cost is duplication: a field added to an event must also be added to each suite copy that uses it. Sharing `Folio.Events` would remove the duplication, and a breaking change would then compile cleanly on both sides and never be caught.
