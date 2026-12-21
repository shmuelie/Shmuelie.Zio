# Shmuelie.Zio.FileSystems

Additional `IFileSystem` implementations and archive extension methods for [Zio](https://www.nuget.org/packages/Zio).

## Included Types

- `FlatFileSystem` — abstract base class for file systems backed by a flat sequence of file paths.
- `ReadOnlyFlatFileSystem` — abstract read-only `FlatFileSystem` base class.
- `AssemblyFileSystem` — exposes an assembly's managed embedded resources as a read-only `IFileSystem`.
- `FileSystemExtensions` — `SaveAsync` and `LoadAsync` extension methods for serializing and restoring an `IFileSystem` using a `ZipArchive`.

> **Note**: For reading or writing a `ZipArchive` directly as an `IFileSystem`, use `Zio`'s built-in `ZipArchiveFileSystem`.
