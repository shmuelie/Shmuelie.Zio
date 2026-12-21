# Shmuelie.Zio.Windows

Windows-specific `IFileSystem` implementations for [Zio](https://www.nuget.org/packages/Zio).

## Included Types

- `ResourceFileSystem` — exposes unmanaged Win32 resources inside a PE binary (DLL/EXE) as a read-only `IFileSystem`.
