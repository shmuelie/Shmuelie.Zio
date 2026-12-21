using Zio;

namespace Shmuelie.Zio.FileSystems.Tests;

public sealed class FlatFileSystemTests
{
    private static readonly UPath[] Paths = ["/a.txt", "/a/b.txt", "/a/c.text"];

    private sealed class TestFlatFS(IEnumerable<UPath> paths) : FlatFileSystem
    {
        protected override IEnumerable<UPath> Paths { get; } = paths;

        protected override UPath ConvertPathFromInternalImpl(string innerPath) => throw new NotImplementedException();
        protected override string ConvertPathToInternalImpl(UPath path) => throw new NotImplementedException();
        protected override void CopyFileImpl(UPath srcPath, UPath destPath, bool overwrite) => throw new NotImplementedException();
        protected override void CreateDirectoryImpl(UPath path) => throw new NotImplementedException();
        protected override void DeleteDirectoryImpl(UPath path, bool isRecursive) => throw new NotImplementedException();
        protected override void DeleteFileImpl(UPath path) => throw new NotImplementedException();
        protected override FileAttributes GetAttributesImpl(UPath path) => throw new NotImplementedException();
        protected override DateTime GetCreationTimeImpl(UPath path) => throw new NotImplementedException();
        protected override long GetFileLengthImpl(UPath path) => throw new NotImplementedException();
        protected override DateTime GetLastAccessTimeImpl(UPath path) => throw new NotImplementedException();
        protected override DateTime GetLastWriteTimeImpl(UPath path) => throw new NotImplementedException();
        protected override void MoveDirectoryImpl(UPath srcPath, UPath destPath) => throw new NotImplementedException();
        protected override void MoveFileImpl(UPath srcPath, UPath destPath) => throw new NotImplementedException();
        protected override Stream OpenFileImpl(UPath path, FileMode mode, FileAccess access, FileShare share) => throw new NotImplementedException();
        protected override void ReplaceFileImpl(UPath srcPath, UPath destPath, UPath destBackupPath, bool ignoreMetadataErrors) => throw new NotImplementedException();
        protected override void SetAttributesImpl(UPath path, FileAttributes attributes) => throw new NotImplementedException();
        protected override void SetCreationTimeImpl(UPath path, DateTime time) => throw new NotImplementedException();
        protected override void SetLastAccessTimeImpl(UPath path, DateTime time) => throw new NotImplementedException();
        protected override void SetLastWriteTimeImpl(UPath path, DateTime time) => throw new NotImplementedException();
        protected override IFileSystemWatcher WatchImpl(UPath path) => throw new NotImplementedException();
    }

    [Theory]
    [MemberData(nameof(TestData.DirectoryExistsTestData), MemberType = typeof(TestData))]
    public void DirectoryExistsTest(UPath testPath, bool expected)
    {
        using TestFlatFS fs = new(Paths);
        Assert.Equal(expected, fs.DirectoryExists(testPath));
    }

    [Fact]
    public void DirectoryExistsEmptyPathThrows()
    {
        using TestFlatFS fs = new(Paths);
        Assert.Throws<ArgumentException>(() => fs.DirectoryExists(UPath.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.FileExistsTestData), MemberType = typeof(TestData))]
    public void FileExistsTest(UPath testPath, bool expected)
    {
        using TestFlatFS fs = new(Paths);
        Assert.Equal(expected, fs.FileExists(testPath));
    }

    [Fact]
    public void FileExistsEmptyPathThrows()
    {
        using TestFlatFS fs = new(Paths);
        Assert.Throws<ArgumentException>(() => fs.FileExists(UPath.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.EnumeratePathsData), MemberType = typeof(TestData))]
    public void EnumeratePaths(UPath testPath, string searchPattern, SearchOption searchOption, SearchTarget searchTarget, int expectedCount)
    {
        using TestFlatFS fs = new(Paths);
        Assert.Equal(expectedCount, fs.EnumeratePaths(testPath, searchPattern, searchOption, searchTarget).Count());
    }

