using System.Runtime.Versioning;
using BenchmarkDotNet.Attributes;
using Zio;

namespace Shmuelie.Zio.Windows.Benchmark;

[SupportedOSPlatform("windows5.1.2600")]
public class EnumResource
{
    private readonly string libraryPath = Path.Combine(Environment.SystemDirectory, "kernel32.dll");

    [Benchmark]
    public int EnumerateKernel32Resources()
    {
        using ResourceFileSystem fs = new(libraryPath);
        return fs.EnumerateFiles(UPath.Root, "*", SearchOption.AllDirectories).Count();
    }
}