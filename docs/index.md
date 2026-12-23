---
_layout: landing
title: Shmuelie.Zio
description: Trim-safe, NativeAOT-compatible .NET 10 extensions, custom IFileSystem implementations, and FileSystemGlobbing integration for Zio.
---

# Shmuelie.Zio

Trim-safe, NativeAOT-compatible `.NET 10` libraries extending [Zio](https://github.com/xoofx/zio) with additional `IFileSystem` implementations, archive helpers, and [Microsoft.Extensions.FileSystemGlobbing](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing) integration.

## Packages

| Package | Overview | Guide |
|---|---|---|
| **Shmuelie.Zio.FileSystems** | `FlatFileSystem`, `ReadOnlyFlatFileSystem`, `AssemblyFileSystem`, and `SaveAsync`/`LoadAsync` zip archive extensions. | [File Systems Guide](guides/filesystems.md) |
| **Shmuelie.Zio.Glob** | `DirectoryInfo` and `FileInfo` globbing adapters plus `UPath`-friendly `MatcherExtensions`. | [Globbing Guide](guides/globbing.md) |
| **Shmuelie.Zio.Windows** | `ResourceFileSystem` exposing unmanaged Win32 PE resources over `ReadOnlyFlatFileSystem`. | [Windows Resources Guide](guides/windows.md) |

## Quick Links

- [Guides Overview](guides/index.md)
- [Getting Started](guides/getting-started.md)
- [API Reference](api/index.md)
- [Changelog](../CHANGELOG.md)
- [GitHub Repository](https://github.com/shmuelie/Shmuelie.Zio)
