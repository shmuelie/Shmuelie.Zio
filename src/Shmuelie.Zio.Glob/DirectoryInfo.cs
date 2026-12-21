using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Zio;

namespace Shmuelie.Zio.Glob;

/// <summary>
///     Represents a directory backed by a <see cref="DirectoryEntry"/>.
/// </summary>
/// <seealso cref="DirectoryInfoBase"/>
/// <seealso cref="DirectoryEntry"/>
[CLSCompliant(false)]
public sealed class DirectoryInfo : DirectoryInfoBase
{
    private readonly DirectoryEntry directoryEntry;
    private readonly bool isParentPath;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DirectoryInfo"/> class.
    /// </summary>
    /// <param name="directoryEntry">Backing <see cref="DirectoryEntry"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="directoryEntry"/> is <see langword="null"/>.</exception>
    public DirectoryInfo(DirectoryEntry directoryEntry)
        : this(directoryEntry, isParentPath: false)
    {
    }

    private DirectoryInfo(DirectoryEntry directoryEntry, bool isParentPath)
    {
        ArgumentNullException.ThrowIfNull(directoryEntry);

        this.directoryEntry = directoryEntry;
        this.isParentPath = isParentPath;
    }

    /// <inheritdoc />
    public override string Name => isParentPath ? ".." : directoryEntry.Name;

    /// <inheritdoc />
    public override string FullName => directoryEntry.FullName;

    /// <inheritdoc />
    public override DirectoryInfoBase? ParentDirectory => directoryEntry.Parent is { } parent ? new DirectoryInfo(parent) : null;

    /// <inheritdoc />
    public override IEnumerable<FileSystemInfoBase> EnumerateFileSystemInfos()
    {
        if (!directoryEntry.Exists)
        {
            yield break;
        }

        IEnumerable<FileSystemEntry> entries;
        try
        {
            entries = directoryEntry.EnumerateEntries();
        }
        catch (DirectoryNotFoundException)
        {
            yield break;
        }

        foreach (FileSystemEntry entry in entries)
        {
            yield return ConvertToZio(entry);
        }
    }

    /// <inheritdoc />
    public override DirectoryInfoBase? GetDirectory(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (string.Equals(path, "..", StringComparison.Ordinal))
        {
            return directoryEntry.Parent is { } parent
                ? new DirectoryInfo(parent, isParentPath: true)
                : null;
        }

        return new DirectoryInfo(new DirectoryEntry(directoryEntry.FileSystem, directoryEntry.Path / path), isParentPath: false);
    }

    /// <inheritdoc />
    public override FileInfoBase GetFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return new FileInfo(new FileEntry(directoryEntry.FileSystem, directoryEntry.Path / path));
    }

    private static FileSystemInfoBase ConvertToZio(FileSystemEntry fileSystemEntry)
    {
        if (fileSystemEntry is DirectoryEntry directoryEntry)
        {
            return new DirectoryInfo(directoryEntry);
        }

        if (fileSystemEntry is FileEntry fileEntry)
        {
            return new FileInfo(fileEntry);
        }

        throw new NotSupportedException();
    }
}