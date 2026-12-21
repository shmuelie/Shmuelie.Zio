using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Zio;
using Zio.FileSystems;

namespace Shmuelie.Zio.Glob.Tests;

public sealed class MatcherTests
{
    [Fact]
    public void MatchesTopLevelPattern()
    {
        using MemoryFileSystem fileSystem = CreateSampleFileSystem();

        Matcher matcher = new();
        matcher.AddInclude("*.txt");
        PatternMatchingResult result = matcher.Execute(fileSystem, UPath.Root);
        Assert.NotNull(result);
        Assert.True(result.HasMatches);
        FilePatternMatch[] files = result.Files.ToArray();
        Assert.Single(files);
        Assert.Equal("one.txt", files[0].Path);
        Assert.Equal(UPath.Root / "one.txt", matcher.GetResultsInFullPath(fileSystem, UPath.Root).First());
    }

    [Fact]
    public void MatchesRecursiveAndExcludedPatterns()
    {
        using MemoryFileSystem fileSystem = CreateSampleFileSystem();

        Matcher matcher = new();
        matcher.AddIncludePatterns([new UPath("**/*.txt"), new UPath("**/*.png")]);
        matcher.AddExclude(new UPath("dir/*.png"));
        matcher.AddExcludePatterns([new UPath("three.png")]);

        UPath[] results = matcher.GetResultsInFullPath(fileSystem, UPath.Root).OrderBy(p => p.FullName, StringComparer.Ordinal).ToArray();
        Assert.Equal([new UPath("/dir/two.txt"), new UPath("/one.txt")], results);
    }

    [Fact]
    public void ExecuteWithDirectoryEntryReturnsMatches()
    {
        using MemoryFileSystem fileSystem = CreateSampleFileSystem();

        Matcher matcher = new();
        matcher.AddInclude(new UPath("*.txt"));
        PatternMatchingResult result = matcher.Execute(fileSystem.GetDirectoryEntry("/dir"));

        Assert.True(result.HasMatches);
        Assert.Equal(["two.txt"], result.Files.Select(f => f.Path).ToArray());
    }

    [Fact]
    public void MissingRootOrPrefixDirectoryReturnsEmptyWithoutThrowing()
    {
        using MemoryFileSystem fileSystem = CreateSampleFileSystem();

        Matcher missingRootMatcher = new();
        missingRootMatcher.AddInclude("**/*.txt");
        PatternMatchingResult missingRootResult = missingRootMatcher.Execute(fileSystem, "/does-not-exist");
        Assert.False(missingRootResult.HasMatches);
        Assert.Empty(missingRootResult.Files);

        Matcher missingPrefixMatcher = new();
        missingPrefixMatcher.AddInclude("missing/*.txt");
        PatternMatchingResult missingPrefixResult = missingPrefixMatcher.Execute(fileSystem, UPath.Root);
        Assert.False(missingPrefixResult.HasMatches);
        Assert.Empty(missingPrefixResult.Files);
    }

    [Fact]
    public void ParentDirectoryTraversalGlobMatchesSiblingFiles()
    {
        using MemoryFileSystem fileSystem = new();
        fileSystem.CreateDirectory("/work/sub");
        fileSystem.CreateDirectory("/work/sibling");
        fileSystem.CreateFile("/work/sibling/found.txt").Dispose();
        fileSystem.CreateFile("/work/sub/local.txt").Dispose();

        Matcher matcher = new();
        matcher.AddInclude("../sibling/*.txt");

        UPath[] results = matcher.GetResultsInFullPath(fileSystem, "/work/sub").ToArray();
        Assert.Equal([new UPath("/work/sibling/found.txt")], results);
    }

    [Fact]
    public void DirectoryInfoRootParentAndDotDotReturnNull()
    {
        using MemoryFileSystem fileSystem = CreateSampleFileSystem();
        DirectoryInfo root = new(fileSystem.GetDirectoryEntry(UPath.Root));

        Assert.Null(root.ParentDirectory);
        Assert.Null(root.GetDirectory(".."));

        DirectoryInfo dir = new(fileSystem.GetDirectoryEntry("/dir"));
        Assert.NotNull(dir.ParentDirectory);
        Assert.Equal("/", dir.ParentDirectory.FullName);

        DirectoryInfoBase? parentViaDotDot = dir.GetDirectory("..");
        Assert.NotNull(parentViaDotDot);
        Assert.Equal("..", parentViaDotDot.Name);
        Assert.Equal("/", parentViaDotDot.FullName);

        FileInfo file = new(fileSystem.GetFileEntry("/dir/two.txt"));
        Assert.Equal("two.txt", file.Name);
        Assert.Equal("/dir/two.txt", file.FullName);
        Assert.NotNull(file.ParentDirectory);
        Assert.Equal("/dir", file.ParentDirectory.FullName);
    }

    [Fact]
    public void ValidatesArguments()
    {
        using MemoryFileSystem fileSystem = new();
        Matcher matcher = new();

        Assert.Throws<ArgumentNullException>(() => new DirectoryInfo(null!));
        Assert.Throws<ArgumentNullException>(() => new FileInfo(null!));
        Assert.Throws<ArgumentNullException>(() => ((Matcher)null!).GetResultsInFullPath(fileSystem, UPath.Root));
        Assert.Throws<ArgumentNullException>(() => matcher.GetResultsInFullPath(null!, UPath.Root));
        Assert.Throws<ArgumentNullException>(() => matcher.GetResultsInFullPath(fileSystem, default));
        Assert.Throws<ArgumentException>(() => matcher.GetResultsInFullPath(fileSystem, UPath.Empty));
        Assert.Throws<ArgumentException>(() => matcher.GetResultsInFullPath(fileSystem, "relative"));
        Assert.Throws<ArgumentNullException>(() => matcher.Execute(fileSystem, default));
        Assert.Throws<ArgumentNullException>(() => matcher.Execute((DirectoryEntry)null!));
        Assert.Throws<ArgumentNullException>(() => matcher.AddInclude((UPath)default));
        Assert.Throws<ArgumentException>(() => matcher.AddInclude(UPath.Empty));
        Assert.Throws<ArgumentNullException>(() => matcher.AddExclude((UPath)default));
        Assert.Throws<ArgumentException>(() => matcher.AddExclude(UPath.Empty));
        Assert.Throws<ArgumentNullException>(() => matcher.AddIncludePatterns((IEnumerable<UPath>)null!));
        Assert.Throws<ArgumentNullException>(() => matcher.AddExcludePatterns((IEnumerable<UPath>)null!));
        Assert.Throws<ArgumentNullException>(() => matcher.AddIncludePatterns([default]));
        Assert.Throws<ArgumentException>(() => matcher.AddExcludePatterns([UPath.Empty]));

        DirectoryInfo root = new(fileSystem.GetDirectoryEntry(UPath.Root));
        Assert.Throws<ArgumentNullException>(() => root.GetDirectory(null!));
        Assert.Throws<ArgumentNullException>(() => root.GetFile(null!));
    }

    private static MemoryFileSystem CreateSampleFileSystem()
    {
        MemoryFileSystem fileSystem = new();
        fileSystem.CreateFile("/one.txt").Dispose();
        fileSystem.CreateDirectory("/dir/");
        fileSystem.CreateFile("/dir/two.txt").Dispose();
        fileSystem.CreateFile("/three.png").Dispose();
        fileSystem.CreateFile("/dir/four.png").Dispose();
        return fileSystem;
    }
}