using System.IO.Compression;
using Microsoft.Extensions.FileSystemGlobbing;
using Shmuelie.Zio.FileSystems;
using Shmuelie.Zio.Glob;
using Shmuelie.Zio.Windows;
using Zio;
using Zio.FileSystems;

// 1. Exercise Shmuelie.Zio.FileSystems (AssemblyFileSystem + FileSystemExtensions)
using AssemblyFileSystem assemblyFs = new(typeof(Program).Assembly);
if (!assemblyFs.DirectoryExists("/smoke") || assemblyFs.ReadAllText("/smoke/hello.txt") != "smoke-ok")
{
    throw new InvalidOperationException("AssemblyFileSystem smoke check failed.");
}

using MemoryFileSystem archiveFs = new();
using MemoryFileSystem restoredFs = new();
await assemblyFs.SaveAsync(archiveFs, "/bundle.zip");

using (Stream zipStream = archiveFs.OpenFile("/bundle.zip", FileMode.Open, FileAccess.Read))
using (ZipArchive zip = new(zipStream, ZipArchiveMode.Read))
{
    await restoredFs.LoadAsync(zip);
}

if (restoredFs.ReadAllText("/smoke/hello.txt") != "smoke-ok")
{
    throw new InvalidOperationException("FileSystemExtensions SaveAsync/LoadAsync smoke check failed.");
}

// 2. Exercise Shmuelie.Zio.Glob
Matcher matcher = new();
matcher.AddInclude(new UPath("**/*.txt"));
UPath[] matches = matcher.GetResultsInFullPath(restoredFs, UPath.Root).ToArray();
if (matches.Length != 1 || matches[0] != "/smoke/hello.txt")
{
    throw new InvalidOperationException("Shmuelie.Zio.Glob smoke check failed.");
}

// 3. Exercise Shmuelie.Zio.Windows on Windows
if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
{
    string kernel32 = Path.Combine(Environment.SystemDirectory, "kernel32.dll");
    using ResourceFileSystem resourceFs = new(kernel32);
    if (!resourceFs.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories).Any())
    {
        throw new InvalidOperationException("Shmuelie.Zio.Windows smoke check failed.");
    }
}

Console.WriteLine("Shmuelie.Zio consumer smoke test passed.");