---
title: Getting Started
description: Install Shmuelie.Zio .NET 10 packages and choose between FileSystems, Glob, and Windows libraries.
---

# Getting Started

All `Shmuelie.Zio` packages target `.NET 10`, enable nullable reference types, and are marked `IsAotCompatible=true` for trimming and NativeAOT deployments.

## Installation

Install only the packages you need:

```bash
dotnet add package Shmuelie.Zio.FileSystems
dotnet add package Shmuelie.Zio.Glob
dotnet add package Shmuelie.Zio.Windows
```

## Choosing a Package

- Use **Shmuelie.Zio.FileSystems** when building custom flat file systems, reading embedded assembly resources through `IFileSystem`, or snapshotting/restoring any `IFileSystem` to a `ZipArchive`.
- Use **Shmuelie.Zio.Glob** when you want `Microsoft.Extensions.FileSystemGlobbing` (`Matcher`) to evaluate glob patterns (`*`, `**`, `..`, includes, and excludes) against any Zio `IFileSystem`.
- Use **Shmuelie.Zio.Windows** on Windows when you need to inspect or stream unmanaged Win32 resources from PE binaries (`.dll` / `.exe`) as a read-only `IFileSystem`.

## Next Steps

- [File Systems Guide](filesystems.md)
- [Globbing Guide](globbing.md)
- [Windows Resources Guide](windows.md)
