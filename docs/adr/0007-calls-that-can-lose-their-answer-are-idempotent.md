# Calls that can lose their answer are idempotent, and are sent again

When a Folio service can't tell whether a call took effect (a timeout, a dropped connection, an unreadable answer, or a failure to record the answer), it sends the same call again rather than asking what happened. Every such call is idempotent: Fulfilment books with the order ID as the carrier's `Idempotency-Key`; Payments resubmits with the payment's stored `Idempotency-Key` from its retry worker ([#17](https://github.com/LeeSanderson/Lamina/issues/17)); and Ordering's calls to reserve stock, settle stock and create a payment are idempotent by order ID. A repeat may only follow a failed attempt, never overlap one still in flight, so those clients don't cut attempts short (`WithoutCuttingAttemptsShort`).

The same rule sets an order of operations. When a payment outcome arrives, Ordering commits or releases the order's stock in the Catalogue before it records the order's new status. The Catalogue's commit and release are idempotent by order ID, so if the status update never happens, the next outcome for the order settles the stock again without harm.

The alternative, a status query after every lost answer, needs a query endpoint on each provider and still leaves a window between the query and the retry.
