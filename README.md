# Shmuelie.Zio

[![CI](https://github.com/shmuelie/Shmuelie.Zio/actions/workflows/ci.yml/badge.svg)](https://github.com/shmuelie/Shmuelie.Zio/actions/workflows/ci.yml)
[![Docs](https://github.com/shmuelie/Shmuelie.Zio/actions/workflows/pages.yml/badge.svg)](https://shmuelie.github.io/Shmuelie.Zio/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Trim-safe, NativeAOT-compatible .NET 10 extensions, custom `IFileSystem` implementations, and [Microsoft.Extensions.FileSystemGlobbing][FileSystemGlobbing] integration for [Zio][Zio].

## Packages

| Package | Description | Target Framework |
|---|---|---|
| [`Shmuelie.Zio.FileSystems`](src/Shmuelie.Zio.FileSystems/README.md) | `FlatFileSystem`, `ReadOnlyFlatFileSystem`, `AssemblyFileSystem`, and `SaveAsync`/`LoadAsync` zip archive extensions. | `net10.0` |
| [`Shmuelie.Zio.Glob`](src/Shmuelie.Zio.Glob/README.md) | `Microsoft.Extensions.FileSystemGlobbing` adapters (`DirectoryInfo`, `FileInfo`) and `UPath`-aware `MatcherExtensions`. | `net10.0` |
| [`Shmuelie.Zio.Windows`](src/Shmuelie.Zio.Windows/README.md) | Windows-specific `IFileSystem` implementations, including `ResourceFileSystem` for unmanaged Win32 PE resources. | `net10.0` (Windows) |

## Installation

```bash
dotnet add package Shmuelie.Zio.FileSystems
dotnet add package Shmuelie.Zio.Glob
dotnet add package Shmuelie.Zio.Windows
```

## Quick Start

### Expose Embedded Assembly Resources (`Shmuelie.Zio.FileSystems`)

```csharp
using Shmuelie.Zio.FileSystems;
using Zio;

using AssemblyFileSystem fs = new(typeof(Program).Assembly);
string text = fs.ReadAllText("/sample.txt");
```

### Save and Restore Any `IFileSystem` as a Zip Archive (`Shmuelie.Zio.FileSystems`)

```csharp
using System.IO.Compression;
using Shmuelie.Zio.FileSystems;
using Zio.FileSystems;

using MemoryFileSystem source = new();
using MemoryFileSystem storage = new();
using MemoryFileSystem target = new();

source.WriteAllText("/notes/hello.txt", "Hello Zio!");
await source.SaveAsync(storage, "/backup.zip");

using Stream stream = storage.OpenFile("/backup.zip", FileMode.Open, FileAccess.Read);
using ZipArchive zip = new(stream, ZipArchiveMode.Read);
await target.LoadAsync(zip);
```

### Glob Any `IFileSystem` (`Shmuelie.Zio.Glob`)

```csharp
using Microsoft.Extensions.FileSystemGlobbing;
using Shmuelie.Zio.Glob;
using Zio;

Matcher matcher = new();
matcher.AddInclude(new UPath("**/*.txt"));
matcher.AddExclude(new UPath("temp/**"));

foreach (UPath match in matcher.GetResultsInFullPath(fileSystem, UPath.Root))
{
    Console.WriteLine(match);
}
```

### Browse Win32 PE Resources on Windows (`Shmuelie.Zio.Windows`)

```csharp
using Shmuelie.Zio.Windows;
using Zio;

using ResourceFileSystem resources = new(Path.Combine(Environment.SystemDirectory, "kernel32.dll"));
foreach (UPath path in resources.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories))
{
    Console.WriteLine($"{path} ({resources.GetFileLength(path)} bytes)");
}
```

## Documentation & Community

- [Documentation & API Reference](https://shmuelie.github.io/Shmuelie.Zio/)
- [Changelog](CHANGELOG.md)
- [Contributing Guide](CONTRIBUTING.md)
- [Security Policy](SECURITY.md)
- [License (MIT)](LICENSE)

[FileSystemGlobbing]: https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing
[Zio]: https://www.nuget.org/packages/Zio