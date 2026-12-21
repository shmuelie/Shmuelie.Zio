using Zio;
using Zio.FileSystems;

namespace Shmuelie.Zio.FileSystems;

/// <summary>
///     Represents a file system that is backed by list, not a tree, of files.
/// </summary>
/// <seealso cref="FileSystem" />
[CLSCompliant(false)]
public abstract class FlatFileSystem : FileSystem
{
    /// <summary>
    ///     Gets the list of paths in this file system.
    /// </summary>
    /// <value>
    ///     The list of paths in this file system.
    /// </value>
    /// <remarks><para>Expected to only return files.</para></remarks>
    protected abstract IEnumerable<UPath> Paths { get; }

    /// <inheritdoc />
    protected override void CreateSymbolicLinkImpl(UPath path, UPath pathToTarget)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    protected override bool TryResolveLinkTargetImpl(UPath linkPath, out UPath resolvedPath)
    {
        resolvedPath = default;
        return false;
    }

    /// <summary>
    ///     Determines whether the specified file exists.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> if path contains the name of an existing file; otherwise, <see langword="false"/>.</returns>
    /// <remarks><para>This method also returns <see langword="false"/> if path is <see langword="null"/>, an invalid path, or a zero-length string. If the caller does not have sufficient permissions to read the specified file, no exception is thrown and the method returns <see langword="false"/> regardless of the existence of path.</para></remarks>
    /// <exception cref="ArgumentException"><paramref name="path"/> is relative.</exception>
    protected sealed override bool FileExistsImpl(UPath path)
    {
        path.AssertAbsolute();
        if (path == UPath.Root)
        {
            return false;
        }

        foreach (UPath resourcePath in Paths)
        {
            if (string.Equals(resourcePath.FullName, path.FullName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Determines whether the given path refers to an existing directory on disk.
    /// </summary>
    /// <param name="path">The path to test.</param>
    /// <returns><see langword="true"/> if the given path refers to an existing directory on disk, <see langword="false"/> otherwise.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is relative.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    protected sealed override bool DirectoryExistsImpl(UPath path)
    {
        path.AssertAbsolute();
        if (path == UPath.Root)
        {
            return true;
        }

        foreach (UPath resourcePath in Paths)
        {
            foreach (UPath directory in EnumerateAncestorDirectories(resourcePath))
            {
                if (string.Equals(directory.FullName, path.FullName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     Returns an enumerable collection of file names and/or directory names that match a search pattern in a specified path, and optionally searches subdirectories.
    /// </summary>
    /// <param name="path">The path to the directory to search.</param>
    /// <param name="searchPattern">The search string to match against file-system entries in path. This parameter can contain a combination of valid literal path and wildcard (* and ?) characters (see Remarks), but doesn't support regular expressions.</param>
    /// <param name="searchOption">One of the enumeration values that specifies whether the search operation should include only the current directory or should include all subdirectories.</param>
    /// <param name="searchTarget">The search target either <see cref="SearchTarget.Both" /> or only <see cref="SearchTarget.Directory" /> or <see cref="SearchTarget.File" />.</param>
    /// <returns>An enumerable collection of file-system paths in the directory specified by path and that match the specified search pattern, option and target.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is relative.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="searchPattern"/> is <see langword="null" />.</exception>
    /// <exception cref="DirectoryNotFoundException"><paramref name="path"/> does not exist.</exception>
    protected sealed override IEnumerable<UPath> EnumeratePathsImpl(UPath path, string searchPattern, SearchOption searchOption, SearchTarget searchTarget)
    {
        ArgumentNullException.ThrowIfNull(searchPattern);

        SearchPattern search = SearchPattern.Parse(ref path, ref searchPattern);
        if (!DirectoryExists(path))
        {
            throw FileSystemExceptionHelper.NewDirectoryNotFoundException(path);
        }

        SortedSet<UPath> entries = new(UPath.DefaultComparerIgnoreCase);
        foreach (FileSystemItem item in EnumerateItemsCore(
            path,
            searchOption,
            (ref FileSystemItem candidate) =>
            {
                bool matchesTarget = candidate.IsDirectory
                    ? (searchTarget is SearchTarget.Both or SearchTarget.Directory)
                    : (searchTarget is SearchTarget.Both or SearchTarget.File);
                return matchesTarget && search.Match(candidate.AbsolutePath);
            }))
        {
            entries.Add(item.AbsolutePath);
        }

        return entries;
    }

    /// <inheritdoc />
    protected override IEnumerable<FileSystemItem> EnumerateItemsImpl(UPath path, SearchOption searchOption, SearchPredicate? searchPredicate)
    {
        if (!DirectoryExists(path))
        {
            throw FileSystemExceptionHelper.NewDirectoryNotFoundException(path);
        }

        return EnumerateItemsCore(path, searchOption, searchPredicate);
    }

    private IEnumerable<FileSystemItem> EnumerateItemsCore(UPath path, SearchOption searchOption, SearchPredicate? searchPredicate)
    {
        HashSet<string> seenFiles = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seenDirectories = new(StringComparer.OrdinalIgnoreCase);
        bool recursive = searchOption == SearchOption.AllDirectories;

        foreach (UPath resourceName in Paths)
        {
            if (resourceName.IsInDirectory(path, recursive, StringComparison.OrdinalIgnoreCase) && seenFiles.Add(resourceName.FullName))
            {
                FileSystemItem fileItem = new(this, resourceName, false);
                if (searchPredicate is null || searchPredicate(ref fileItem))
                {
                    yield return fileItem;
                }
            }

            foreach (UPath directory in EnumerateAncestorDirectories(resourceName))
            {
                if (directory.IsInDirectory(path, recursive, StringComparison.OrdinalIgnoreCase) && seenDirectories.Add(directory.FullName))
                {
                    FileSystemItem directoryItem = new(this, directory, true);
                    if (searchPredicate is null || searchPredicate(ref directoryItem))
                    {
                        yield return directoryItem;
                    }
                }
            }
        }
    }

    private static IEnumerable<UPath> EnumerateAncestorDirectories(UPath filePath)
    {
        UPath directory = filePath.GetDirectory();
        while (!directory.IsNull && !directory.IsEmpty && directory != UPath.Root)
        {
            yield return directory;
            directory = directory.GetDirectory();
        }
    }
}