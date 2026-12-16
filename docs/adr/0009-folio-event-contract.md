# Folio's event contract: additive JSON, time in `occurred-at`, one partition keyed by order ID

Folio's Kafka events are a contract between deployable units that deploy separately, so:

- **Evolution is additive only.** A breaking change is a new event type, never a change to an existing record.
- **Event time lives only in the `occurred-at` header** (ISO 8601 `"O"`, from `TimeProvider`). Folio never sets the broker timestamp: the broker rejects timestamps more than an hour ahead and deletes backdated records at the next retention check (Plan.md §6.6), which would break per-test time.
- **Every topic has one partition and is keyed by order ID**, so one order's events stay in order. Throughput is capped at one consumer per group, which a demo never reaches.
