// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The link target has been removed.</summary>
    private const int UnexpandedWaitingForRemoval = 1;

    /// <summary>The replacement file is being observed.</summary>
    private const int UnexpandedObservingFile = 2;

    /// <summary>The replacement directory is being observed.</summary>
    private const int UnexpandedWaitingForRestore = 3;

    /// <summary>The scenario has finished.</summary>
    private const int UnexpandedCompleted = 4;

    /// <summary>Allows the identity fallback sweep to run while the target is a file.</summary>
    private const int UnexpandedFileObservationTicks = 120;

    /// <summary>The last permitted scenario tick.</summary>
    private const int UnexpandedTimeoutTick = 600;

    /// <summary>Checks an unexpanded link as its external target disappears, becomes a file, and returns as a directory.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The observed row and selection states.</returns>
    private static (bool? Result, bool Removed, bool FileAbsent, bool Restored, bool Preserved) ExerciseFolderRootTreeUnexpandedLink(string parent)
    {
        var (root, target, link, kept, selected) = CreateUnexpandedLinkDirectories(parent);
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = selected, AddToRecent = false };
        var (stage, fileTick) = (0, 0);
        var removed = false;
        var fileAbsent = true;
        var restored = false;
        var preserved = true;
        var result = Drive(
            () => dialog.ShowDialog(),
            (window, message, tick) =>
            {
                CheckLinkRefreshTimeout(tick, UnexpandedTimeoutTick, stage, window);

                if (message || tick < SelectionTick)
                {
                    return;
                }

                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (tree == 0)
                {
                    return;
                }

                if (stage == 0 && TreeRowFolder(tree, "0:0") == link && TreeRowFolder(tree, "0:1") == kept &&
                    TreeRowFolder(tree, "0:2") is null && !IsExpanded(tree, "0:0") &&
                    CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1"))
                {
                    Directory.Delete(target);
                    stage = UnexpandedWaitingForRemoval;
                }
                else if (stage == UnexpandedWaitingForRemoval && TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null)
                {
                    removed = true;
                    preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:0:0") && IsExpanded(tree, "0:0");
                    File.WriteAllText(target, "replacement file");
                    fileTick = tick;
                    stage = UnexpandedObservingFile;
                }
                else if (stage == UnexpandedObservingFile)
                {
                    fileAbsent &= TreeRowFolder(tree, "0:0") == kept && TreeRowFolder(tree, "0:1") is null;
                    preserved &= CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:0:0") && IsExpanded(tree, "0:0");
                    if (tick - fileTick >= UnexpandedFileObservationTicks)
                    {
                        File.Delete(target);
                        _ = Directory.CreateDirectory(target);
                        stage = UnexpandedWaitingForRestore;
                    }
                }
                else if (stage == UnexpandedWaitingForRestore && TreeRowFolder(tree, "0:0") == link && TreeRowFolder(tree, "0:1") == kept && TreeRowFolder(tree, "0:2") is null)
                {
                    restored = true;
                    preserved &= !IsExpanded(tree, "0:0") && CurrentFolder(window) == selected && IsOnlyTreePathSelected(tree, "0:1:0") && IsExpanded(tree, "0:1");
                    NativeMethods.Respond(window, Cancel);
                    stage = UnexpandedCompleted;
                }
            },
            UnexpandedTimeoutTick);
        return (result, removed, fileAbsent, restored, preserved);
    }

    /// <summary>Creates the rooted tree and the link's external target.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The root, target, link, retained folder and selected folder.</returns>
    private static (string Root, string Target, string Link, string Kept, string Selected) CreateUnexpandedLinkDirectories(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "unexpanded-link-root")).FullName;
        var external = Directory.CreateDirectory(Path.Combine(parent, "unexpanded-link-external")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(external, "target")).FullName;
        var link = Path.Combine(root, "a-link");
        _ = Directory.CreateSymbolicLink(link, target);
        var kept = Directory.CreateDirectory(Path.Combine(root, "m-kept")).FullName;
        var selected = Directory.CreateDirectory(Path.Combine(kept, "nested")).FullName;
        return (root, target, link, kept, selected);
    }

    /// <summary>Fails a stalled link refresh scenario with the current native state.</summary>
    /// <param name="tick">The current tick.</param>
    /// <param name="limit">The maximum tick.</param>
    /// <param name="stage">The scenario stage.</param>
    /// <param name="window">The chooser window.</param>
    private static void CheckLinkRefreshTimeout(int tick, int limit, int stage, nint window)
    {
        if (tick < limit)
        {
            return;
        }

        throw new InvalidOperationException($"Link refresh stalled at stage {stage}, folder {CurrentFolder(window)}.");
    }

    /// <summary>Verifies the unexpanded-link row and retained selection.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeUnexpandedLink((bool? Result, bool Removed, bool FileAbsent, bool Restored, bool Preserved) observed)
    {
        await Assert.That(observed.Removed).IsTrue();
        await Assert.That(observed.FileAbsent).IsTrue();
        await Assert.That(observed.Restored).IsTrue();
        await Assert.That(observed.Preserved).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
