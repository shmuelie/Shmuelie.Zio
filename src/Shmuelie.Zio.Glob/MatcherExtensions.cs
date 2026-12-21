using Microsoft.Extensions.FileSystemGlobbing;
using Zio;

namespace Shmuelie.Zio.Glob;

/// <summary>
///     Extension methods for <see cref="Matcher"/>.
/// </summary>
/// <seealso cref="Matcher"/>
[CLSCompliant(false)]
public static class MatcherExtensions
{
    /// <summary>
    ///     Searches the directory specified for all files matching patterns added to this instance of <see cref="Matcher"/>.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="fileSystem">The file system for searching.</param>
    /// <param name="directoryPath">The root directory for the search.</param>
    /// <returns>Absolute file paths of all files matched. Empty enumerable if no files matched given patterns.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="fileSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="directoryPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="directoryPath"/> is empty or relative.</exception>
    public static IEnumerable<UPath> GetResultsInFullPath(this Matcher matcher, IFileSystem fileSystem, UPath directoryPath)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ValidateDirectoryPath(directoryPath);

        return matcher.Execute(new DirectoryInfo(new DirectoryEntry(fileSystem, directoryPath))).Files.Select(match => directoryPath / match.Path);
    }

    /// <summary>
    ///     Searches the directory specified for all files matching patterns added to this instance of <see cref="Matcher"/>.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="fileSystem">The file system for searching.</param>
    /// <param name="directoryPath">The root directory for the search.</param>
    /// <returns>The <see cref="PatternMatchingResult"/>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="fileSystem"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="directoryPath"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="directoryPath"/> is empty or relative.</exception>
    public static PatternMatchingResult Execute(this Matcher matcher, IFileSystem fileSystem, UPath directoryPath)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ValidateDirectoryPath(directoryPath);

        return matcher.Execute(new DirectoryInfo(new DirectoryEntry(fileSystem, directoryPath)));
    }

    /// <summary>
    ///     Searches the directory entry specified for all files matching patterns added to this instance of <see cref="Matcher"/>.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="directoryEntry">The root directory entry for the search.</param>
    /// <returns>The <see cref="PatternMatchingResult"/>.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="directoryEntry"/> is <see langword="null"/>.</para>
    /// </exception>
    public static PatternMatchingResult Execute(this Matcher matcher, DirectoryEntry directoryEntry)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(directoryEntry);

        return matcher.Execute(new DirectoryInfo(directoryEntry));
    }

    /// <summary>
    ///     Add a file name pattern that the matcher should use to discover files. Patterns are relative to the root directory given when <see cref="Matcher.Execute(Microsoft.Extensions.FileSystemGlobbing.Abstractions.DirectoryInfoBase)"/> is called.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="path">The globbing pattern.</param>
    /// <returns>The matcher instance.</returns>
    /// <remarks><para>Use the forward slash '/' to represent directory separator. Use '*' to represent wildcards in file and directory names. Use '**' to represent arbitrary directory depth. Use '..' to represent a parent directory.</para></remarks>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="path"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    public static Matcher AddInclude(this Matcher matcher, UPath path)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ValidatePatternPath(path, nameof(path));

        return matcher.AddInclude(path.FullName);
    }

    /// <summary>
    ///     Add a file name pattern for files that the matcher should exclude from the results. Patterns are relative to the root directory given when <see cref="Matcher.Execute(Microsoft.Extensions.FileSystemGlobbing.Abstractions.DirectoryInfoBase)"/> is called.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="path">The globbing pattern to exclude.</param>
    /// <returns>The matcher instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="path"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    public static Matcher AddExclude(this Matcher matcher, UPath path)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ValidatePatternPath(path, nameof(path));

        return matcher.AddExclude(path.FullName);
    }

    /// <summary>
    ///     Adds multiple file name patterns that the matcher should use to discover files.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="includePatterns">The globbing patterns to include.</param>
    /// <returns>The matcher instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="includePatterns"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException">One of the patterns in <paramref name="includePatterns"/> is null or empty.</exception>
    public static Matcher AddIncludePatterns(this Matcher matcher, IEnumerable<UPath> includePatterns)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(includePatterns);

        foreach (UPath pattern in includePatterns)
        {
            ValidatePatternPath(pattern, nameof(includePatterns));
            matcher.AddInclude(pattern.FullName);
        }

        return matcher;
    }

    /// <summary>
    ///     Adds multiple file name patterns for files that the matcher should exclude from the results.
    /// </summary>
    /// <param name="matcher">The matcher.</param>
    /// <param name="excludePatterns">The globbing patterns to exclude.</param>
    /// <returns>The matcher instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <para><paramref name="matcher"/> is <see langword="null"/>.</para>
    ///     <para>--or--.</para>
    ///     <para><paramref name="excludePatterns"/> is <see langword="null"/>.</para>
    /// </exception>
    /// <exception cref="ArgumentException">One of the patterns in <paramref name="excludePatterns"/> is null or empty.</exception>
    public static Matcher AddExcludePatterns(this Matcher matcher, IEnumerable<UPath> excludePatterns)
    {
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(excludePatterns);

        foreach (UPath pattern in excludePatterns)
        {
            ValidatePatternPath(pattern, nameof(excludePatterns));
            matcher.AddExclude(pattern.FullName);
        }

        return matcher;
    }

    private static void ValidateDirectoryPath(UPath directoryPath)
    {
        if (directoryPath.IsNull)
        {
            throw new ArgumentNullException(nameof(directoryPath));
        }

        if (directoryPath.IsEmpty)
        {
            throw new ArgumentException("Directory path cannot be empty.", nameof(directoryPath));
        }

        directoryPath.AssertAbsolute(nameof(directoryPath));
    }

    private static void ValidatePatternPath(UPath path, string paramName)
    {
        if (path.IsNull)
        {
            throw new ArgumentNullException(paramName);
        }

        if (path.IsEmpty)
        {
            throw new ArgumentException("Pattern path cannot be empty.", paramName);
        }
    }
}