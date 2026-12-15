---
name: comment-audit
description: Audit every comment in a C# or Razor codebase so NoComments.Analyzers can be enabled with nothing lost. Decisions become ADRs, excuses become issues, the rest is expressed in code or removed. Use when adopting NoComments.Analyzers on an existing codebase, or resuming a comment audit.
---

# Comment audit

A **comment audit** gives every comment in the codebase a category and a **destination**. Knowledge goes somewhere durable before its comment is deleted. When every comment has reached its destination, the NoComments rules go on with zero diagnostics.

**Package version:** 0.1.0

Work through the phases in order. Each phase ends on its completion criterion. A stopped audit resumes from the ledger, so it is safe to end a session between phases or between projects.

The **ledger** is the audit's state: `comment-audit.md` at the repository root holds one row per comment, and `comment-audit.json` holds the counts. Its format is in [LEDGER.md](LEDGER.md). Update both after every batch of work, and include them in the batch's commit. When a batch is committed once per project, each commit carries its own project's rows and the counts at that point.

## Start

1. **Check the starting state.** The git working tree is clean, the solution builds, and the tests pass. Find the build and test commands in the repository (README, CI workflow, solution file). With none documented, use `dotnet build <solution>` and `dotnet test`; when `global.json` sets the test runner to `Microsoft.Testing.Platform`, that is `dotnet test --solution <solution>`. If any check fails, report it to the user and stop: the audit refactors code, so it needs a green baseline to compare against.
2. **Look for Matt Pocock's skills.** The codebase is set up for them when `docs/agents/issue-tracker.md` exists. A skill being in your own skill list is not enough: the codebase's `docs/agents/` files are what connect them to its tracker and ADRs.
   - Set up: publish issues as `docs/agents/issue-tracker.md` says, take label names from `docs/agents/triage-labels.md`, and write ADRs in the location `docs/agents/domain.md` gives, with the `domain-modeling` skill's ADR format when that skill is available.
   - Not set up: use [FALLBACKS.md](FALLBACKS.md) for ADRs and issues. Tell the user once, in one line, that `npx skills add mattpocock/skills` and then `/setup-matt-pocock-skills` connect the audit to their issue tracker and ADR conventions. Continue with the fallbacks.
3. **Seed or resume.** If `comment-audit.md` exists, this is a resume: rescan (phase 1, steps 2 to 4) and continue at the first phase that has work left. If phase 7 already removed the `comment-audit` property group, put it back for the rescan. Otherwise start at phase 1.

## Phase 1: Set up and seed the ledger

1. **Add the package for the audit.** In the root `Directory.Build.props` (create it if absent), add:

   ```xml
   <PropertyGroup Label="comment-audit">
     <WarningsNotAsErrors>$(WarningsNotAsErrors);NOC0001;NOC0002;NOC0003;NOC0004</WarningsNotAsErrors>
     <ErrorLog>$(MSBuildProjectDirectory)/obj/comment-audit-$(TargetFramework).sarif,version=2.1</ErrorLog>
   </PropertyGroup>

   <ItemGroup>
     <PackageReference Include="NoComments.Analyzers" Version="{package version}" PrivateAssets="all" />
   </ItemGroup>
   ```

   `{package version}` is the **Package version** at the top of this skill.
   With central package management (`ManagePackageVersionsCentrally` is `true` in `Directory.Packages.props`), put the version in a `PackageVersion` item there and leave it off the `PackageReference`. If the codebase already references NoComments.Analyzers at another version, tell the user that this skill was written for the version above and ask which to use. The `comment-audit` property group keeps the rules from failing the build during the audit and writes a SARIF log per project; phase 7 removes it.
