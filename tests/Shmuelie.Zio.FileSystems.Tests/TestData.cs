using Zio;

namespace Shmuelie.Zio.FileSystems.Tests;

public static class TestData
{
    public static TheoryData<UPath, bool> DirectoryExistsTestData() =>
        new()
        {
            { new UPath("/a"), true },
            { new UPath("/b"), false },
            { new UPath("/a/b"), false },
            { new UPath("/a/b.txt"), false },
            { UPath.Root, true },
            { default, false },
        };

    public static TheoryData<UPath, bool> FileExistsTestData() =>
        new()
        {
            { new UPath("/a"), false },
            { new UPath("/b"), false },
            { new UPath("/a/c.text"), true },
            { new UPath("/a/b.txt"), true },
            { default, false },
        };

    public static TheoryData<UPath, string, SearchOption, SearchTarget, int> EnumeratePathsData() =>
        new()
        {
            { UPath.Root, "*.txt", SearchOption.AllDirectories, SearchTarget.File, 2 },
            { UPath.Root, "*.txt", SearchOption.TopDirectoryOnly, SearchTarget.File, 1 },
        };
}