// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The first child of the expanded watched row.</summary>
    private const string ReplacementFirstRow = "0:0:0";

    /// <summary>The second child of the expanded watched row.</summary>
    private const string ReplacementSecondRow = "0:0:1";

    /// <summary>Tracks the replacement probe's progress.</summary>
    private enum ReplacementStage
    {
        /// <summary>The chooser is starting.</summary>
        Initial,
        /// <summary>The watched row is expanded.</summary>
        Expanded,
        /// <summary>The original watch probe is created.</summary>
        ProbeCreated,
        /// <summary>The watched directory is replaced.</summary>
        Replaced,
        /// <summary>A new directory is created in the replacement.</summary>
        LaterCreated,
        /// <summary>The probe is finished.</summary>
        Complete,
    }

    /// <summary>Replaces an expanded watched child and observes a later change in its replacement.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool OriginalWatch, bool Replacement, bool ReplacementWatch) ExerciseFolderRootTreeReplacement(string parent)
    {
        var (root, child, staged) = CreateReplacementDirectories(parent);
        var probe = Path.Combine(child, "probe");
        var replacement = Path.Combine(child, "replacement");
        var later = Path.Combine(child, "later");
        var retired = Path.Combine(parent, "replacement-retired");
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = root, AddToRecent = false };
        var stage = ReplacementStage.Initial;
        var originalWatch = false;
        var sawReplacement = false;
        var replacementWatch = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Folder tree replacement stalled at stage {stage}, folder {CurrentFolder(window)}.");
            }

            if (message || tick < SelectionTick)
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            if (tree == 0)
            {
                return;
            }

            if (stage == ReplacementStage.Initial && CurrentFolder(window) == root && ExpandReplacementChild(tree, child))
            {
                stage = ReplacementStage.Expanded;
            }
            else if (stage == ReplacementStage.Expanded && IsExpanded(tree, "0:0") && TreeRowFolder(tree, ReplacementFirstRow) == Path.Combine(child, "original"))
            {
                _ = Directory.CreateDirectory(probe);
                stage = ReplacementStage.ProbeCreated;
            }
            else if (stage == ReplacementStage.ProbeCreated && TreeRowFolder(tree, ReplacementSecondRow) == probe)
            {
                originalWatch = true;
                Directory.Move(child, retired);
                Directory.Move(staged, child);
                stage = ReplacementStage.Replaced;
            }
            else if (stage == ReplacementStage.Replaced && IsExpanded(tree, "0:0") && TreeRowFolder(tree, ReplacementFirstRow) == replacement && TreeRowFolder(tree, ReplacementSecondRow) is null)
            {
                sawReplacement = true;
                _ = Directory.CreateDirectory(later);
                stage = ReplacementStage.LaterCreated;
            }
            else if (stage == ReplacementStage.LaterCreated && TreeRowFolder(tree, ReplacementFirstRow) == later && TreeRowFolder(tree, ReplacementSecondRow) == replacement)
            {
                replacementWatch = true;
                NativeMethods.Respond(window, Cancel);
                stage = ReplacementStage.Complete;
            }
        });
        return (result, originalWatch, sawReplacement, replacementWatch);
    }

    /// <summary>Expands the root and watched child when the latter is available.</summary>
    /// <param name="tree">The GTK tree view.</param>
    /// <param name="child">The watched child path.</param>
    /// <returns>Whether the child was available to expand.</returns>
    private static bool ExpandReplacementChild(nint tree, string child)
    {
        ExpandReplacementRow(tree, "0");
        if (TreeRowFolder(tree, "0:0") != child)
        {
            return false;
        }

        ExpandReplacementRow(tree, "0:0");
        return true;
    }

    /// <summary>Creates the original and staged replacement directories.</summary>
    /// <param name="parent">The temporary parent directory.</param>
    /// <returns>The root, watched child and staged replacement paths.</returns>
    private static (string Root, string Child, string Staged) CreateReplacementDirectories(string parent)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, "replacement-root")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        _ = Directory.CreateDirectory(Path.Combine(child, "original"));
        var staged = Directory.CreateDirectory(Path.Combine(parent, "replacement-staged")).FullName;
        _ = Directory.CreateDirectory(Path.Combine(staged, "replacement"));
        return (root, child, staged);
    }

    /// <summary>Checks the native replacement and watch observations.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFolderRootTreeReplacement((bool? Result, bool OriginalWatch, bool Replacement, bool ReplacementWatch) observed)
    {
        await Assert.That(observed.OriginalWatch).IsTrue();
        await Assert.That(observed.Replacement).IsTrue();
        await Assert.That(observed.ReplacementWatch).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }

    /// <summary>Expands a row without changing the chooser selection.</summary>
    /// <param name="tree">The GTK tree view.</param>
    /// <param name="value">The GTK row path.</param>
    private static void ExpandReplacementRow(nint tree, string value)
    {
        var path = NativeMethods.TreePath(value);
        try
        {
            _ = NativeMethods.ExpandTreeRow(tree, path, 0);
        }
        finally
        {
            NativeMethods.FreeTreePath(path);
        }
    }
}
