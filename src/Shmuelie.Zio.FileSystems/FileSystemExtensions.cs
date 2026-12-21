using System.IO.Compression;
using System.Text;
using Zio;

namespace Shmuelie.Zio.FileSystems;

/// <summary>
///     Extension methods for <see cref="IFileSystem"/>s.
/// </summary>
[CLSCompliant(false)]
public static class FileSystemExtensions
{
    private static readonly DateTimeOffset ZipMinTimestamp = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ZipMaxTimestamp = new(2107, 12, 31, 23, 59, 58, TimeSpan.Zero);

    /// <summary>
    ///     Saves the specified file system to a zip archive in the destination file system.
    /// </summary>
    /// <param name="this">The file system to save.</param>
    /// <param name="destSystem">The destination file system.</param>
    /// <param name="destPath">The destination file path.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destPath"/> is empty or relative.</exception>
    /// <seealso cref="LoadAsync(IFileSystem, ZipArchive)"/>
    public static Task SaveAsync(this IFileSystem @this, IFileSystem destSystem, UPath destPath) => SaveAsync(@this, destSystem, destPath, false, CancellationToken.None);

    /// <summary>
    ///     Saves the specified file system to a zip archive in the destination file system.
    /// </summary>
    /// <param name="this">The file system to save.</param>
    /// <param name="destSystem">The destination file system.</param>
    /// <param name="destPath">The destination file path.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destPath"/> is empty or relative.</exception>
    /// <seealso cref="LoadAsync(IFileSystem, ZipArchive, CancellationToken)"/>
    public static Task SaveAsync(this IFileSystem @this, IFileSystem destSystem, UPath destPath, CancellationToken cancellationToken) => SaveAsync(@this, destSystem, destPath, false, cancellationToken);

    /// <summary>
    ///     Saves the specified file system to a zip archive in the destination file system.
    /// </summary>
    /// <param name="this">The file system to save.</param>
    /// <param name="destSystem">The destination file system.</param>
    /// <param name="destPath">The destination file path.</param>
    /// <param name="overwrite">If set to <see langword="true"/> the destination file will be overwritten.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destPath"/> is empty or relative.</exception>
    /// <seealso cref="LoadAsync(IFileSystem, ZipArchive, bool)"/>
    public static Task SaveAsync(this IFileSystem @this, IFileSystem destSystem, UPath destPath, bool overwrite) => SaveAsync(@this, destSystem, destPath, overwrite, CancellationToken.None);

    /// <summary>
    ///     Saves the specified file system to a zip archive in the destination file system.
    /// </summary>
    /// <param name="this">The file system to save.</param>
    /// <param name="destSystem">The destination file system.</param>
    /// <param name="destPath">The destination file path.</param>
    /// <param name="overwrite">If set to <see langword="true"/> the destination file will be overwritten.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous save operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="destPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destPath"/> is empty or relative.</exception>
    /// <seealso cref="LoadAsync(IFileSystem, ZipArchive, bool, CancellationToken)"/>
    public static Task SaveAsync(this IFileSystem @this, IFileSystem destSystem, UPath destPath, bool overwrite, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@this);
        ArgumentNullException.ThrowIfNull(destSystem);

        if (destPath.IsNull)
        {
            throw new ArgumentNullException(nameof(destPath));
        }

        if (destPath.IsEmpty)
        {
            throw new ArgumentException("Destination path cannot be empty.", nameof(destPath));
        }

        destPath.AssertAbsolute(nameof(destPath));

