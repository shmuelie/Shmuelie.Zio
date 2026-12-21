# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.1] - 2026-12-21

### Changed

- `Shmuelie.Zio.Glob`:
  - Updated `Microsoft.Extensions.FileSystemGlobbing` dependency from `10.0.2` to `11.0.1`.
- `Shmuelie.Zio.Windows`:
  - Updated `Microsoft.Windows.CsWin32` source generator from `0.3.371` to `0.3.382`.
- Refreshed NuGet package icons for `Shmuelie.Zio.FileSystems`, `Shmuelie.Zio.Glob`, and `Shmuelie.Zio.Windows` and updated repository/documentation brand assets (logo, multi-size favicon, and Open Graph social preview card).

## [1.0.0] - 2026-12-21

### Added

- `Shmuelie.Zio.FileSystems`:
  - `FlatFileSystem` with full ancestor directory discovery, exact existence checks, and `EnumerateItemsImpl`.
  - `ReadOnlyFlatFileSystem` base class for read-only flat file systems.
  - `AssemblyFileSystem` exposing managed embedded assembly resources as absolute `UPath`s.
  - `FileSystemExtensions.SaveAsync` and `LoadAsync` preserving empty directories and timestamps with zip-slip path validation.
- `Shmuelie.Zio.Glob`:
  - `DirectoryInfo` and `FileInfo` adapters for `Microsoft.Extensions.FileSystemGlobbing` supporting root `ParentDirectory`, non-existent directories, and `../` parent traversal.
  - `MatcherExtensions` with `AddInclude`, `AddExclude`, `AddIncludePatterns`, `AddExcludePatterns`, `Execute`, and `GetResultsInFullPath`.
- `Shmuelie.Zio.Windows`:
  - `ResourceFileSystem` exposing unmanaged Win32 PE resources over `ReadOnlyFlatFileSystem` using trim-safe, NativeAOT-compatible CsWin32 interop.
- Trim-safe, NativeAOT-compatible `.NET 10` libraries, Public API tracking (`PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt`), SDK package validation, automated package + NativeAOT consumer smoke tests, GitHub Actions CI/release/Docs workflows, and DocFX documentation site.

### Removed

- Retired `CompressedFileSystem` in favor of `Zio`'s built-in `ZipArchiveFileSystem`.

[Unreleased]: https://github.com/shmuelie/Shmuelie.Zio/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/shmuelie/Shmuelie.Zio/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/shmuelie/Shmuelie.Zio/releases/tag/v1.0.0
