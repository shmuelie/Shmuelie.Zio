using System.IO.Compression;
using Zio;

namespace Shmuelie.Zio.FileSystems.Tests;

public sealed class CompressedFileSystemTests : IDisposable
{
    private static readonly string ArchivePath = Path.Combine(
        Path.GetDirectoryName(typeof(CompressedFileSystemTests).Assembly.Location)!,
        "TestArchive.zip");

    private readonly string archiveTempPath;
    private readonly IFileSystem fileSystem;

    public CompressedFileSystemTests()
    {
        archiveTempPath = Path.Combine(Path.GetTempPath(), $"TestArchive.{Guid.NewGuid():N}.zip");
        File.Copy(ArchivePath, archiveTempPath, true);
        fileSystem = new CompressedFileSystem(ZipFile.Open(archiveTempPath, ZipArchiveMode.Update));
    }

    public void Dispose()
    {
        fileSystem.Dispose();
        if (File.Exists(archiveTempPath))
        {
            File.Delete(archiveTempPath);
        }
    }

    [Theory]
    [MemberData(nameof(TestData.DirectoryExistsTestData), MemberType = typeof(TestData))]
    public void DirectoryExistsTest(UPath testPath, bool expected)
    {
        Assert.Equal(expected, fileSystem.DirectoryExists(testPath));
    }

    [Fact]
    public void DirectoryExistsEmptyPathThrows()
    {
        Assert.Throws<ArgumentException>(() => fileSystem.DirectoryExists(UPath.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.FileExistsTestData), MemberType = typeof(TestData))]
    public void FileExistsTest(UPath testPath, bool expected)
    {
        Assert.Equal(expected, fileSystem.FileExists(testPath));
    }

    [Fact]
    public void FileExistsEmptyPathThrows()
    {
        Assert.Throws<ArgumentException>(() => fileSystem.FileExists(UPath.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.EnumeratePathsData), MemberType = typeof(TestData))]
    public void EnumeratePaths(UPath testPath, string searchPattern, SearchOption searchOption, SearchTarget searchTarget, int expectedCount)
    {
        Assert.Equal(expectedCount, fileSystem.EnumeratePaths(testPath, searchPattern, searchOption, searchTarget).Count());
    }

    [Fact]
    public void DeleteFile()
    {
        fileSystem.DeleteFile(UPath.Root / "a.txt");
        Assert.False(fileSystem.FileExists(UPath.Root / "a.txt"));
    }
}