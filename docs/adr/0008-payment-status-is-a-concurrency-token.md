# A payment's status is a concurrency token

Two writers settle a payment: the provider's webhook and Payments' retry worker (and the create call, when the webhook beats its answer). Neither may overwrite the other's outcome, so `Payment.Status` is an EF Core concurrency token and a save fails when the status changed since the payment was read. The losing writer drops its attempt and the earlier outcome stands; the webhook reads the payment again and confirms it afresh, a bounded number of times, because statuses only move forward.

A lock or a serialised queue per payment was the alternative. Optimistic concurrency needs no lock across the provider call, which can take seconds.