    [Fact]
    public void DeeplyNestedPathsExposeIntermediateAncestorDirectories()
    {
        using TestFlatFS fs = new(["/a/b/c.txt"]);

        Assert.True(fs.DirectoryExists("/a"));
        Assert.True(fs.DirectoryExists("/a/b"));
        Assert.True(fs.FileExists("/a/b/c.txt"));
        Assert.Equal([new UPath("/a")], fs.EnumerateDirectories(UPath.Root).ToArray());
        Assert.Equal([new UPath("/a"), new UPath("/a/b")], fs.EnumerateDirectories(UPath.Root, "*", SearchOption.AllDirectories).ToArray());
    }

    [Fact]
    public void FileAndDirectoryExistsDoNotTreatNamesAsWildcards()
    {
        using TestFlatFS fs = new(Paths);

        Assert.False(fs.FileExists("/a/*.txt"));
        Assert.False(fs.FileExists("/*.txt"));
        Assert.False(fs.FileExists(UPath.Root));
        Assert.False(fs.DirectoryExists("/a*"));
        Assert.False(fs.DirectoryExists("/*"));
    }

    [Fact]
    public void EnumerateItemsWithNullPredicateReturnsBothFilesAndDirectories()
    {
        using TestFlatFS fs = new(["/a/b/c.txt", "/root.txt"]);

        FileSystemItem[] topItems = fs.EnumerateItems(UPath.Root, SearchOption.TopDirectoryOnly).ToArray();
        Assert.Contains(topItems, item => !item.IsDirectory && item.AbsolutePath == "/root.txt");
        Assert.Contains(topItems, item => item.IsDirectory && item.AbsolutePath == "/a");
        Assert.Equal(2, topItems.Length);

        FileSystemItem[] allItems = fs.EnumerateItems(UPath.Root, SearchOption.AllDirectories).ToArray();
        Assert.Contains(allItems, item => !item.IsDirectory && item.AbsolutePath == "/root.txt");
        Assert.Contains(allItems, item => !item.IsDirectory && item.AbsolutePath == "/a/b/c.txt");
        Assert.Contains(allItems, item => item.IsDirectory && item.AbsolutePath == "/a");
        Assert.Contains(allItems, item => item.IsDirectory && item.AbsolutePath == "/a/b");
        Assert.Equal(4, allItems.Length);
    }

    [Fact]
    public void EnumerateMissingDirectoryThrowsDirectoryNotFoundException()
    {
        using TestFlatFS fs = new(Paths);

        Assert.Throws<DirectoryNotFoundException>(() => fs.EnumeratePaths("/missing", "*", SearchOption.TopDirectoryOnly, SearchTarget.Both));
        Assert.Throws<DirectoryNotFoundException>(() => fs.EnumerateItems("/missing", SearchOption.TopDirectoryOnly));
    }

    [Fact]
    public void EnumeratePathsSupportsSearchTargetsPrefixPatternsAndCaseInsensitivity()
    {
        using TestFlatFS fs = new(["/a.txt", "/a/b.txt", "/a/c.text"]);

        Assert.Equal([new UPath("/a")], fs.EnumeratePaths(UPath.Root, "*", SearchOption.TopDirectoryOnly, SearchTarget.Directory).ToArray());
        Assert.Equal([new UPath("/a"), new UPath("/a.txt")], fs.EnumeratePaths(UPath.Root, "*", SearchOption.TopDirectoryOnly, SearchTarget.Both).ToArray());
        Assert.Equal([new UPath("/a/b.txt")], fs.EnumeratePaths(UPath.Root, "a/*.txt", SearchOption.TopDirectoryOnly, SearchTarget.File).ToArray());
        Assert.Equal([new UPath("/a/b.txt")], fs.EnumeratePaths("/A", "*.txt", SearchOption.TopDirectoryOnly, SearchTarget.File).ToArray());
        Assert.Throws<ArgumentNullException>(() => fs.EnumeratePaths(UPath.Root, null!, SearchOption.TopDirectoryOnly, SearchTarget.Both));
        Assert.Throws<NotSupportedException>(() => fs.CreateSymbolicLink("/link", "/a.txt"));
        Assert.False(fs.TryResolveLinkTarget("/a.txt", out UPath resolved));
        Assert.True(resolved.IsNull);
    }
}