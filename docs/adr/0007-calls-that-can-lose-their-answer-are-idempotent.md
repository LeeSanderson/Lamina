# Calls that can lose their answer are idempotent, and are sent again

When a Folio service can't tell whether a call took effect (a timeout, a dropped connection, an unreadable answer, or a failure to record the answer), it sends the same call again rather than asking what happened. Every such call is idempotent: Fulfilment books with the order ID as the carrier's `Idempotency-Key`; Payments resubmits with the payment's stored `Idempotency-Key` from its retry worker ([#17](https://github.com/LeeSanderson/Lamina/issues/17)); and Ordering's calls to reserve stock, settle stock and create a payment are idempotent by order ID. A repeat may only follow a failed attempt, never overlap one still in flight, so those clients don't cut attempts short (`WithoutCuttingAttemptsShort`).

The alternative, a status query after every lost answer, needs a query endpoint on each provider and still leaves a window between the query and the retry.