2. **Scan.** Run the solution build with `--no-incremental`, so every project compiles and writes its log. Read every `obj/comment-audit-*.sarif` (a single-target project writes `comment-audit-.sarif`; a multi-targeted one writes one per target framework). Keep the results whose `ruleId` starts with `NOC`. Each result's `physicalLocation` gives the file, as an absolute `file:///` URI that you convert to a path from the repository root, and the span of one comment. A `//` or `/* */` comment inside a Razor `@code` block is reported as NOC0001 or NOC0002 at the `.razor` path; `@* *@` comments are NOC0004. A comment reported by several target frameworks is one entry. For more than a few hundred results, write a throwaway script to extract them.
3. **Join adjacent lines.** Each `//` line is its own diagnostic. Join consecutive `//` lines that are alone on their lines, in the same file, with nothing between them, into one ledger entry: they are one thought. A tool comment (`// language=…`, `// ReSharper …`) is always its own entry, and so is a comment after code on the same line. If the lines of a joined entry turn out to need different categories, split it at the change.
4. **Merge into the ledger.** Match each entry to the ledger by its key (see [LEDGER.md](LEDGER.md)). A new entry gets a category and a confidence from [CATEGORIES.md](CATEGORIES.md): read the code around it, not only the comment. A NOC0003 row gets the category `Documentation` until phase 2 settles its project's policy. A ledger row with no matching result, and not `done` or `suppressed`, becomes `gone`.
5. **Commit** the package setup and the ledger: "Start the comment audit".

**Done when** every NOC result in the logs belongs to exactly one ledger row (a joined row holds several results), and every row has a category and a confidence.

## Phase 2: Settle the policies and the unsure comments

Ask the user these in one message, with your recommendation for each:

- **Legal comments**: one decision for the whole codebase.
  - (a) Delete them, with the blank line that followed each one. The `LICENSE` file covers the repository. Recommend this unless a license requires a notice in each file, or the file contains third-party code under its own license.
  - (b) Keep them. Wrap each C# header in `#pragma warning disable NOC0001` (or `NOC0002`) and the matching `#pragma warning restore`. NOC0004 has no per-file suppression, so a legal comment in a Razor file must still be deleted, or NOC0004 turned off for the whole project with `<NoWarn>`. Ask which, if there are any.
- **Documentation comments**: one decision per project where `GenerateDocumentationFile` is `true`.
  - (a) Audit them like any other comment: give each of the project's `Documentation` rows a category from [CATEGORIES.md](CATEGORIES.md).
  - (b) Keep them. Add a section scoped to the project folder to the `.editorconfig` at the repository root, for example `[src/MyLib/**.cs]` with `dotnet_diagnostic.NOC0003.severity = none`, and mark the project's `Documentation` rows `suppressed`. If there is no root `.editorconfig`, create one that starts with `root = true`. Recommend this for packable projects with a public API, whose documentation reaches users through IntelliSense.
- **Unsure comments**: every `unsure` row, batched by the pair of categories you are choosing between, with the location and text of each.

Record the answers in the ledger's **Policies** section and recategorise the unsure rows, with confidence `user`. Apply the legal and documentation policies now, deleting or suppressing as decided. Commit once per project; each project's `.editorconfig` section goes in that project's commit.

**Done when** both policies are recorded and applied, and no row is `unsure`.

## Phase 3: Decision comments to ADRs

1. Group the Decision rows by the decision they state. Several comments can state one decision.
2. Read the existing ADRs. A comment that contradicts an existing ADR goes to the user to resolve: never write a second ADR that disagrees with the first.
3. Draft one ADR per decision, with the source locations listed beside the draft. Show each draft to the user. The user accepts, edits or rejects it. A rejected decision becomes an Intent row.
4. Write the accepted ADRs, numbered after the highest existing one. Delete their source comments. Set each row's destination to the ADR's number and its status to `done`.
5. Build, then commit once per project. An ADR goes in the commit with its first source comment.

**Done when** no Decision row is `pending`.

## Phase 4: Excuse comments to issues

1. Group the Excuse rows by the underlying problem. Forty `TODO: add logging` comments are one issue with forty locations.
2. Draft one issue per problem: a title in the codebase's vocabulary, what is wrong and why it matters, the original comment text quoted, and a permalink to each location at the current commit (`https://<host>/<owner>/<repo>/blob/<sha>/<path>#L<line>`). Run `git remote` first. With no remote, write `<path>:<line> @ <sha>` instead of a permalink. With a remote, a permalink only resolves once that commit is on it: check with `git branch -r --contains HEAD`, and ask the user to push if it is not. Label each issue with the `needs-triage` role.
3. Show the user the whole list in one message. The user edits, merges or drops issues. A dropped issue's rows go back to the user for a category.
4. Publish the issues. Delete their source comments: each issue now holds the knowledge. Set each row's destination to the issue reference and its status to `done`.
5. Build, then commit once per project.

**Done when** no Excuse row is `pending`.

