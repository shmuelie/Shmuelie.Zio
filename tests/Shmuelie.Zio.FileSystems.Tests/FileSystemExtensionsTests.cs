using System.IO.Compression;
using Zio;
using Zio.FileSystems;

namespace Shmuelie.Zio.FileSystems.Tests;

public sealed class FileSystemExtensionsTests
{
    [Fact]
    public async Task SaveAndLoadRoundTripPreservesFilesEmptyDirectoriesAndTimestamps()
    {
        using MemoryFileSystem source = new();
        using MemoryFileSystem archiveFs = new();
        using MemoryFileSystem restored = new();

        DateTime timestamp = new(2025, 6, 15, 12, 30, 0, DateTimeKind.Utc);
        source.CreateDirectory("/empty/nested");
        source.CreateDirectory("/docs");
        source.WriteAllText("/root.txt", "root content");
        source.WriteAllText("/docs/guide.txt", "guide content");
        source.SetLastWriteTime("/docs/guide.txt", timestamp);

        await source.SaveAsync(archiveFs, "/backup.zip", TestContext.Current.CancellationToken);

        Assert.True(archiveFs.FileExists("/backup.zip"));

        using Stream zipStream = archiveFs.OpenFile("/backup.zip", FileMode.Open, FileAccess.Read);
        using ZipArchive zip = new(zipStream, ZipArchiveMode.Read);
        await restored.LoadAsync(zip, TestContext.Current.CancellationToken);

        Assert.True(restored.DirectoryExists("/empty/nested"));
        Assert.Equal("root content", restored.ReadAllText("/root.txt"));
        Assert.Equal("guide content", restored.ReadAllText("/docs/guide.txt"));
        Assert.Equal(timestamp, restored.GetLastWriteTime("/docs/guide.txt").ToUniversalTime());
    }

    [Fact]
    public async Task SaveAsyncAllowsConcurrentReaderOnSourceFiles()
    {
        using MemoryFileSystem source = new();
        using MemoryFileSystem archiveFs = new();

        source.WriteAllText("/shared.txt", "shared data");
        using Stream reader = source.OpenFile("/shared.txt", FileMode.Open, FileAccess.Read, FileShare.Read);

        await source.SaveAsync(archiveFs, "/out.zip", TestContext.Current.CancellationToken);
        Assert.True(archiveFs.FileExists("/out.zip"));
    }

    [Fact]
    public async Task SaveAsyncValidatesArguments()
    {
        using MemoryFileSystem fs = new();

        await Assert.ThrowsAsync<ArgumentNullException>(() => ((IFileSystem)null!).SaveAsync(fs, "/a.zip", TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => fs.SaveAsync(null!, "/a.zip", TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => fs.SaveAsync(fs, default, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => fs.SaveAsync(fs, UPath.Empty, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => fs.SaveAsync(fs, "relative.zip", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoadAsyncRejectsPathTraversalEntries()
    {
        using MemoryStream ms = new();
        using (ZipArchive writer = new(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry badEntry = writer.CreateEntry("../escape.txt");
            using StreamWriter sw = new(badEntry.Open());
            await sw.WriteAsync("bad");
        }

        ms.Position = 0;
        using ZipArchive reader = new(ms, ZipArchiveMode.Read);
        using MemoryFileSystem dest = new();

        await Assert.ThrowsAsync<InvalidDataException>(() => dest.LoadAsync(reader, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LoadAsyncRespectsOverwriteFlag()
    {
        using MemoryFileSystem source = new();
        using MemoryFileSystem archiveFs = new();
        using MemoryFileSystem dest = new();

        source.WriteAllText("/file.txt", "new");
        await source.SaveAsync(archiveFs, "/archive.zip", TestContext.Current.CancellationToken);

        dest.WriteAllText("/file.txt", "old");

        using (Stream s1 = archiveFs.OpenFile("/archive.zip", FileMode.Open, FileAccess.Read))
        using (ZipArchive z1 = new(s1, ZipArchiveMode.Read))
        {
            await Assert.ThrowsAsync<IOException>(() => dest.LoadAsync(z1, overwrite: false, TestContext.Current.CancellationToken));
        }

        using (Stream s2 = archiveFs.OpenFile("/archive.zip", FileMode.Open, FileAccess.Read))
        using (ZipArchive z2 = new(s2, ZipArchiveMode.Read))
        {
            await dest.LoadAsync(z2, overwrite: true, TestContext.Current.CancellationToken);
        }

        Assert.Equal("new", dest.ReadAllText("/file.txt"));
    }

    [Fact]
    public async Task SaveAsyncRespectsOverwriteAndCancellationAndLoadAsyncValidatesNullArgs()
    {
        using MemoryFileSystem source = new();
        using MemoryFileSystem archiveFs = new();
        source.WriteAllText("/item.txt", "data");

        await source.SaveAsync(archiveFs, "/out.zip", TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<IOException>(() => source.SaveAsync(archiveFs, "/out.zip", overwrite: false, TestContext.Current.CancellationToken));
        await source.SaveAsync(archiveFs, "/out.zip", overwrite: true, TestContext.Current.CancellationToken);

        using CancellationTokenSource cts = new();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(() => source.SaveAsync(archiveFs, "/cancel.zip", overwrite: true, cts.Token));

        await Assert.ThrowsAsync<ArgumentNullException>(() => ((IFileSystem)null!).LoadAsync(null!, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentNullException>(() => source.LoadAsync(null!, TestContext.Current.CancellationToken));
    }
}