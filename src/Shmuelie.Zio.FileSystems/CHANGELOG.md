# Changelog

All notable changes to `Shmuelie.Zio.FileSystems` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.1] - 2026-12-21

### Changed

- Refreshed NuGet package icon to the unified `Shmuelie.Zio` visual style.

## [1.0.0] - 2026-12-21

### Added

- `FlatFileSystem`
- `ReadOnlyFlatFileSystem`
- `AssemblyFileSystem`
- `FileSystemExtensions` (`SaveAsync` / `LoadAsync`)

### Removed

- Retired `CompressedFileSystem` in favor of `Zio`'s built-in `ZipArchiveFileSystem`.

[Unreleased]: https://github.com/shmuelie/Shmuelie.Zio/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/shmuelie/Shmuelie.Zio/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/shmuelie/Shmuelie.Zio/releases/tag/v1.0.0
