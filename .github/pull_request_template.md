## Summary

<!-- Briefly describe what this change does and why. -->

## Changes

-

## Validation

- [ ] `dotnet build Shmuelie.Zio.slnx -c Release`
- [ ] `dotnet test --solution Shmuelie.Zio.slnx -c Release --no-build`
- [ ] `dotnet format Shmuelie.Zio.slnx --verify-no-changes --no-restore`
- [ ] `./eng/package/Test-Packages.ps1 -Configuration Release` (when packaging or public APIs change)
- [ ] `dotnet docfx docs/docfx.json --warningsAsErrors` (when docs or XML comments change)
