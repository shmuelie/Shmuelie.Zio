using Zio;
using Zio.FileSystems;

namespace Shmuelie.Zio.FileSystems.Tests;

public sealed class AssemblyFileSystemTests
{
    [Fact]
    public void ConstructorNullAssemblyThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new AssemblyFileSystem(null!));
    }

    [Fact]
    public void ExposesEmbeddedResourcesAsAbsolutePaths()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);

        Assert.True(fs.FileExists("/sample.txt"));
        Assert.True(fs.FileExists("/SAMPLE.TXT"));
        Assert.True(fs.DirectoryExists("/nested"));
        Assert.True(fs.DirectoryExists("/nested/dir"));
        Assert.True(fs.FileExists("/nested/dir/file.txt"));
        Assert.False(fs.FileExists("/does-not-exist.txt"));
    }

    [Fact]
    public void OpenFileAndGetFileLengthReadEmbeddedResource()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);

        Assert.Equal("Hello from sample resource!", fs.ReadAllText("/sample.txt"));
        Assert.Equal("Hello from sample resource!", fs.ReadAllText("/SAMPLE.TXT"));
        Assert.Equal("Hello from sample resource!".Length, fs.GetFileLength("/sample.txt"));
        Assert.Equal("Nested resource content.", fs.ReadAllText("/nested/dir/file.txt"));
    }

    [Fact]
    public void OpenMissingFileThrowsFileNotFoundException()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);

        Assert.Throws<FileNotFoundException>(() => fs.OpenFile("/missing.txt", FileMode.Open, FileAccess.Read));
        Assert.Throws<FileNotFoundException>(() => fs.GetFileLength("/missing.txt"));
    }

    [Fact]
    public void ReadOnlyOperationsThrowAndAttributesReflectReadOnly()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);

        Assert.Equal(FileAttributes.ReadOnly, fs.GetAttributes("/sample.txt"));
        Assert.Equal(FileAttributes.Directory | FileAttributes.ReadOnly, fs.GetAttributes("/nested"));
        Assert.Throws<FileNotFoundException>(() => fs.GetAttributes("/missing.txt"));
        Assert.False(fs.CanWatch(UPath.Root));
        Assert.Throws<NotSupportedException>(() => fs.Watch(UPath.Root));
        Assert.Throws<IOException>(() => fs.CreateDirectory("/newdir"));
        Assert.Throws<IOException>(() => fs.DeleteFile("/sample.txt"));
        Assert.Throws<IOException>(() => fs.OpenFile("/sample.txt", FileMode.Create, FileAccess.Write));
        Assert.Throws<IOException>(() => fs.OpenFile("/sample.txt", FileMode.Open, FileAccess.ReadWrite));
    }

    [Fact]
    public void ConvertPathRoundTripsInternalResourceNames()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);

        UPath path = fs.ConvertPathFromInternal("nested/dir/file.txt");
        Assert.Equal(new UPath("/nested/dir/file.txt"), path);
        Assert.Equal("nested/dir/file.txt", fs.ConvertPathToInternal(path));
    }

    [Fact]
    public void AllReadOnlyMutationsThrowAndTimestampsReturnDefault()
    {
        using AssemblyFileSystem fs = new(typeof(AssemblyFileSystemTests).Assembly);
        DateTime now = DateTime.UtcNow;

        Assert.Throws<IOException>(() => fs.MoveDirectory("/nested", "/moved"));
        Assert.Throws<IOException>(() => fs.DeleteDirectory("/nested", isRecursive: true));
        Assert.Throws<IOException>(() => fs.CopyFile("/sample.txt", "/copy.txt", overwrite: true));
        Assert.Throws<IOException>(() => fs.ReplaceFile("/sample.txt", "/nested/dir/file.txt", "/backup.txt", ignoreMetadataErrors: true));
        Assert.Throws<IOException>(() => fs.MoveFile("/sample.txt", "/moved.txt"));
        Assert.Throws<IOException>(() => fs.SetAttributes("/sample.txt", FileAttributes.Normal));
        Assert.Throws<IOException>(() => fs.SetCreationTime("/sample.txt", now));
        Assert.Throws<IOException>(() => fs.SetLastAccessTime("/sample.txt", now));
        Assert.Throws<IOException>(() => fs.SetLastWriteTime("/sample.txt", now));
        Assert.Throws<IOException>(() => fs.CreateSymbolicLink("/link.txt", "/sample.txt"));

        Assert.Equal(FileSystem.DefaultFileTime, fs.GetCreationTime("/sample.txt"));
        Assert.Equal(FileSystem.DefaultFileTime, fs.GetLastAccessTime("/sample.txt"));
        Assert.Equal(FileSystem.DefaultFileTime, fs.GetLastWriteTime("/sample.txt"));
    }
}