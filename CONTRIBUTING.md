# Contributing to Shmuelie.Zio

Thank you for your interest in contributing to `Shmuelie.Zio`!

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (pinned via `global.json`)
- PowerShell 7.4+ (`pwsh`) for running the packaging verification harness

## Building, Testing, and Validating Locally

From the repository root:

```powershell
dotnet restore Shmuelie.Zio.slnx
dotnet build Shmuelie.Zio.slnx -c Release --no-restore
dotnet test --solution Shmuelie.Zio.slnx -c Release --no-build
dotnet format Shmuelie.Zio.slnx --verify-no-changes --no-restore
dotnet pack Shmuelie.Zio.slnx -c Release --no-build
./eng/package/Test-Packages.ps1 -Configuration Release
```

To build and preview the DocFX documentation site locally:

```powershell
dotnet tool restore
dotnet docfx docs/docfx.json --warningsAsErrors
dotnet docfx docs/docfx.json --serve
```

## Coding & Package Standards

- **Trim-safe and NativeAOT-compatible**: All library packages under `src/` set `IsAotCompatible=true` and `TrimmerSingleWarn=false` and must pass the NativeAOT consumer smoke test in `eng/consumer/`.
- **Public API tracking**: Update `PublicAPI.Unshipped.txt` whenever adding or modifying public symbols.
- **Formatting**: Follow `.editorconfig` and verify with `dotnet format Shmuelie.Zio.slnx --verify-no-changes --no-restore`.
- **Tests**: Add focused xUnit v3 tests under `tests/` covering new behavior and edge cases.
- **New packages**: Every new packable project under `src/` must include XML doc comments, `README.md`, `CHANGELOG.md`, `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt`, an entry in `package-policy.json`, an icon under `assets/packages/`, and smoke-test coverage in `eng/consumer/`.

## Pull Request Process

1. Open an issue first for substantial features or API changes so the design can be discussed before implementation.
2. Create a topic branch from `main` with clear, focused commits.
3. Ensure builds, tests, formatting checks, package smoke tests, and DocFX builds pass locally.
4. Open a pull request against `main` describing what changed, why, and how it was verified.
