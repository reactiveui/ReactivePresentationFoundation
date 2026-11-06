// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;

namespace Microsoft.Win32;

/// <summary>Enumerates the immediate navigable folders under a GTK navigation root.</summary>
internal static class GtkFolderRootEntries
{
    /// <summary>Gets the immediate child directories without resolving symbolic links.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <returns>The accessible directory paths. Names that cannot be represented in .NET are skipped.</returns>
    internal static string[] GetChildren(string folder, bool showHidden)
    {
        if (OperatingSystem.IsLinux() && TryGetChildren(folder, showHidden, out var snapshot))
        {
            return snapshot;
        }

        _ = GetChildrenCore(folder, showHidden, ignoreInaccessible: true, out var children, out _);
        return children;
    }

    /// <summary>Attempts to get the immediate child directories.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <param name="children">The accessible paths, or an empty array if enumeration failed.</param>
    /// <returns>Whether the folder was enumerated successfully.</returns>
    internal static bool TryGetChildren(string folder, bool showHidden, out string[] children)
    {
        return TryGetChildrenWithLinks(folder, showHidden, out children, out _);
    }

    /// <summary>Attempts a snapshot and identifies whether visible symbolic links require rechecking.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The accessible paths, or an empty array if enumeration failed.</param>
    /// <param name="hasLinks">Whether a visible symbolic-link entry was encountered.</param>
    /// <returns>Whether the folder was enumerated successfully.</returns>
    internal static bool TryGetChildrenWithLinks(string folder, bool showHidden, out string[] children, out bool hasLinks)
    {
        if (OperatingSystem.IsLinux())
        {
            return TryGetChildrenWithLinksForTesting(folder, showHidden, out children, out hasLinks, null, null, null);
        }

        if (GetChildrenCore(folder, showHidden, ignoreInaccessible: false, out children, out hasLinks))
        {
            return true;
        }

        children = [];
        hasLinks = false;
        return false;
    }

    /// <summary>Reads a folder snapshot that can be abandoned after its owner closes.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="isCancelled">Whether the owning work has been retired.</param>
    /// <param name="children">The accessible paths, or an empty array on failure.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether the snapshot succeeded.</returns>
    internal static bool TryGetChildrenWithLinksCancellable(string folder, bool showHidden, Func<bool> isCancelled, out string[] children, out bool hasLinks)
    {
        ArgumentNullException.ThrowIfNull(isCancelled);
        if (OperatingSystem.IsLinux())
        {
            ValidateFolder(folder);
            return RPF.Platform.UnixFolderDialogRootEntries.ReadExistingCancellable(folder, showHidden, isCancelled, null, out children, out hasLinks);
        }

        if (isCancelled())
        {
            throw new OperationCanceledException();
        }

        return TryGetChildrenWithLinks(folder, showHidden, out children, out hasLinks);
    }

    /// <summary>Reads a Linux snapshot with a deterministic policy-read test hook.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="isCancelled">Whether the owning work has been retired.</param>
    /// <param name="afterPolicyRead">The action after a policy read.</param>
    /// <param name="children">The accessible paths, or an empty array on failure.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether the snapshot succeeded.</returns>
    internal static bool TryGetChildrenWithPolicyHookForTesting(string folder, bool showHidden, Func<bool> isCancelled, Action afterPolicyRead, out string[] children, out bool hasLinks)
    {
        ValidateFolder(folder);
        return RPF.Platform.UnixFolderDialogRootEntries.ReadExistingCancellable(folder, showHidden, isCancelled, afterPolicyRead, out children, out hasLinks);
    }

    /// <summary>Reads the Linux snapshot with optional per-call replacement test hooks.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The accessible paths, or an empty array on failure.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <param name="afterOpen">An optional action after opening the directory.</param>
    /// <param name="afterRead">An optional action after enumeration.</param>
    /// <param name="afterLinkFollow">An optional action after resolving a link.</param>
    /// <returns>Whether the snapshot succeeded.</returns>
    internal static bool TryGetChildrenWithLinksForTesting(
        string folder,
        bool showHidden,
        out string[] children,
        out bool hasLinks,
        Action? afterOpen,
        Action? afterRead,
        Action<string>? afterLinkFollow)
    {
        ValidateFolder(folder);
        return RPF.Platform.UnixFolderDialogRootEntries.ReadExisting(folder, showHidden, out children, out hasLinks, afterOpen, afterRead, afterLinkFollow);
    }

