// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Platform.Tests;

/// <summary>Checks selection reports that mix old and newly selected folders.</summary>
public sealed class FolderDialogMixedSelectionTests
{
    /// <summary>The name used for a current child folder.</summary>
    private const string ChildName = "child";

    /// <summary>The path component for the previously selected folder.</summary>
    private const string PreviousName = "previous";

    /// <summary>A new child remains selected when its first report also contains a previous-folder selection.</summary>
    /// <param name="staleFirst">Whether the previous path is reported before the new child.</param>
    /// <param name="notify">Whether selection notification arrives before acceptance.</param>
    /// <param name="folderFirst">Whether the folder notification arrives before the selection report.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, false)]
    [Arguments(true, true, true)]
    public async Task NewChildSurvivesMixedPreviousSelection(bool staleFirst, bool notify, bool folderFirst)
    {
        var root = Directory.CreateTempSubdirectory("rpf-mixed-folder-selection-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var previous = Directory.CreateDirectory(Path.Combine(oldFolder, PreviousName)).FullName;
            var child = Directory.CreateDirectory(Path.Combine(newFolder, ChildName)).FullName;
            var state = new FolderDialogNameState(string.Empty, oldFolder, multiselect: true, trackStaleSelection: true);
            state.SelectionChanged(oldFolder, [previous]);
            if (folderFirst)
            {
                state.FolderChanged(newFolder);
            }

            string[] selection = staleFirst ? [previous, child] : [child, previous];
            if (notify)
            {
                state.SelectionChanged(newFolder, selection);
                if (!folderFirst)
                {
                    state.FolderChanged(newFolder);
                }
            }

            await Assert.That(state.TryResolve(newFolder, selection, out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(child);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A delayed mixed report cannot replace a newer text edit.</summary>
    /// <param name="notify">Whether the mixed selection notification arrives before acceptance.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EditedNameSurvivesMixedPreviousSelection(bool notify)
    {
        var root = Directory.CreateTempSubdirectory("rpf-mixed-folder-edit-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var previous = Directory.CreateDirectory(Path.Combine(oldFolder, PreviousName)).FullName;
            var child = Directory.CreateDirectory(Path.Combine(newFolder, ChildName)).FullName;
            var edited = Directory.CreateDirectory(Path.Combine(newFolder, "edited")).FullName;
            var state = new FolderDialogNameState(string.Empty, oldFolder, multiselect: true, trackStaleSelection: true);
            state.SelectionChanged(oldFolder, [previous]);
            state.FolderChanged(newFolder);
            state.EntryChanged("edited", newFolder);
            string[] selection = [previous, child];
            if (notify)
            {
                state.SelectionChanged(newFolder, selection);
            }

            await Assert.That(state.TryResolve(newFolder, selection, out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(edited);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Multiple new children retain their native ordering when stale paths are removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSelectionRetainsAllNewChildrenInOrder()
    {
        const int ExpectedChildren = 2;
        var root = Directory.CreateTempSubdirectory("rpf-mixed-folder-order-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var previous = Directory.CreateDirectory(Path.Combine(oldFolder, PreviousName)).FullName;
            var first = Directory.CreateDirectory(Path.Combine(newFolder, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(newFolder, "second")).FullName;
            var state = new FolderDialogNameState(string.Empty, oldFolder, multiselect: true, trackStaleSelection: true);
            state.SelectionChanged(oldFolder, [previous]);
            state.FolderChanged(newFolder);
            string[] selection = [second, previous, first, previous];
            state.SelectionChanged(newFolder, selection);
            await Assert.That(state.Snapshot().TryResolve(newFolder, selection, out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(ExpectedChildren);
            await Assert.That(names[0]).IsEqualTo(second);
            await Assert.That(names[1]).IsEqualTo(first);
            selection[0] = previous;
            await Assert.That(state.Snapshot().TryResolve(newFolder, [], out names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(ExpectedChildren);
            await Assert.That(names[0]).IsEqualTo(second);
            await Assert.That(names[1]).IsEqualTo(first);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An external path keeps a mixed report ambiguous and does not replace the current folder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSelectionWithExternalPathKeepsCurrentFolder()
    {
        var root = Directory.CreateTempSubdirectory("rpf-mixed-folder-external-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var previous = Directory.CreateDirectory(Path.Combine(oldFolder, PreviousName)).FullName;
            var external = Directory.CreateDirectory(Path.Combine(root.FullName, "external")).FullName;
            var state = new FolderDialogNameState(string.Empty, oldFolder, multiselect: true, trackStaleSelection: true);
            state.SelectionChanged(oldFolder, [previous]);
            state.FolderChanged(newFolder);
            string[] selection = [previous, external];
            state.SelectionChanged(newFolder, selection);
            await Assert.That(state.TryResolve(newFolder, selection, out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(newFolder);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Trailing separators do not prevent recognizing a current direct child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MixedSelectionRecognizesTrailingSeparators()
    {
        var root = Directory.CreateTempSubdirectory("rpf-mixed-folder-separators-");
        try
        {
            var oldFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "old")).FullName;
            var newFolder = Directory.CreateDirectory(Path.Combine(root.FullName, "new")).FullName;
            var previous = Directory.CreateDirectory(Path.Combine(oldFolder, PreviousName)).FullName;
            var child = Directory.CreateDirectory(Path.Combine(newFolder, ChildName)).FullName + Path.DirectorySeparatorChar;
            var current = newFolder + Path.DirectorySeparatorChar;
            var state = new FolderDialogNameState(string.Empty, oldFolder, multiselect: true, trackStaleSelection: true);
            state.SelectionChanged(oldFolder, [previous]);
            state.FolderChanged(current);
            string[] selection = [previous, child];
            state.SelectionChanged(current, selection);
            await Assert.That(state.TryResolve(current, selection, out var names)).IsTrue();
            await Assert.That(names.Length).IsEqualTo(1);
            await Assert.That(names[0]).IsEqualTo(child);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
