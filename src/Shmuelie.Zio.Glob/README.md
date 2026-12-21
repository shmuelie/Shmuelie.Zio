# Shmuelie.Zio.Glob

Support for using [Microsoft.Extensions.FileSystemGlobbing](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing) with [Zio](https://www.nuget.org/packages/Zio) file systems.

## Included Types

- `DirectoryInfo` — `DirectoryInfoBase` adapter backed by a Zio `DirectoryEntry`.
- `FileInfo` — `FileInfoBase` adapter backed by a Zio `FileEntry`.
- `MatcherExtensions` — `UPath`-friendly `AddInclude`, `AddExclude`, `AddIncludePatterns`, `AddExcludePatterns`, `Execute`, and `GetResultsInFullPath` extension methods for `Matcher`.