    /// <summary>Exercises the path-based fallback when stream identity is unavailable.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether hidden names are included.</param>
    /// <param name="children">The accessible paths, or an empty array on failure.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether the snapshot succeeded.</returns>
    internal static bool TryGetChildrenWithLinksFallbackForTesting(string folder, bool showHidden, out string[] children, out bool hasLinks)
    {
        ValidateFolder(folder);
        return RPF.Platform.UnixFolderDialogRootEntries.ReadExistingFallbackForTesting(folder, showHidden, out children, out hasLinks);
    }

    /// <summary>Validates the parent before attempting native enumeration.</summary>
    /// <param name="folder">The parent folder.</param>
    private static void ValidateFolder(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        if (folder.Contains('\0'))
        {
            throw new ArgumentException("The folder path contains a null character.", nameof(folder));
        }

        GtkFileSystemPath.Validate(folder);
    }

    /// <summary>Enumerates children while preserving any results collected before an error.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <param name="ignoreInaccessible">Whether managed enumeration ignores inaccessible entries.</param>
    /// <param name="result">The collected child paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether enumeration completed.</returns>
    private static bool GetChildrenCore(string folder, bool showHidden, bool ignoreInaccessible, out string[] result, out bool hasLinks)
    {
        ValidateFolder(folder);
        return OperatingSystem.IsLinux()
            ? GetUnixChildren(folder, showHidden, ignoreInaccessible, out result, out hasLinks)
            : GetPortableChildren(folder, showHidden, ignoreInaccessible, out result, out hasLinks);
    }

