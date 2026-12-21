using System.Reflection;
using Zio;

namespace Shmuelie.Zio.FileSystems;

/// <summary>
///     Present an assembly's resources as a file system.
/// </summary>
/// <remarks><para>Exposes Managed Resources only.</para></remarks>
/// <seealso cref="ReadOnlyFlatFileSystem" />
[CLSCompliant(false)]
public class AssemblyFileSystem : ReadOnlyFlatFileSystem
{
    private readonly Assembly assembly;
    private readonly Dictionary<string, string> resources;
    private readonly UPath[] paths;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AssemblyFileSystem"/> class.
    /// </summary>
    /// <param name="assembly">The assembly to access resources of.</param>
    /// <exception cref="ArgumentNullException"><paramref name="assembly"/> is <see langword="null" />.</exception>
    public AssemblyFileSystem(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        this.assembly = assembly;
        Name = assembly.FullName;
        string[] resourceNames = assembly.GetManifestResourceNames();
        resources = new Dictionary<string, string>(resourceNames.Length, StringComparer.OrdinalIgnoreCase);
        List<UPath> resourcePaths = new(resourceNames.Length);
        foreach (string resourceName in resourceNames)
        {
            UPath resourcePath = UPath.Root / resourceName;
            if (resources.TryAdd(resourcePath.FullName, resourceName))
            {
                resourcePaths.Add(resourcePath);
            }
        }

        paths = [.. resourcePaths];
    }

    /// <inheritdoc />
    protected override IEnumerable<UPath> Paths => paths;

    /// <inheritdoc />
    protected override long GetFileLengthImpl(UPath path)
    {
        using Stream stream = OpenFile(path, FileMode.Open, FileAccess.Read);
        return stream.Length;
    }

    /// <inheritdoc />
    protected override Stream OpenFileImpl(UPath path, FileMode mode, FileAccess access, FileShare share)
    {
        if (mode != FileMode.Open || ((access & FileAccess.Write) != 0))
        {
            throw FileSystemIsReadOnly();
        }

        if (!resources.TryGetValue(path.FullName, out string? resourceName))
        {
            throw FileSystemExceptionHelper.NewFileNotFoundException(path);
        }

        return assembly.GetManifestResourceStream(resourceName)
            ?? throw FileSystemExceptionHelper.NewFileNotFoundException(path);
    }

    /// <inheritdoc />
    protected override UPath ConvertPathFromInternalImpl(string innerPath)
    {
        ArgumentNullException.ThrowIfNull(innerPath);
        return UPath.Root / innerPath;
    }

    /// <inheritdoc />
    protected override string ConvertPathToInternalImpl(UPath path)
    {
        path.AssertAbsolute();
        return resources.TryGetValue(path.FullName, out string? resourceName)
            ? resourceName
            : path.ToRelative().FullName;
    }
}