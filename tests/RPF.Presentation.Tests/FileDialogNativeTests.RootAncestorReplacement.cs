// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The new directory shown after replacement.</summary>
    private const string AncestorReplacementName = "replacement";

    /// <summary>Tracks observation of a replaced ancestor or symbolic-link target.</summary>
    private enum AncestorReplacementStage
    {
        /// <summary>The tree has not yet been expanded.</summary>
        Initial,
        /// <summary>The original contents are being observed.</summary>
        Expanded,
        /// <summary>A change to the original directory has been requested.</summary>
        ProbeCreated,
        /// <summary>The directory was replaced.</summary>
        Replaced,
        /// <summary>A change to the replacement has been requested.</summary>
        LaterCreated,
        /// <summary>The scenario has completed.</summary>
        Complete,
    }

    /// <summary>Optionally substitutes a statx stub in an isolated test process.</summary>
    /// <param name="folder">An existing path used to verify the substitution.</param>
    /// <returns>Whether the helper reports unsupported when the stub is requested.</returns>
    private static bool ConfigureIdentityStub(string folder)
    {
        var path = Environment.GetEnvironmentVariable("RPF_STATX_STUB");
        if (string.IsNullOrEmpty(path))
        {
            return true;
        }

        var handle = NativeLibrary.Load(path);
        var assembly = typeof(OpenFolderDialog).Assembly;
        NativeLibrary.SetDllImportResolver(assembly, (name, _, _) => string.Equals(name, "libc", StringComparison.Ordinal) ? handle : 0);
        var type = assembly.GetType("Microsoft.Win32.GtkFolderIdentity", throwOnError: true)!;
        var method = type.GetMethod("Get", BindingFlags.NonPublic | BindingFlags.Static)!;
        object?[] arguments = [folder, null];
        return string.Equals(method.Invoke(null, arguments)?.ToString(), "Unsupported", StringComparison.Ordinal);
    }

    /// <summary>Replaces the root's parent, or the directory targeted by a root symbolic link.</summary>
    /// <param name="parent">The stable temporary directory.</param>
    /// <param name="targetLink">Whether the root is a symbolic link to the replaced directory.</param>
    /// <returns>The native observations.</returns>
    private static (bool? Result, bool OriginalWatch, bool Replaced, bool Watched) ExerciseRootAncestorReplacement(string parent, bool targetLink)
    {
        var (scenario, root, physicalRoot, replacedDirectory, staged) = CreateAncestorReplacementDirectories(parent, targetLink);
        var retired = Path.Combine(scenario, "retired");
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = scenario, AddToRecent = false };
        var stage = AncestorReplacementStage.Initial;
        var originalWatch = false;
        var replacement = false;
        var watched = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (tick >= RefreshTimeoutTick)
            {
                throw new InvalidOperationException($"Root {(targetLink ? "target" : "parent")} replacement stalled at stage {stage}.");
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

            if (stage == AncestorReplacementStage.Initial)
            {
                ExpandRoot(tree);
                stage = AncestorReplacementStage.Expanded;
            }
            else if (stage == AncestorReplacementStage.Expanded && TreeRowFolder(tree, "0:0") == Path.Combine(root, "original"))
            {
                _ = Directory.CreateDirectory(Path.Combine(physicalRoot, "probe"));
                stage = AncestorReplacementStage.ProbeCreated;
            }
            else if (stage == AncestorReplacementStage.ProbeCreated && TreeRowFolder(tree, "0:1") == Path.Combine(root, "probe"))
            {
                originalWatch = true;
                Directory.Move(replacedDirectory, retired);
                Directory.Move(staged, replacedDirectory);
                stage = AncestorReplacementStage.Replaced;
            }
            else if (stage == AncestorReplacementStage.Replaced && TreeRowFolder(tree, "0:0") == Path.Combine(root, AncestorReplacementName) && TreeRowFolder(tree, "0:1") is null)
            {
                replacement = true;
                _ = Directory.CreateDirectory(Path.Combine(physicalRoot, "later"));
                _ = Directory.CreateDirectory(Path.Combine(targetLink ? retired : Path.Combine(retired, "root"), "obsolete"));
                stage = AncestorReplacementStage.LaterCreated;
            }
            else if (stage == AncestorReplacementStage.LaterCreated && TreeRowFolder(tree, "0:0") == Path.Combine(root, "later") &&
                     TreeRowFolder(tree, "0:1") == Path.Combine(root, AncestorReplacementName) && TreeRowFolder(tree, "0:2") is null)
            {
                watched = true;
                NativeMethods.Respond(window, Cancel);
                stage = AncestorReplacementStage.Complete;
            }
        });
        return (result, originalWatch, replacement, watched);
    }

    /// <summary>Creates the original and staged directory structures for the replacement probe.</summary>
    /// <param name="parent">The stable temporary directory.</param>
    /// <param name="targetLink">Whether the root is a symbolic link.</param>
    /// <returns>The scenario, lexical root, physical root, replacement and staged paths.</returns>
    private static (string Scenario, string Root, string PhysicalRoot, string Replaced, string Staged) CreateAncestorReplacementDirectories(string parent, bool targetLink)
    {
        var scenario = Directory.CreateDirectory(Path.Combine(parent, targetLink ? "target-replacement" : "parent-replacement")).FullName;
        var replaced = Path.Combine(scenario, "watched");
        var root = targetLink ? Path.Combine(scenario, "link") : Path.Combine(replaced, "root");
        var physicalRoot = targetLink ? replaced : Path.Combine(replaced, "root");
        var staged = Path.Combine(scenario, "staged");
        var stagedRoot = targetLink ? staged : Path.Combine(staged, "root");
        _ = Directory.CreateDirectory(Path.Combine(physicalRoot, "original"));
        _ = Directory.CreateDirectory(Path.Combine(stagedRoot, AncestorReplacementName));
        if (targetLink)
        {
            _ = Directory.CreateSymbolicLink(root, replaced);
        }

        return (scenario, root, physicalRoot, replaced, staged);
    }

    /// <summary>Verifies a replacement was reconciled and subsequent changes were watched.</summary>
    /// <param name="observed">The native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootAncestorReplacement((bool? Result, bool OriginalWatch, bool Replaced, bool Watched) observed)
    {
        await Assert.That(observed.OriginalWatch).IsTrue();
        await Assert.That(observed.Replaced).IsTrue();
        await Assert.That(observed.Watched).IsTrue();
        await Assert.That(observed.Result).IsFalse();
    }
}
