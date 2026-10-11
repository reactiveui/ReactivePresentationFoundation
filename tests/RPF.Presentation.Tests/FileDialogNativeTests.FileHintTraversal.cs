// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Verifies filesystem-aware parent traversal in file-dialog startup hints.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFileHintTraversal()
    {
        const string TargetName = "target";
        const string ExistingName = "existing.txt";
        const string AliasName = "alias";
        var root = Directory.CreateTempSubdirectory("rpf-file-hint-");
        try
        {
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
            var target = Directory.CreateDirectory(Path.Combine(physical, TargetName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, TargetName));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, AliasName), deep);
            var path = Path.Combine(root.FullName, AliasName, "..", TargetName);
            var missing = Path.Combine(root.FullName, "absent", "..", TargetName);
            var file = Path.Combine(target, ExistingName);
            File.Create(file).Dispose();
            foreach (var saving in new[] { false, true })
            {
                await Assert.That(ObserveFileHint(saving, path, string.Empty, string.Empty)).IsEqualTo(target);
                await Assert.That(ObserveFileHint(saving, missing, physical, string.Empty)).IsEqualTo(physical);
                await Assert.That(ObserveFileHint(saving, missing, path, string.Empty)).IsEqualTo(target);
                await Assert.That(ObserveFileHint(saving, root.FullName, string.Empty, Path.Combine(path, ExistingName))).IsEqualTo(target);
                await Assert.That(ObserveFileHint(saving, root.FullName, string.Empty, Path.Combine(AliasName, "..", TargetName, ExistingName))).IsEqualTo(target);
                await Assert.That(ObserveFileHint(saving, root.FullName, string.Empty, Path.Combine(missing, ExistingName))).IsEqualTo(root.FullName);
                await Assert.That(ObserveFileHint(saving, target, string.Empty, string.Empty, path)).IsEqualTo(target);
                await Assert.That(ObserveFileHint(saving, physical, string.Empty, string.Empty, missing)).IsEqualTo(physical);
                await Assert.That(ObserveFileHint(saving, string.Empty, string.Empty, string.Empty, path)).IsNotEqualTo(target);
                await Assert.That(ObserveFileRootTree(saving, physical, path)).IsEqualTo(target);
                await Assert.That(ObserveFileRootTree(saving, physical, missing)).IsNull();
                if (saving)
                {
                    await Assert.That(ObserveFileHint(true, root.FullName, string.Empty, Path.Combine(path, "new.txt"))).IsEqualTo(target);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Observes the root tree of a file chooser after startup.</summary>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <param name="initial">The initial directory.</param>
    /// <param name="root">The root hint.</param>
    /// <returns>The displayed tree root, or null when no tree was created.</returns>
    private static string? ObserveFileRootTree(bool saving, string initial, string root)
    {
        FileDialog dialog = saving ? new SaveFileDialog() : new OpenFileDialog();
        dialog.InitialDirectory = initial;
        dialog.RootDirectory = root;
        dialog.AddToRecent = false;
        string? observed = null;
        _ = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (tick < SelectionTick)
            {
                return;
            }

            var tree = FindRootTree(NativeMethods.ExtraWidget(window));
            observed = tree == 0 ? null : TreeRowFolder(tree, "0");
            NativeMethods.Respond(window, Cancel);
        });
        return observed;
    }

    /// <summary>Observes and cancels a file chooser after startup.</summary>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <param name="initial">The initial directory hint.</param>
    /// <param name="fallback">The default directory hint.</param>
    /// <param name="name">The initial file name.</param>
    /// <param name="navigationRoot">The optional navigation root.</param>
    /// <returns>The chooser's reported initial folder.</returns>
    private static string? ObserveFileHint(bool saving, string initial, string fallback, string name, string navigationRoot = "")
    {
        FileDialog dialog = saving ? new SaveFileDialog() : new OpenFileDialog();
        dialog.InitialDirectory = initial;
        dialog.DefaultDirectory = fallback;
        dialog.FileName = name;
        dialog.RootDirectory = navigationRoot;
        dialog.AddToRecent = false;
        string? folder = null;
        _ = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (tick < SelectionTick)
            {
                return;
            }

            folder = CurrentFolder(window);
            NativeMethods.Respond(window, Cancel);
        });
        return folder;
    }
}
