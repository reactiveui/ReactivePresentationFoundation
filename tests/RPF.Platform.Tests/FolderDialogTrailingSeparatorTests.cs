// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks equivalent folder paths with repeated trailing separators.</summary>
public sealed class FolderDialogTrailingSeparatorTests
{
    /// <summary>The test child folder name.</summary>
    private const string ChildName = "child";

    /// <summary>The number of paths in the multiple selection.</summary>
    private const int SelectionCount = 2;

    /// <summary>Selected directory names do not display trailing separator sequences.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FormatUsesBasenameWithRepeatedSeparators()
    {
        var path = Path.Combine("parent", ChildName) + Path.DirectorySeparatorChar + Path.DirectorySeparatorChar;
        await Assert.That(FolderDialogNameSyntax.Format([path])).IsEqualTo(ChildName);
    }

    /// <summary>Repeated separators are removed without erasing a filesystem root.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RootRemainsRootAfterTrimming()
    {
        var root = Path.GetPathRoot(Path.GetFullPath(ChildName))!;
        await Assert.That(FolderDialogNameSyntax.TrimTrailingSeparators(WithSeparators(root))).IsEqualTo(root);
        await Assert.That(FolderDialogNameSyntax.Format([root])).IsEqualTo(root);
    }

    /// <summary>Repeated separators preserve the Windows UNC share root.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NetworkRootRemainsRootAfterTrimming()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Windows UNC path semantics.");
            return;
        }

        foreach (var root in new[] { @"\\server\share\", @"\\?\C:\", @"\\?\UNC\server\share\" })
        {
            await Assert.That(FolderDialogNameSyntax.TrimTrailingSeparators(WithSeparators(root))).IsEqualTo(Path.GetPathRoot(root));
        }
    }

    /// <summary>A notification for the same directory cannot erase a later name edit.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EquivalentFolderNotificationPreservesEditedName()
    {
        using var folders = new FolderPair();
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        state.EntryChanged(ChildName, folders.Root);
        state.FolderChanged(WithSeparators(folders.Root));
        await Assert.That(state.Text).IsEqualTo(ChildName);
        await Assert.That(state.TryResolve(folders.Root, [], out var names)).IsTrue();
        await Assert.That(names[0]).IsEqualTo(folders.Child);
    }

    /// <summary>A child can be accepted before its selection notification even with repeated separators.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedSeparatorsDoNotHideChildSelection()
    {
        using var folders = new FolderPair();
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        var selected = WithSeparators(folders.Child);
        await Assert.That(state.TryResolve(folders.Root, [selected], out var names)).IsTrue();
        await Assert.That(names[0]).IsEqualTo(selected);
        await Assert.That(state.Text).IsEqualTo(ChildName);
    }

    /// <summary>A selected symbolic link keeps its original spelling before link resolution.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedSeparatorsPreserveSelectedLink()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This test creates a Unix symbolic link without requiring Windows developer mode.");
            return;
        }

        using var folders = new FolderPair();
        var link = Path.Combine(folders.Root, "link");
        _ = Directory.CreateSymbolicLink(link, folders.Child);
        var selected = WithSeparators(link);
        var state = new FolderDialogNameState(string.Empty, folders.Root);
        await Assert.That(state.TryResolve(folders.Root, [selected], out var names)).IsTrue();
        await Assert.That(names[0]).IsEqualTo(selected);
        await Assert.That(state.Text).IsEqualTo("link");
    }

    /// <summary>An initial folder and child multiselection accepts equivalent path spellings.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RepeatedSeparatorsPreserveInitialFolderAndChildSelection()
    {
        using var folders = new FolderPair();
        var state = new FolderDialogNameState(string.Empty, folders.Root, multiselect: true);
        var root = WithSeparators(folders.Root);
        var child = WithSeparators(folders.Child);
        await Assert.That(state.TryResolve(folders.Root, [root, child], out var names)).IsTrue();
        await Assert.That(names.Length).IsEqualTo(SelectionCount);
        await Assert.That(names[0]).IsEqualTo(root);
        await Assert.That(names[1]).IsEqualTo(child);
    }

    /// <summary>Adds repeated directory separators to a path.</summary>
    /// <param name="path">The original path.</param>
    /// <returns>The path with repeated separators.</returns>
    private static string WithSeparators(string path) => path + Path.DirectorySeparatorChar + Path.DirectorySeparatorChar;

    /// <summary>Owns a temporary directory and one child.</summary>
    private sealed class FolderPair : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="FolderPair"/> class.</summary>
        public FolderPair()
        {
            Root = Directory.CreateTempSubdirectory("rpf-folder-separators-").FullName;
            Child = Directory.CreateDirectory(Path.Combine(Root, ChildName)).FullName;
        }

        /// <summary>Gets the parent folder.</summary>
        internal string Root { get; }

        /// <summary>Gets the selected child.</summary>
        internal string Child { get; }

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
