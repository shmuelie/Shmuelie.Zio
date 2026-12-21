using Microsoft.Extensions.FileSystemGlobbing;
using Zio;
using Zio.FileSystems;

namespace Shmuelie.Zio.Glob.Tests;

public sealed class MatcherTests
{
    [Fact]
    public void Test()
    {
        using MemoryFileSystem fileSystem = new();
        fileSystem.CreateFile("/one.txt").Dispose();
        fileSystem.CreateDirectory("/dir/");
        fileSystem.CreateFile("/dir/two.txt").Dispose();
        fileSystem.CreateFile("/three.png").Dispose();
        fileSystem.CreateFile("/dir/four.png").Dispose();

        Matcher matcher = new();
        matcher.AddInclude("*.txt");
        PatternMatchingResult result = matcher.Execute(new DirectoryInfo(fileSystem.GetDirectoryEntry(UPath.Root)));
        Assert.NotNull(result);
        Assert.True(result.HasMatches);
        FilePatternMatch[] files = result.Files.ToArray();
        Assert.Single(files);
        Assert.Equal("one.txt", files[0].Path);
        Assert.Equal(UPath.Root / "one.txt", matcher.GetResultsInFullPath(fileSystem, UPath.Root).First());
    }
}