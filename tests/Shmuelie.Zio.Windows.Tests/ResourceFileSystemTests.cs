using System.Runtime.Versioning;
using Zio;

namespace Shmuelie.Zio.Windows.Tests;

public sealed class ResourceFileSystemTests
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact]
    [SupportedOSPlatform("windows5.1.2600")]
    public void ConstructorValidatesPath()
    {
        Assert.Throws<ArgumentException>(() => new ResourceFileSystem(null!));
        Assert.Throws<ArgumentException>(() => new ResourceFileSystem(string.Empty));
        Assert.Throws<ArgumentException>(() => new ResourceFileSystem("   "));
        Assert.Throws<ArgumentException>(() => new ResourceFileSystem(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.dll")));
    }

    [Fact(Skip = "Windows-only Win32 PE resource test.", SkipUnless = nameof(IsWindows))]
    [SupportedOSPlatform("windows5.1.2600")]
    public void EnumeratesAndReadsResourcesFromSystemLibrary()
    {
        string kernel32Path = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
        using ResourceFileSystem fs = new(kernel32Path);

        UPath[] files = fs.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories).ToArray();
        Assert.NotEmpty(files);

        UPath sample = files[0];
        Assert.True(fs.FileExists(sample));
        Assert.True(fs.DirectoryExists(sample.GetDirectory()));
        Assert.Equal(FileAttributes.ReadOnly, fs.GetAttributes(sample));
        Assert.Equal(FileAttributes.Directory | FileAttributes.ReadOnly, fs.GetAttributes(sample.GetDirectory()));

        long expectedLength = fs.GetFileLength(sample);
        using Stream stream = fs.OpenFile(sample, FileMode.Open, FileAccess.Read);
        Assert.Equal(expectedLength, stream.Length);
        byte[] buffer = new byte[expectedLength];
        int bytesRead = stream.Read(buffer, 0, buffer.Length);
        Assert.Equal(expectedLength, bytesRead);
    }

    [Fact(Skip = "Windows-only Win32 PE resource test.", SkipUnless = nameof(IsWindows))]
    [SupportedOSPlatform("windows5.1.2600")]
    public void OpenStreamRemainsReadableAfterFileSystemDisposed()
    {
        string kernel32Path = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
        Stream stream;
        long expectedLength;
        using (ResourceFileSystem fs = new(kernel32Path))
        {
            UPath sample = fs.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories).First(p => fs.GetFileLength(p) > 0);
            expectedLength = fs.GetFileLength(sample);
            stream = fs.OpenFile(sample, FileMode.Open, FileAccess.Read);
        }

        using (stream)
        {
            byte[] buffer = new byte[expectedLength];
            Assert.Equal(expectedLength, stream.Read(buffer, 0, buffer.Length));
        }
    }

    [Fact(Skip = "Windows-only Win32 PE resource test.", SkipUnless = nameof(IsWindows))]
    [SupportedOSPlatform("windows5.1.2600")]
    public void ReadOnlyAndMissingResourceBehavior()
    {
        string kernel32Path = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
        using ResourceFileSystem fs = new(kernel32Path);

        Assert.False(fs.CanWatch(UPath.Root));
        Assert.Throws<NotSupportedException>(() => fs.Watch(UPath.Root));
        Assert.Throws<IOException>(() => fs.CreateDirectory("/newdir"));
        Assert.Throws<IOException>(() => fs.OpenFile("/any.res", FileMode.Create, FileAccess.Write));
        Assert.Throws<FileNotFoundException>(() => fs.OpenFile("/missing/file.res", FileMode.Open, FileAccess.Read));
        Assert.Throws<FileNotFoundException>(() => fs.GetFileLength("/missing/file.res"));

        UPath internalRoundTrip = fs.ConvertPathFromInternal("English/1.16");
        Assert.Equal(new UPath("/English/1.16"), internalRoundTrip);
        Assert.Equal("English/1.16", fs.ConvertPathToInternal(internalRoundTrip));
    }
}