## Phase 5: Tool comments

First check that the tool comment still does something. A suppression whose warning cannot fire on that code (for example `PossibleMultipleEnumeration` above code that enumerates once) is Noise: propose deleting it instead of converting it. Replace each remaining tool comment with an equivalent in the same file:

| Tool comment | In-file equivalent |
|---|---|
| `// ReSharper disable once <Id>` | `[SuppressMessage("ReSharper", "<Id>")]` on the smallest member that contains the line |
| `// ReSharper disable <Id>` for a file | `[SuppressMessage("ReSharper", "<Id>")]` on the type |
| `// language=<lang>` or `// lang=<lang>` | `[StringSyntax(...)]` on the field, property or parameter. Use the `StringSyntaxAttribute` constant when one exists (`StringSyntaxAttribute.Regex`, `.Json`, `.Xml`). Move a local constant to a `private const` field first, named by the codebase's conventions for constants |
| `// ReSharper restore <Id>` | Delete it with its `disable` partner |

An attribute can cover more code than the comment did: `disable once` covered one line, and the attribute covers the whole member. Keep the change inside the file: the audit never adds suppressions to `.editorconfig` or project files for a tool comment.

Before changing any file, show the user one batch: each conversion with its location and the attribute it adds, marking every widened suppression; each tool comment you propose to delete; and each tool comment with no in-file equivalent, asking whether to drop the tool behaviour or wrap the comment in `#pragma warning disable` and `restore` for its NOC rule (this works in Razor `@code` blocks too). Apply what the user accepts, mention widened suppressions in the commit message, build and test, then commit once per project.

**Done when** no Tool row is `pending`.

## Phase 6: Intent comments to code

For each Intent row, take the first of these that applies:

1. **The code already says it.** Delete the comment.
2. **A small refactor says it.** Rename, extract a method, constant or local, introduce a named type or enum, then delete the comment. Keep the behaviour identical.
3. **It needs more.** A new test, a restructure, or a public API change becomes an issue, drafted, reviewed in one batch and published as in phase 4. Delete the comment when its issue is published.

Build and run the tests after each file's refactors. If they fail, undo that file's refactors and move its rows to step 3. Commit once per project.

**Done when** no Intent row is `pending`, and the tests pass.

## Phase 7: Noise comments and commented-out code

Delete them. Git history keeps commented-out code.

1. Rescan (phase 1, steps 2 to 4). Any new row goes back through the earlier phases first. The rescan's ledger updates go in this phase's first commit.
2. When every remaining `pending` row is Noise or Commented-out code, remove the `comment-audit` property group from `Directory.Build.props` and keep the `PackageReference`. While all four NOC rules are listed in `WarningsNotAsErrors`, `dotnet format` skips the analyzer and silently fixes nothing, so the code fix only works once the group is gone.
3. Run the code fix, which removes every remaining `//` and `/* */` comment in one pass, including those in Razor `@code` blocks:

   ```shell
   dotnet format analyzers <solution> --diagnostics NOC0001 NOC0002 NOC0003 --include-generated
   ```

   Delete Razor `@* *@` comments (NOC0004) by hand: they have no code fix. Delete by hand any comment the fix left behind.
4. Build and test, then commit once per project. Leave the `Directory.Build.props` change for phase 8's commit.

**Done when** no row is `pending`.

## Phase 8: Turn the analyzer on

1. Build with `--no-incremental` and confirm there are no NOC diagnostics. The rules now report at their default severity, Warning. Run the tests.
2. Delete `comment-audit.md` and `comment-audit.json`, and commit them with the `Directory.Build.props` change: "Enable NoComments.Analyzers".
3. Report to the user: the ADRs written, the issues filed, and the counts per category from the final summary. If the codebase does not already set `TreatWarningsAsErrors`, mention that it, or a severity of `error` in `.editorconfig`, makes new comments fail the build.

**Done when** the build reports no NOC diagnostics with the audit property group gone, and the ledger files are deleted.

## Asking the user

Categorise everything yourself. The user reviews what the audit produces: the policies, each ADR draft, the issue list, the tool-comment batch with its suppressions, and the rows you are unsure about. Ask in batches, never one comment at a time. Mark a row `unsure` whenever two categories fit and the choice changes its destination: a wrong Decision or Excuse loses knowledge, and a wrong Noise deletes it.
