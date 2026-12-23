---
title: File Systems
description: Use FlatFileSystem, ReadOnlyFlatFileSystem, AssemblyFileSystem, and asynchronous zip archive helpers in Shmuelie.Zio.FileSystems.
---

# File Systems

`Shmuelie.Zio.FileSystems` provides reusable base classes for list-backed virtual file systems, an embedded-resource `IFileSystem`, and asynchronous zip archive helpers.

## `FlatFileSystem` and `ReadOnlyFlatFileSystem`

Many backing stores expose a flat list of file paths rather than a tree of directory objects. Inherit from <xref:Shmuelie.Zio.FileSystems.FlatFileSystem> (or <xref:Shmuelie.Zio.FileSystems.ReadOnlyFlatFileSystem> for read-only stores) and provide absolute paths through `Paths`:

- All intermediate ancestor directories are synthesized automatically (`DirectoryExists("/a")` returns `true` when `/a/b/c.txt` exists).
- `FileExists` and `DirectoryExists` use exact case-insensitive path comparisons without wildcard expansion.
- `EnumeratePaths` and `EnumerateItems` support both top-level and recursive searches.

## `AssemblyFileSystem`

<xref:Shmuelie.Zio.FileSystems.AssemblyFileSystem> wraps any `System.Reflection.Assembly` and exposes its managed manifest resources as a read-only `IFileSystem`:

```csharp
using Shmuelie.Zio.FileSystems;
using Zio;

using AssemblyFileSystem fs = new(typeof(Program).Assembly);
if (fs.FileExists("/assets/template.txt"))
{
    string template = fs.ReadAllText("/assets/template.txt");
}
```

## Saving and Loading Zip Archives

<xref:Shmuelie.Zio.FileSystems.FileSystemExtensions> provides `SaveAsync` and `LoadAsync` to serialize an entire `IFileSystem` into a zip archive and restore it later:

- Opens source files with `FileShare.Read` so concurrent readers are not blocked.
- Preserves empty directories and file `LastWriteTime` timestamps.
- Rejects archive entries containing `..` path-traversal segments in `LoadAsync`.

> **Tip**: If you want to mount a `ZipArchive` directly as an `IFileSystem` without extracting it, use Zio's built-in `ZipArchiveFileSystem`.
