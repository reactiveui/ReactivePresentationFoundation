// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Observes an unchanged dangling link while its external target appears, disappears and returns.</summary>
    /// <param name="parent">The owned temporary parent directory.</param>
    /// <returns>The observations from the GTK owner thread.</returns>
    private static (bool? Result, bool Created, bool Deleted, bool Recreated, bool Preserved, bool LinkUnchanged) ExerciseFolderRootTreeDanglingLink(string parent)
    {
        const int waitingForCreate = 1;
        const int waitingForDelete = 2;
        const int waitingForRecreate = 3;
        const int completed = 4;
        const int timeout = 400;
        var (root, kept, selected, link, target) = CreateDanglingLinkDirectories(parent);
        var originalLinkTarget = new DirectoryInfo(link).LinkTarget;
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, AddToRecent = false };
        var stage = 0;
        var created = false;
        var deleted = false;
        var recreated = false;
        var preserved = true;
        var result = Drive(
            () => dialog.ShowDialog(),
            (window, message, tick) =>
            {
                CheckLinkRefreshTimeout(tick, timeout, stage, window);

                if (message || tick < SelectionTick)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                if (stage == 0 && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null &&
                    CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:0:0") && IsExpanded(tree, "0:0"))
                {
                    _ = Directory.CreateDirectory(target);
                    stage = waitingForCreate;
                }
                else if (stage == waitingForCreate && TreeRowFolder(tree, "0:0") == link && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
                {
                    created = true;
                    preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1");
                    Directory.Delete(target);
                    stage = waitingForDelete;
                }
                else if (stage == waitingForDelete && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null)
                {
                    deleted = true;
                    preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:0:0") && IsExpanded(tree, "0:0");
                    _ = Directory.CreateDirectory(target);
                    stage = waitingForRecreate;
                }
                else if (stage == waitingForRecreate && TreeRowFolder(tree, "0:0") == link && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
                {
                    recreated = true;
                    preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1");
                    NativeMethods.Respond(window, Cancel);
                    stage = completed;
                }
            },
            timeout);
        return (result, created, deleted, recreated, preserved, originalLinkTarget == target && new DirectoryInfo(link).LinkTarget == originalLinkTarget);
    }

    /// <summary>Creates an unchanged link and a retained sibling under a separate root.</summary>
    /// <param name="parent">The owned temporary directory.</param>
    /// <returns>The root, retained child, selection, link and external target.</returns>
    private static (string Root, string Kept, string Selected, string Link, string Target) CreateDanglingLinkDirectories(string parent)
    {
        var scenario = Directory.CreateDirectory(Path.Combine(parent, "dangling-link-refresh")).FullName;
        var root = Directory.CreateDirectory(Path.Combine(scenario, "root")).FullName;
        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        var link = Path.Combine(root, "a-link");
        var outside = Directory.CreateDirectory(Path.Combine(scenario, "outside")).FullName;
        var target = Path.Combine(outside, "external-target");
        _ = Directory.CreateSymbolicLink(link, target);
        return (root, kept, selected, link, target);
    }

    /// <summary>Verifies each target transition and the retained sibling selection.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeDanglingLink((bool? Result, bool Created, bool Deleted, bool Recreated, bool Preserved, bool LinkUnchanged) observed)
    {
        await Assert.That(observed.Created).IsTrue();
        await Assert.That(observed.Deleted).IsTrue();
        await Assert.That(observed.Recreated).IsTrue();
        await Assert.That(observed.Preserved).IsTrue();
        await Assert.That(observed.LinkUnchanged).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
