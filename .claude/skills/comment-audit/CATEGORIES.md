# Comment categories

Every ledger row gets exactly one category. Test the categories **in this order** and take the first that fits: the order puts the categories that carry knowledge ahead of the ones that get deleted.

## 1. Commented-out code

Code turned into a comment so that it no longer compiles: the text parses as statements, members or markup.

- `// var discount = order.Net * 0.1m;`
- `/* if (legacy) { Migrate(); } */`

**Destination:** delete (phase 7). Git history keeps it.

**Unsure when** it reads as a usage example (`// usage: var x = Parse("42");`): that is Intent.

## 2. Tool comment

A comment that a tool reads as an instruction.

- `// ReSharper disable once InconsistentNaming`
- `// language=regex`, `// lang=json`
- `// ReSharper restore ...`

**Destination:** an in-file equivalent, or a user decision (phase 5).

**Unsure when** the tool is unknown to you: ask the user which tool reads it.

## 3. Legal comment

A license or copyright notice, usually the first comment in the file.

- `// Copyright (c) Contoso. Licensed under the MIT License.`

**Destination:** the codebase's legal policy (phase 2).

**Unsure when** the notice names a different owner or license from the repository's `LICENSE`: it may mark third-party code.

## 4. Excuse comment

A comment that admits the code is knowingly worse than it should be: a hack, a workaround, temporary code or deferred work. An excuse can carry a reason; the admission of a debt is what makes it an excuse.

Signals: `TODO`, `FIXME`, `HACK`, `XXX`, `workaround`, `temporary`, `for now`, `until`, `remove when`, `should really`, `quick fix`.

- `// HACK: round twice because the gateway truncates. Remove when gateway v2 ships.`
- `// TODO: add logging`

**Destination:** an issue (phase 4).

**Unsure when** the signal word describes the domain rather than the code (`// temporary reservations expire after 15 minutes` is Intent).

## 5. Decision comment

A comment that records a choice which passes **all three** tests:

1. **Hard to reverse**: changing it later costs real work (a migration, a re-benchmark, a contract change).
2. **Surprising without context**: a reader would wonder why it was done this way, and might "fix" it.
3. **A real trade-off**: there was a genuine alternative, and it was rejected for a reason.

- `// Plain list rather than EF Core: bulk imports took minutes through the change tracker.`
- `// Orders are never deleted: finance needs the full history for audits.`

**Destination:** an ADR (phase 3). A choice that fails any test is an Intent comment.

**Unsure when** you can tell a choice was made but not whether it passes the tests: the user knows the cost of reversing it.

## 6. Intent comment

A comment that says what code does or why, which names, types or tests could say instead. Documentation comments in an audited project are usually Intent or Noise.

- `// Add 20% VAT to orders shipped to the UK` → `UkVatMultiplier`, `ShipsToUk`
- `/// <param name="timeout">In seconds.</param>` → `TimeSpan timeout`

**Destination:** code (phase 6), or an issue when the change is too large.

## 7. Noise comment

A comment that repeats what the code already says, or says nothing: section labels, restated names, empty comments.

- `// return the total` above `return total;`
- `@* Order list *@` above the order list markup

**Destination:** delete (phase 7).

## Confidence

Record `high` or `low` for each row. Use `low`, and status `unsure`, when the comment fits two categories with different destinations, or matches an **Unsure when** above. Read the surrounding code before deciding: a comment's category often depends on whether the code already says the same thing.