        return SaveImplAsync(@this, destSystem, destPath, overwrite, cancellationToken);
    }

    private static async Task SaveImplAsync(IFileSystem @this, IFileSystem destSystem, UPath destPath, bool overwrite, CancellationToken cancellationToken)
    {
        using Stream destStream = destSystem.OpenFile(destPath, overwrite ? FileMode.Create : FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using ZipArchive archive = new(destStream, ZipArchiveMode.Create, true, Encoding.UTF8);

        foreach (DirectoryEntry dirEntry in @this.EnumerateDirectoryEntries(UPath.Root, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!dirEntry.EnumerateEntries().Any())
            {
                ZipArchiveEntry emptyDirArchiveEntry = archive.CreateEntry($"{dirEntry.Path.ToRelative().FullName}/");
                TrySetLastWriteTime(emptyDirArchiveEntry, dirEntry.LastWriteTime);
            }
        }

        foreach (FileEntry fileEntry in @this.EnumerateFileEntries(UPath.Root, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            ZipArchiveEntry archiveEntry = archive.CreateEntry(fileEntry.Path.ToRelative().FullName, CompressionLevel.Optimal);
            TrySetLastWriteTime(archiveEntry, fileEntry.LastWriteTime);
            using Stream fileEntryStream = fileEntry.Open(FileMode.Open, FileAccess.Read, FileShare.Read);
            using Stream archiveEntryStream = archiveEntry.Open();
            await fileEntryStream.CopyToAsync(archiveEntryStream, 81920, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Loads the specified zip archive into the file system.
    /// </summary>
    /// <param name="this">The file system to load into.</param>
    /// <param name="zipArchive">The zip archive to load from.</param>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="zipArchive"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="InvalidDataException">An archive entry contains an invalid path traversal segment.</exception>
    /// <seealso cref="SaveAsync(IFileSystem, IFileSystem, UPath)"/>
    public static Task LoadAsync(this IFileSystem @this, ZipArchive zipArchive) => LoadAsync(@this, zipArchive, false, CancellationToken.None);

    /// <summary>
    ///     Loads the specified zip archive into the file system.
    /// </summary>
    /// <param name="this">The file system to load into.</param>
    /// <param name="zipArchive">The zip archive to load from.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="zipArchive"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="InvalidDataException">An archive entry contains an invalid path traversal segment.</exception>
    /// <seealso cref="SaveAsync(IFileSystem, IFileSystem, UPath, CancellationToken)"/>
    public static Task LoadAsync(this IFileSystem @this, ZipArchive zipArchive, CancellationToken cancellationToken) => LoadAsync(@this, zipArchive, false, cancellationToken);

    /// <summary>
    ///     Loads the specified zip archive into the file system.
    /// </summary>
    /// <param name="this">The file system to load into.</param>
    /// <param name="zipArchive">The zip archive to load from.</param>
    /// <param name="overwrite">If set to <see langword="true"/> overwrite files in the file system.</param>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="zipArchive"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="InvalidDataException">An archive entry contains an invalid path traversal segment.</exception>
    /// <seealso cref="SaveAsync(IFileSystem, IFileSystem, UPath, bool)"/>
    public static Task LoadAsync(this IFileSystem @this, ZipArchive zipArchive, bool overwrite) => LoadAsync(@this, zipArchive, overwrite, CancellationToken.None);

    /// <summary>
    ///     Loads the specified zip archive into the file system.
    /// </summary>
    /// <param name="this">The file system to load into.</param>
    /// <param name="zipArchive">The zip archive to load from.</param>
    /// <param name="overwrite">If set to <see langword="true"/> overwrite files in the file system.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="this"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="zipArchive"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="InvalidDataException">An archive entry contains an invalid path traversal segment.</exception>
    /// <seealso cref="SaveAsync(IFileSystem, IFileSystem, UPath, bool, CancellationToken)"/>
    public static Task LoadAsync(this IFileSystem @this, ZipArchive zipArchive, bool overwrite, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@this);
        ArgumentNullException.ThrowIfNull(zipArchive);

        return LoadImplAsync(@this, zipArchive, overwrite, cancellationToken);
    }

    private static async Task LoadImplAsync(IFileSystem @this, ZipArchive zipArchive, bool overwrite, CancellationToken cancellationToken)
    {
        foreach (ZipArchiveEntry archiveEntry in zipArchive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidateArchiveEntryPath(archiveEntry.FullName);

            bool isDirectory = string.IsNullOrEmpty(archiveEntry.Name)
                || archiveEntry.FullName.EndsWith('/')
                || archiveEntry.FullName.EndsWith('\\');

            UPath path = new UPath(archiveEntry.FullName).ToAbsolute();
            if (isDirectory)
            {
                if (path != UPath.Root)
                {
                    @this.CreateDirectory(path);
                }

                continue;
            }

            UPath parentDirectory = path.GetDirectory();
            if (!parentDirectory.IsNull && !parentDirectory.IsEmpty && parentDirectory != UPath.Root)
            {
                @this.CreateDirectory(parentDirectory);
            }

            using (Stream archiveEntryStream = archiveEntry.Open())
            using (Stream destStream = @this.OpenFile(path, overwrite ? FileMode.Create : FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await archiveEntryStream.CopyToAsync(destStream, 81920, cancellationToken).ConfigureAwait(false);
            }

            @this.SetLastWriteTime(path, archiveEntry.LastWriteTime.LocalDateTime);
        }
    }

    private static void ValidateArchiveEntryPath(string entryFullName)
    {
        foreach (string segment in entryFullName.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == "..")
            {
                throw new InvalidDataException($"Archive entry '{entryFullName}' contains an invalid path traversal segment.");
            }
        }
    }

    private static void TrySetLastWriteTime(ZipArchiveEntry entry, DateTime timestamp)
    {
        DateTime local = timestamp.Kind switch
        {
            DateTimeKind.Local => timestamp,
            DateTimeKind.Utc => timestamp.ToLocalTime(),
            _ => DateTime.SpecifyKind(timestamp, DateTimeKind.Local),
        };
        if (local >= ZipMinTimestamp.DateTime && local <= ZipMaxTimestamp.DateTime)
        {
            entry.LastWriteTime = new DateTimeOffset(local);
        }
    }
}