    /// <summary>Enumerates managed entries on platforms without the Linux directory reader.</summary>
    /// <param name="folder">The parent directory.</param>
    /// <param name="showHidden">Whether dot-prefixed entries are included.</param>
    /// <param name="ignoreInaccessible">Whether inaccessible entries are ignored.</param>
    /// <param name="result">The collected directory paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was observed, including dangling links.</param>
    /// <returns>Whether enumeration completed successfully.</returns>
    private static bool GetPortableChildren(string folder, bool showHidden, bool ignoreInaccessible, out string[] result, out bool hasLinks)
    {
        hasLinks = false;
        var children = new List<string>();
        var success = true;
        try
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(folder, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = ignoreInaccessible }))
            {
                if (!showHidden && Path.GetFileName(path).StartsWith('.'))
                {
                    continue;
                }

                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    hasLinks = true;
                }

                if (Directory.Exists(path))
                {
                    children.Add(path);
                }
            }
        }
        catch (IOException)
        {
            // A folder can disappear or become inaccessible while it is being listed.
            success = false;
        }
        catch (UnauthorizedAccessException)
        {
            // A folder can become inaccessible while it is being listed.
            success = false;
        }

        children.Sort(StringComparer.Ordinal);
        result = [.. children];
        return success;
    }

    /// <summary>Reads raw Linux names so malformed UTF-8 cannot alias another path.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="showHidden">Whether to include dot-prefixed names.</param>
    /// <param name="ignoreInaccessible">Whether to retain the original best-effort behavior.</param>
    /// <param name="result">The representable child directory paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether the directory stream was read successfully.</returns>
    private static bool GetUnixChildren(string folder, bool showHidden, bool ignoreInaccessible, out string[] result, out bool hasLinks)
    {
        hasLinks = false;
        var directory = NativeMethods.OpenDirectory(folder, 0, 0);
        if (directory == 0)
        {
            result = [];
            return false;
        }

        var children = new List<string>();
        var success = true;
        try
        {
            while (true)
            {
                var name = NativeMethods.ReadDirectoryName(directory);
                if (name == 0)
                {
                    success = Marshal.GetLastPInvokeError() == 0;
                    break;
                }

                if (!TryAddUnixChild(folder, name, showHidden, ignoreInaccessible, children, ref hasLinks))
                {
                    success = false;
                    break;
                }
            }
        }
        finally
        {
            NativeMethods.CloseDirectory(directory);
        }

        children.Sort(StringComparer.Ordinal);
        result = [.. children];
        return success;
    }

    /// <summary>Decodes and classifies one raw directory entry.</summary>
    /// <param name="folder">The parent folder.</param>
    /// <param name="name">The borrowed native filename.</param>
    /// <param name="showHidden">Whether hidden entries are included.</param>
    /// <param name="ignoreInaccessible">Whether classification is best-effort.</param>
    /// <param name="children">The collected directory paths.</param>
    /// <param name="hasLinks">Whether a visible symbolic link was encountered.</param>
    /// <returns>Whether the entry was safely classified.</returns>
    private static bool TryAddUnixChild(string folder, nint name, bool showHidden, bool ignoreInaccessible, List<string> children, ref bool hasLinks)
    {
        string decoded;
        try
        {
            decoded = GtkFileSystemPath.Decode(name);
        }
        catch (IOException)
        {
            return true;
        }

        if (!showHidden && decoded.StartsWith('.'))
        {
            return true;
        }

        var child = Path.Combine(folder, decoded);
        var isDirectory = false;
        var isLink = false;
        if (!ignoreInaccessible && !TryClassifyDirectory(child, out isDirectory, out isLink))
        {
            return false;
        }

        if (!ignoreInaccessible)
        {
            hasLinks |= isLink;
        }

        if (!(ignoreInaccessible ? Directory.Exists(child) : isDirectory))
        {
            return true;
        }

        children.Add(child);
        return true;
    }

    /// <summary>Classifies a child without treating access failures as an absent folder.</summary>
    /// <param name="path">The child path.</param>
    /// <param name="isDirectory">Whether it identifies a directory.</param>
    /// <param name="isLink">Whether the entry is a symbolic link.</param>
    /// <returns>Whether the entry was classified or disappeared during enumeration.</returns>
    private static bool TryClassifyDirectory(string path, out bool isDirectory, out bool isLink)
    {
        isDirectory = false;
        isLink = false;
        try
        {
            return ClassifyDirectory(path, out isDirectory, out isLink);
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }
        catch (IOException)
        {
            // ResolveLinkTarget reports a cycle as a general IOException. A native
            // lookup distinguishes that unusable entry from an uncertain I/O failure.
            return HasTooManySymbolicLinks(path);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Recognizes an entry the OS cannot navigate because of a symbolic-link loop.</summary>
    /// <param name="path">The entry path.</param>
    /// <returns>Whether resolution failed specifically because of too many links.</returns>
    private static bool HasTooManySymbolicLinks(string path)
    {
        const int tooManySymbolicLinks = 40;
        var resolved = NativeMethods.ResolveRealPath(path, 0);
        if (resolved == 0)
        {
            return Marshal.GetLastPInvokeError() == tooManySymbolicLinks;
        }

        NativeMethods.FreeResolvedPath(resolved);
        return false;
    }

    /// <summary>Reads a child's attributes, following a non-directory link if needed.</summary>
    /// <param name="path">The child path.</param>
    /// <param name="isDirectory">Whether the child identifies a directory.</param>
    /// <param name="isLink">Whether the child is a symbolic link.</param>
    /// <returns>Whether the child could be classified.</returns>
    private static bool ClassifyDirectory(string path, out bool isDirectory, out bool isLink)
    {
        var attributes = File.GetAttributes(path);
        isLink = (attributes & FileAttributes.ReparsePoint) != 0;
        if (!isLink || (attributes & FileAttributes.Directory) != 0)
        {
            isDirectory = (attributes & FileAttributes.Directory) != 0;
            return true;
        }

        var target = File.ResolveLinkTarget(path, returnFinalTarget: true);
        if (target is null)
        {
            isDirectory = false;
            return false;
        }

        isDirectory = (File.GetAttributes(target.FullName) & FileAttributes.Directory) != 0;
        return true;
    }
}
