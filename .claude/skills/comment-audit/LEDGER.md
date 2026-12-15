# Ledger format

The ledger is two files at the repository root. `comment-audit.md` holds the detail and is the source of truth. `comment-audit.json` holds the counts, recalculated from the markdown after every batch. Both are committed with each batch and deleted in phase 8.

## `comment-audit.md`

```md
# Comment audit

NoComments.Analyzers 0.1.0. Started 2026-12-11 at commit 4d0556d.

## Policies

- Legal comments: delete. The LICENSE file covers the repository.
- Documentation comments in src/Shop.Core: keep. NOC0003 is off for src/Shop.Core in .editorconfig.

## src/Shop.Core

| ID | Location | Rule | Text | Category | Confidence | Destination | Status |
|---|---|---|---|---|---|---|---|
| C0001 | src/Shop.Core/Order.cs:1 | NOC0001 | Copyright (c) 2026 Example Shop. Licensed… | Legal | high | deleted | done |
| C0002 | src/Shop.Core/OrderRepository.cs:14-16 | NOC0001 | We deliberately keep orders in a plain list… | Decision | high | ADR-0001 | done |
| C0003 | src/Shop.Core/OrderRepository.cs:25 | NOC0001 | TODO: add logging | Excuse | high | #42 | done |
| C0004 | src/Shop.Core/PriceCalculator.cs:17 | NOC0001 | Add 20% VAT to orders shipped to the UK | Intent | high | | pending |
```

One section per project, named by its folder. One row per ledger entry (adjacent `//` lines are one entry).

| Column | Content |
|---|---|
| ID | `C` and a number, never reused. |
| Location | Path from the repository root, and the line or line range at the last scan. |
| Rule | The NOC rule ID. |
| Text | The comment without its delimiters, cut to about 60 characters. For a documentation comment, the text inside its first element (`<summary>`), without the tags. Put a backslash before each pipe character, and write `<` as `&lt;`. |
| Category | Commented-out code, Tool, Legal, Excuse, Decision, Intent or Noise. `Documentation` for a NOC0003 row until phase 2 settles its project's policy, and for good if the policy keeps the comments. |
| Confidence | `high` or `low` as you categorised it, or `user` when the user settled it. |
| Destination | Where the knowledge went: `ADR-NNNN`, an issue reference, `refactor`, `attribute`, `deleted`, `pragma` or `editorconfig`. Empty until done. |
| Status | See below. |

### Status

| Status | Meaning |
|---|---|
| `pending` | Categorised. Its phase has not handled it yet. |
| `unsure` | Two categories fit. Waiting for the user (phase 2). |
| `done` | The comment is gone and its destination holds what it said. |
| `suppressed` | The comment stays, under an in-file suppression or a documentation policy. |
| `gone` | The comment disappeared outside the audit, for example in someone else's commit. |

### Key

Rows are matched across scans by **key**: the file path, the comment text with whitespace collapsed, and the occurrence number of that text in the file. Line numbers move as the audit edits files, so they are not part of the key. Update a matched row's Location on every scan.

## `comment-audit.json`

```json
{
  "packageVersion": "0.1.0",
  "updated": "2026-12-11",
  "comments": 29,
  "remaining": 12,
  "byCategory": {
    "commentedOutCode": { "pending": 1, "unsure": 0, "done": 0, "suppressed": 0, "gone": 0 },
    "tool": { "pending": 2, "unsure": 0, "done": 0, "suppressed": 0, "gone": 0 },
    "legal": { "pending": 0, "unsure": 0, "done": 4, "suppressed": 0, "gone": 0 },
    "excuse": { "pending": 0, "unsure": 0, "done": 4, "suppressed": 0, "gone": 0 },
    "decision": { "pending": 0, "unsure": 0, "done": 3, "suppressed": 0, "gone": 0 },
    "intent": { "pending": 6, "unsure": 1, "done": 0, "suppressed": 0, "gone": 0 },
    "noise": { "pending": 2, "unsure": 0, "done": 0, "suppressed": 0, "gone": 0 },
    "documentation": { "pending": 0, "unsure": 0, "done": 0, "suppressed": 9, "gone": 0 }
  },
  "adrs": 2,
  "issues": 3
}
```

`remaining` is the number of rows that are `pending` or `unsure`. The analyzer can be turned on when it is 0.
