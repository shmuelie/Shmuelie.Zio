---
title: Globbing
description: Evaluate Microsoft.Extensions.FileSystemGlobbing patterns against any Zio IFileSystem with Shmuelie.Zio.Glob.
---

# Globbing

`Shmuelie.Zio.Glob` bridges [Microsoft.Extensions.FileSystemGlobbing](https://www.nuget.org/packages/Microsoft.Extensions.FileSystemGlobbing) with any Zio `IFileSystem`.

## Using `MatcherExtensions`

<xref:Shmuelie.Zio.Glob.MatcherExtensions> adds `UPath`-aware extension methods to `Matcher`:

- `AddInclude(UPath)` / `AddIncludePatterns(IEnumerable<UPath>)`
- `AddExclude(UPath)` / `AddExcludePatterns(IEnumerable<UPath>)`
- `Execute(IFileSystem, UPath)` / `Execute(DirectoryEntry)`
- `GetResultsInFullPath(IFileSystem, UPath)`

```csharp
using Microsoft.Extensions.FileSystemGlobbing;
using Shmuelie.Zio.Glob;
using Zio;

Matcher matcher = new();
matcher
    .AddIncludePatterns([new UPath("**/*.cs"), new UPath("**/*.md")])
    .AddExclude(new UPath("obj/**"));

foreach (UPath path in matcher.GetResultsInFullPath(fileSystem, UPath.Root))
{
    Console.WriteLine(path);
}
```

## Adapter Behavior

<xref:Shmuelie.Zio.Glob.DirectoryInfo> and <xref:Shmuelie.Zio.Glob.FileInfo> match `DirectoryInfoWrapper` semantics:

- `ParentDirectory` returns `null` at `UPath.Root`.
- Enumerating a non-existent directory or prefix yields no matches instead of throwing `DirectoryNotFoundException`.
- `GetDirectory("..")` preserves `Name == ".."` so `../` parent-traversal glob patterns resolve accurately.
