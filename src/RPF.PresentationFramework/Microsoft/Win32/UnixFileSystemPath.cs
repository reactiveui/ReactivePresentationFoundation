// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Validates managed paths before Unix filesystem or native string conversion.</summary>
internal static partial class UnixFileSystemPath
{
    /// <summary>Rejects UTF-16 that cannot round-trip as UTF-8.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Checks that a selected directory exists without requiring enumeration access.</summary>
    /// <param name="path">The selected directory.</param>
    /// <param name="isCancelled">Whether the caller abandoned the operation.</param>
    /// <param name="exists">An optional directory-existence check.</param>
    /// <returns>Whether the directory existed before cancellation.</returns>
    internal static bool DirectoryExists(
        [NotNullWhen(true)] string? path,
        Func<bool> isCancelled,
        Func<string, bool>? exists = null)
    {
        if (path is null || isCancelled())
        {
            return false;
        }

        var found = (exists ?? Directory.Exists)(path);
        return !isCancelled() && found;
    }

    /// <summary>Rejects a path that would identify a different Unix filename when encoded.</summary>
    /// <param name="path">The managed path, if any.</param>
    internal static void Validate(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            _ = StrictUtf8.GetByteCount(path);
        }
        catch (EncoderFallbackException exception)
        {
            throw new IOException("The filesystem path cannot be represented as a .NET UTF-8 path.", exception);
        }
    }

    /// <summary>Resolves an existing directory hint with filesystem-aware Unix parent traversal.</summary>
    /// <param name="path">The absolute or process-relative hint.</param>
    /// <returns>The absolute directory, or null when the hint is invalid or unavailable.</returns>
    internal static string? ResolveDirectoryHint(string? path)
        => ResolveDirectoryHintCancellable(path, static () => false);

    /// <summary>Resolves a directory hint while checking whether its owner still needs the result.</summary>
    /// <param name="path">The absolute or process-relative hint.</param>
    /// <param name="isCancelled">Reports whether the operation has ended.</param>
    /// <returns>The absolute directory, or null when the hint is invalid or unavailable.</returns>
    internal static string? ResolveDirectoryHintCancellable(string? path, Func<bool> isCancelled)
        => ResolveDirectoryHintCore(path, isCancelled, Directory.Exists);

    /// <summary>Resolves a hint using the supplied potentially blocking existence lookup.</summary>
    /// <param name="path">The absolute or process-relative hint.</param>
    /// <param name="isCancelled">Reports whether the operation has ended.</param>
    /// <param name="exists">Checks the resolved directory's availability.</param>
    /// <returns>The absolute directory, or null when the hint is invalid or unavailable.</returns>
    internal static string? ResolveDirectoryHintCore(string? path, Func<bool> isCancelled, Func<string?, bool> exists)
    {
        Validate(path);
        if (string.IsNullOrEmpty(path))
        {
            return null;
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                ThrowIfCancelled(isCancelled);
                var available = exists(path);
                ThrowIfCancelled(isCancelled);
                return available ? Path.GetFullPath(path) : null;
            }

            var resolved = ResolveEntryCancellable(path, Path.IsPathFullyQualified(path) ? null : Environment.CurrentDirectory, isCancelled);
            ThrowIfCancelled(isCancelled);
            var found = exists(resolved);
            ThrowIfCancelled(isCancelled);
            return found ? resolved : null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Resolves a typed path without lexically erasing Unix filesystem traversal.</summary>
    /// <param name="name">The entered path.</param>
    /// <param name="currentFolder">The chooser's current folder, if known.</param>
    /// <returns>An absolute path, or null when no base is known or a parent component cannot be traversed.</returns>
    internal static string? ResolveEntry(string name, string? currentFolder)
        => ResolveEntryCancellable(name, currentFolder, static () => false);

    /// <summary>Resolves an entry while allowing an abandoned operation to stop between native lookups.</summary>
    /// <param name="name">The entered path.</param>
    /// <param name="currentFolder">The chooser's current folder, if known.</param>
    /// <param name="isCancelled">Reports whether the owning operation has ended.</param>
    /// <returns>The resolved path, or null when its base or parent is unavailable.</returns>
    internal static string? ResolveEntryCancellable(string name, string? currentFolder, Func<bool> isCancelled) =>
        ResolveEntryCore(name, currentFolder, isCancelled, static path => ResolveCanonicalPath(path, out _));

    /// <summary>Resolves a typed path with an injectable native parent lookup.</summary>
    /// <param name="name">The entered path.</param>
    /// <param name="currentFolder">The chooser's current folder, if known.</param>
    /// <param name="isCancelled">Reports whether the owning operation has ended.</param>
    /// <param name="resolveCanonical">The native canonical-path lookup.</param>
    /// <returns>The resolved path, or null when its base or parent is unavailable.</returns>
    internal static string? ResolveEntryCore(string name, string? currentFolder, Func<bool> isCancelled, Func<string, string?> resolveCanonical)
    {
        var absolute = Path.IsPathFullyQualified(name);
        if (!absolute && string.IsNullOrEmpty(currentFolder))
        {
            return null;
        }

        var lexical = absolute ? Path.GetFullPath(name) : Path.GetFullPath(name, currentFolder!);
        if (OperatingSystem.IsWindows())
        {
            return lexical;
        }

        var raw = absolute ? name : Path.Combine(currentFolder!, name);
        if (!CanTraverseParents(raw, isCancelled))
        {
            return null;
        }

        var lastParentEnd = FindLastParentEnd(raw);
        if (lastParentEnd == 0)
        {
            return lexical;
        }

        // Resolve only through the last parent: a later final link must remain selectable.
        var prefix = raw[..lastParentEnd];
        ThrowIfCancelled(isCancelled);
        var actual = resolveCanonical(prefix);
        ThrowIfCancelled(isCancelled);
        if (actual is null)
        {
            return null;
        }

        var lexicalPrefix = Path.GetFullPath(prefix);
        ThrowIfCancelled(isCancelled);
        var lexicalActual = resolveCanonical(lexicalPrefix);
        ThrowIfCancelled(isCancelled);
        return string.Equals(lexicalActual, actual, StringComparison.Ordinal)
            ? lexical
            : Path.GetFullPath(actual + raw[lastParentEnd..]);
    }

    /// <summary>Resolves a directory link and removes trailing separators from ordinary folders.</summary>
    /// <param name="path">An existing directory path.</param>
    /// <returns>The final link target or the selected directory without redundant trailing separators.</returns>
    internal static string ResolveDirectoryLink(string path)
        => ResolveDirectoryLinkCancellable(path, static () => false);

    /// <summary>Resolves a selected directory link while checking for abandoned work.</summary>
    /// <param name="path">An existing directory path.</param>
    /// <param name="isCancelled">Reports whether the owning operation has ended.</param>
    /// <returns>The final link target or the selected directory without redundant trailing separators.</returns>
    internal static string ResolveDirectoryLinkCancellable(string path, Func<bool> isCancelled)
    {
        var lookup = TrimDirectorySeparators(path);
        ThrowIfCancelled(isCancelled);
        var linkTarget = new DirectoryInfo(lookup).LinkTarget;
        ThrowIfCancelled(isCancelled);
        if (linkTarget is null)
        {
            return lookup;
        }

        if (OperatingSystem.IsWindows())
        {
            var target = Directory.ResolveLinkTarget(lookup, returnFinalTarget: true);
            ThrowIfCancelled(isCancelled);
            return target?.FullName ?? path;
        }

        var actual = ResolveCanonicalPath(lookup, out var error);
        ThrowIfCancelled(isCancelled);
        if (actual is null)
        {
            throw new IOException("The selected directory link could not be resolved.", new Win32Exception(error));
        }

        return PreserveEquivalentSpelling(lookup, actual, isCancelled);
    }

    /// <summary>Stops a cancelled path operation before another filesystem call.</summary>
    /// <param name="isCancelled">The owning operation's cancellation check.</param>
    private static void ThrowIfCancelled(Func<bool> isCancelled)
    {
        if (!isCancelled())
        {
            return;
        }

        throw new OperationCanceledException();
    }

    /// <summary>Finds the end of the last complete Unix parent component.</summary>
    /// <param name="raw">The unnormalized path.</param>
    /// <returns>The end offset, or zero when there is no parent component.</returns>
    private static int FindLastParentEnd(string raw)
    {
        var lastParentEnd = 0;
        var start = 0;
        for (var index = 0; index <= raw.Length; index++)
        {
            if (index != raw.Length && raw[index] != '/')
            {
                continue;
            }

            if (raw.AsSpan(start, index - start).SequenceEqual(".."))
            {
                lastParentEnd = index;
            }

            start = index + 1;
        }

        return lastParentEnd;
    }

    /// <summary>Checks each parent operand before Darwin realpath can normalize a non-directory away.</summary>
    /// <param name="raw">The unnormalized absolute path.</param>
    /// <param name="isCancelled">Reports cancellation between native lookups.</param>
    /// <returns>Whether each traversed parent operand is an accessible directory.</returns>
    private static bool CanTraverseParents(string raw, Func<bool> isCancelled)
    {
        if (!OperatingSystem.IsMacOS())
        {
            return true;
        }

        var start = 0;
        for (var index = 0; index <= raw.Length; index++)
        {
            if (index != raw.Length && raw[index] != '/')
            {
                continue;
            }

            if (raw.AsSpan(start, index - start).SequenceEqual(".."))
            {
                ThrowIfCancelled(isCancelled);

                // The retained trailing slash requires a directory, without requiring read permission.
                var accessible = NativeMethods.Access(raw[..start], 0) == 0;
                ThrowIfCancelled(isCancelled);
                if (!accessible)
                {
                    return false;
                }
            }

            start = index + 1;
        }

        return true;
    }

    /// <summary>Removes trailing separators without changing a filesystem root.</summary>
    /// <param name="path">The path used for link lookup.</param>
    /// <returns>The trimmed path.</returns>
    private static string TrimDirectorySeparators(string path)
    {
        if (!Path.EndsInDirectorySeparator(path))
        {
            return path;
        }

        var lookup = path.AsSpan();
        do
        {
            var trimmed = Path.TrimEndingDirectorySeparator(lookup);
            if (trimmed.Length == lookup.Length)
            {
                break;
            }

            lookup = trimmed;
        }
        while (Path.EndsInDirectorySeparator(lookup));

        return path[..lookup.Length];
    }

    /// <summary>Retains the previous link spelling only when it identifies the same physical target.</summary>
    /// <param name="path">The selected link.</param>
    /// <param name="actual">The successfully resolved physical target.</param>
    /// <param name="isCancelled">Reports whether the owning operation has ended.</param>
    /// <returns>The equivalent original spelling or the physical target.</returns>
    private static string PreserveEquivalentSpelling(string path, string actual, Func<bool> isCancelled)
    {
        try
        {
            ThrowIfCancelled(isCancelled);
            var candidate = Directory.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName;
            ThrowIfCancelled(isCancelled);
            var candidateActual = candidate is null ? null : ResolveCanonicalPath(candidate, out _);
            ThrowIfCancelled(isCancelled);
            return candidate is not null && string.Equals(candidateActual, actual, StringComparison.Ordinal) ? candidate : actual;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ThrowIfCancelled(isCancelled);

            // The optional lexical candidate can traverse an unrelated, invalid path.
            return actual;
        }
    }

    /// <summary>Resolves an existing Unix path using filesystem component semantics.</summary>
    /// <param name="path">The path to resolve.</param>
    /// <param name="error">The native error if resolution fails.</param>
    /// <returns>The strictly decoded path, or null when the native call fails.</returns>
    private static unsafe string? ResolveCanonicalPath(string path, out int error)
    {
        var resolved = NativeMethods.RealPath(path, 0);
        error = resolved == 0 ? Marshal.GetLastPInvokeError() : 0;
        if (resolved == 0)
        {
            return null;
        }

        try
        {
            return StrictUtf8.GetString(MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)resolved));
        }
        catch (DecoderFallbackException exception)
        {
            throw new IOException("The filesystem path cannot be represented as a .NET UTF-8 path.", exception);
        }
        finally
        {
            NativeMethods.Free(resolved);
        }
    }

    /// <summary>Declares Unix path-resolution and buffer-lifetime operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Resolves a path into an allocated native buffer.</summary>
        /// <param name="path">The path to resolve.</param>
        /// <param name="buffer">Zero requests an allocated result.</param>
        /// <returns>The allocated result or zero on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "realpath", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial nint RealPath(string path, nint buffer);

        /// <summary>Checks a raw path without lexical normalization.</summary>
        /// <param name="path">The path ending in a directory separator.</param>
        /// <param name="mode">Zero checks existence and directory traversal.</param>
        /// <returns>Zero when the raw path is accessible.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "access", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int Access(string path, int mode);

        /// <summary>Frees a buffer returned by path resolution.</summary>
        /// <param name="buffer">The native buffer.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "free")]
        internal static partial void Free(nint buffer);
    }
}
