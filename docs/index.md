# Shmuelie.Zio

Trim-safe, NativeAOT-compatible `.NET 10` libraries extending [Zio](https://github.com/xoofx/zio) with additional `IFileSystem` implementations, archive helpers, and [Microsoft.Extensions.FileSystemGlobbing](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing) integration.

## Packages

| Package | Overview | Guide |
|---|---|---|
| **Shmuelie.Zio.FileSystems** | `FlatFileSystem`, `ReadOnlyFlatFileSystem`, `AssemblyFileSystem`, and `SaveAsync`/`LoadAsync` zip archive extensions. | [File Systems Guide](articles/filesystems.md) |
| **Shmuelie.Zio.Glob** | `DirectoryInfo` and `FileInfo` globbing adapters plus `UPath`-friendly `MatcherExtensions`. | [Globbing Guide](articles/globbing.md) |
| **Shmuelie.Zio.Windows** | `ResourceFileSystem` exposing unmanaged Win32 PE resources over `ReadOnlyFlatFileSystem`. | [Windows Resources Guide](articles/windows.md) |

## Quick Links

- [Getting Started](articles/getting-started.md)
- [API Reference](api/index.md)
- [Changelog](../CHANGELOG.md)
- [GitHub Repository](https://github.com/shmuelie/Shmuelie.Zio)
