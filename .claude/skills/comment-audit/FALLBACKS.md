# Fallbacks

Use these when Matt Pocock's skills are not installed. They follow the same conventions, so a codebase can switch to those skills later without moving anything.

## ADRs

One file per decision in `docs/adr/`, named `NNNN-short-slug.md` and numbered after the highest existing one (`0001` for the first). Create the folder with the first ADR.

```md
# {Short title of the decision}

{1 to 3 sentences: the context, what was decided, and why.}
```

Add a **Considered options** or **Consequences** section only when the comment it came from names a rejected alternative or a downstream effect worth keeping.

## Issues

If the repository has a GitHub remote and `gh` is signed in, create GitHub issues with `gh issue create`, labelled `needs-triage`. Confirm the target repository with `gh repo view --json nameWithOwner` before the first one, so a fork does not file into its upstream.

Otherwise write one markdown file per issue in `.scratch/comment-audit/issues/`, named `NN-short-slug.md` and numbered from `01`. The files are the only record of what the comments said, so check the folder is not ignored (`git check-ignore .scratch/comment-audit/issues/01.md`); if it is, use `docs/issues/` instead.

```md
# {Title}

Status: needs-triage

{What is wrong and why it matters.}

## Locations

- `src/Shop.Core/OrderRepository.cs:25 @ 4d0556d`: "TODO: add logging"
```

The issue's reference in the ledger is its file path. Commit the issue files with the batch that deletes their comments: they are the only record of what the comments said.
