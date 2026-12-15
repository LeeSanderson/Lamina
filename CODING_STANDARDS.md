# Coding Standards

Analyzer rules from `Opinionated.DotNet.CodingStandards` are enforced by the build (`TreatWarningsAsErrors`). This file covers what tooling can't check.

## No comments

Don't write comments. The build fails on them: the NoComments rules from `Opinionated.DotNet.CodingStandards` are build errors through `TreatWarningsAsErrors`.

Each kind of knowledge has a place that can't drift out of date next to one file:

- **What the code does** goes in the code. Rename, extract a method whose name states its intent, or introduce an explaining variable, constant or type.

   ```csharp
   // Avoid
   // Skip items that are discontinued and out of stock
   if (item.Discontinued && item.Stock == 0) continue;

   // Prefer
   if (item.IsUnavailable) continue;
   ```

- **Expected behaviour** goes in a test: its name and assertions say what the code must do.
- **Why it was done this way** goes in an ADR in `docs/adr/`, when the choice is hard to reverse, surprising without context and a real trade-off. Anything less is a name or a test.
- **A debt** (a workaround, a shortcut, deferred work) goes in a GitHub issue.
- **A tool instruction** goes in an attribute: `[SuppressMessage]` on the smallest member, or `[StringSyntax]`.
- **History** ("added for phase 1", "changed by X") and **commented-out code** go nowhere: git holds them.

XML doc comments (`///`) are allowed only on the public API of the package projects in `packages/src`, where NuGet users read them in IntelliSense. Write one only when it says more than the signature does. `CS1591` is disabled on purpose.
