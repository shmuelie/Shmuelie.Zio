using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Shmuelie.Zio.FileSystems;
using Shmuelie.Zio.Windows.Native;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.LibraryLoader;
using Zio;

namespace Shmuelie.Zio.Windows;

/// <summary>
///     Presents a Windows PE library's unmanaged resources as a read-only file system.
/// </summary>
/// <remarks><para>Exposes unmanaged Win32 resources only.</para></remarks>
/// <seealso cref="ReadOnlyFlatFileSystem"/>
[CLSCompliant(false)]
[SupportedOSPlatform("windows5.1.2600")]
public sealed class ResourceFileSystem : ReadOnlyFlatFileSystem
{
    private readonly SafeLibraryHandle library;
    private readonly Dictionary<string, ResourceDescriptor> resources;
    private readonly UPath[] paths;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ResourceFileSystem"/> class.
    /// </summary>
    /// <param name="path">Path to the PE library (DLL or EXE) to wrap.</param>
    /// <exception cref="ArgumentException">
    ///     <para><paramref name="path"/> is <see langword="null"/> or whitespace.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="path"/> does not exist.</para>
    /// </exception>
    /// <exception cref="Win32Exception">The library could not be loaded or its resources could not be enumerated.</exception>
    public unsafe ResourceFileSystem(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException($"'{nameof(path)}' cannot be null or whitespace.", nameof(path));
        }

        if (!File.Exists(path))
        {
            throw new ArgumentException($"'{nameof(path)}' must be an existing file.", nameof(path));
        }

        HMODULE rawHandle;
        fixed (char* pPath = path)
        {
            rawHandle = PInvoke.LoadLibraryEx(
                new PCWSTR(pPath),
                HANDLE.Null,
                LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_FLAGS.LOAD_LIBRARY_AS_IMAGE_RESOURCE);
        }

        if (rawHandle.IsNull)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        library = new SafeLibraryHandle(rawHandle);
        try
        {
            Name = Path.GetFileName(path);
            IReadOnlyList<(ResourceId Type, ResourceId Name, ushort Language)> enumerated = ResourceHelpers.GetResources(library);
            resources = new Dictionary<string, ResourceDescriptor>(enumerated.Count, StringComparer.OrdinalIgnoreCase);
            List<UPath> resourcePaths = new(enumerated.Count);
            Dictionary<ushort, string> languageCache = [];

            foreach ((ResourceId type, ResourceId name, ushort language) in enumerated)
            {
                if (!languageCache.TryGetValue(language, out string? languageName))
                {
                    languageName = Win32Helpers.GetLanguageName(language).Replace('/', '-').Replace('\\', '-');
                    languageCache[language] = languageName;
                }

                UPath resourcePath = UPath.Root / languageName / $"{name.ToPathSegment()}.{type.ToPathSegment()}";
                if (resources.TryAdd(resourcePath.FullName, new ResourceDescriptor(type, name, language)))
                {
                    resourcePaths.Add(resourcePath);
                }
            }

            paths = [.. resourcePaths];
        }
        catch
        {
            library.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<UPath> Paths => paths;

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
        return path.ToRelative().FullName;
    }

    /// <inheritdoc />
    protected override unsafe Stream OpenFileImpl(UPath path, FileMode mode, FileAccess access, FileShare share)
    {
        if (mode != FileMode.Open || ((access & FileAccess.Write) != 0))
        {
            throw FileSystemIsReadOnly();
        }

        if (!resources.TryGetValue(path.FullName, out ResourceDescriptor descriptor))
        {
            throw FileSystemExceptionHelper.NewFileNotFoundException(path);
        }

        HRSRC resourceInfo = ResourceHelpers.FindResource(library, descriptor.Type, descriptor.Name, descriptor.Language);
        if (resourceInfo.IsNull)
        {
            throw FileSystemExceptionHelper.NewFileNotFoundException(path);
        }

        bool refAdded = false;
        try
        {
            library.DangerousAddRef(ref refAdded);
            HMODULE hModule = library.AsHModule();
            uint size = PInvoke.SizeofResource(hModule, resourceInfo);
            if (size == 0)
            {
                library.DangerousRelease();
                refAdded = false;
                return new MemoryStream([], writable: false);
            }

            HGLOBAL resourceData = PInvoke.LoadResource(hModule, resourceInfo);
            if (resourceData.IsNull)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            void* pointer = PInvoke.LockResource(resourceData);
            if (pointer is null)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            ResourceMemoryStream stream = new(library, (byte*)pointer, size);
            refAdded = false;
            return stream;
        }
        finally
        {
            if (refAdded)
            {
                library.DangerousRelease();
            }
        }
    }

    /// <inheritdoc />
    protected override long GetFileLengthImpl(UPath path)
    {
        if (!resources.TryGetValue(path.FullName, out ResourceDescriptor descriptor))
        {
            throw FileSystemExceptionHelper.NewFileNotFoundException(path);
        }

        HRSRC resourceInfo = ResourceHelpers.FindResource(library, descriptor.Type, descriptor.Name, descriptor.Language);
        if (resourceInfo.IsNull)
        {
            throw FileSystemExceptionHelper.NewFileNotFoundException(path);
        }

        bool refAdded = false;
        try
        {
            library.DangerousAddRef(ref refAdded);
            return PInvoke.SizeofResource(library.AsHModule(), resourceInfo);
        }
        finally
        {
            if (refAdded)
            {
                library.DangerousRelease();
            }
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                library.Dispose();
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    private readonly record struct ResourceDescriptor(ResourceId Type, ResourceId Name, ushort Language);

    private sealed unsafe class ResourceMemoryStream : UnmanagedMemoryStream
    {
        private SafeLibraryHandle? handle;

        public ResourceMemoryStream(SafeLibraryHandle handle, byte* pointer, long length)
            : base(pointer, length, length, FileAccess.Read)
        {
            this.handle = handle;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            SafeLibraryHandle? toRelease = Interlocked.Exchange(ref handle, null);
            toRelease?.DangerousRelease();
        }
    }
}