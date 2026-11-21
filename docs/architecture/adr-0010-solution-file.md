# ADR 0010: The solution file is Sendify.slnx

- Status: Accepted
- Date: 2026-11-11
- Pull request: [#84](https://github.com/isaac-world/sendify/pull/84)
- Issue: [#2](https://github.com/isaac-world/sendify/issues/2)

## Context

The .NET projects need one solution file that CI, the Dev Container, and local `dotnet` commands all use. Issue #2 asks for that file to be `Sendify.slnx`. During Phase 0 the solution was switched to that name.

## Decision

The solution file at the repository root is `Sendify.slnx`.

These commands use it:

- `dotnet build Sendify.slnx`
- `dotnet test Sendify.slnx`
- `dotnet format Sendify.slnx --verify-no-changes`
- `dotnet restore Sendify.slnx` in `.devcontainer/post-create.sh`

The Dev Container setting `dotnet.defaultSolution` points at the same file. There is no `Sendify.sln` in the tree.

## Alternatives considered

- A classic `Sendify.sln` file. The Phase 0 work switched the solution to `Sendify.slnx`, which is the name issue #2 requires. CI and the container use that file.

## Consequences

- New projects are added to `Sendify.slnx`. A second solution file would make CI and the Dev Container disagree.
- Editors that only understand the older solution format need the SDK support that reads `.slnx`. The repository pins the .NET 10 SDK for that.
