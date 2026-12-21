using System.Runtime.Versioning;
using BenchmarkDotNet.Running;

namespace Shmuelie.Zio.Windows.Benchmark;

[SupportedOSPlatform("windows5.1.2600")]
public static class Program
{
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}