// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks that a file dialog's root guides navigation without confining it.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFileRootParity()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-file-root-");
        try
        {
            var root = Directory.CreateDirectory(Path.Combine(parent.FullName, "root")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root, "child"));
            var outside = Directory.CreateDirectory(Path.Combine(parent.FullName, "outside")).FullName;
            var file = Path.Combine(outside, "outside.txt");
            File.Create(file).Dispose();
            foreach (var saving in new[] { false, true })
            {
                var outsideStart = ExerciseFileRoot(saving, root, outside, file, startOutside: true);
                var insideStart = ExerciseFileRoot(saving, root, outside, file, startOutside: false);
                await VerifyFileRootResult(outsideStart, file);
                await VerifyFileRootResult(insideStart, file);
            }
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    /// <summary>Checks the observed native file-dialog result.</summary>
    /// <param name="result">The recorded result.</param>
    /// <param name="file">The outside file.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFileRootResult((bool? Accepted, bool Initial, bool Tree, bool Navigated, string Name) result, string file)
    {
        await Assert.That(result.Initial).IsTrue();
        await Assert.That(result.Tree).IsTrue();
        await Assert.That(result.Navigated).IsTrue();
        await Assert.That(result.Accepted).IsTrue();
        await Assert.That(result.Name).IsEqualTo(file);
    }

    /// <summary>Drives a native file chooser from inside or outside its tree root.</summary>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <param name="root">The navigation-tree root.</param>
    /// <param name="outside">The folder outside that root.</param>
    /// <param name="file">The existing outside file.</param>
    /// <param name="startOutside">Whether the initial folder is outside the root.</param>
    /// <returns>The observed behavior.</returns>
    private static (bool? Accepted, bool Initial, bool Tree, bool Navigated, string Name) ExerciseFileRoot(bool saving, string root, string outside, string file, bool startOutside)
    {
        FileDialog dialog = saving ? new SaveFileDialog { OverwritePrompt = false } : new OpenFileDialog();
        dialog.RootDirectory = root;
        dialog.InitialDirectory = startOutside ? outside : root;
        dialog.AddToRecent = false;
        var observation = new FileRootObservation(startOutside ? outside : root, Path.Combine(root, "child"), outside, file);
        var accepted = Drive(() => dialog.ShowDialog(), observation.Step);
        return (accepted, observation.Initial, observation.Tree, observation.Navigated, dialog.FileName);
    }

    /// <summary>Tracks native startup, tree presence and navigation.</summary>
    /// <param name="initial">The requested initial directory.</param>
    /// <param name="child">A child in the root tree.</param>
    /// <param name="outside">The target outside directory.</param>
    /// <param name="file">The file to select.</param>
    private sealed class FileRootObservation(string initial, string child, string outside, string file)
    {
        /// <summary>The stage that waits for navigation outside the root.</summary>
        private const int AwaitingOutside = 2;

        /// <summary>Tracks navigation from the initial folder through the tree.</summary>
        private int _stage;

        /// <summary>Gets whether the chooser displayed its initial folder.</summary>
        internal bool Initial { get; private set; }

        /// <summary>Gets whether the root tree was installed.</summary>
        internal bool Tree { get; private set; }

        /// <summary>Gets whether the chooser reached the outside folder.</summary>
        internal bool Navigated { get; private set; }

        /// <summary>Advances native chooser automation.</summary>
        /// <param name="window">The GTK chooser.</param>
        /// <param name="message">Whether the window is a message.</param>
        /// <param name="tick">The current automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            var current = CurrentFolder(window);
            if (_stage == 0)
            {
                Initial = current == initial;
                var tree = FindRootTree(NativeMethods.ExtraWidget(window));
                if (!Initial || tree == 0)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                ExpandAndSelect(tree, "0", "0:0");
                Tree = TreeRowFolder(tree, "0:0") == child;
                if (Tree)
                {
                    _stage = 1;
                }

                return;
            }

            if (_stage == 1)
            {
                if (current != child)
                {
                    return;
                }

                _stage = AwaitingOutside;
                _ = NativeMethods.SetCurrentFolder(window, outside);
                return;
            }

            if (current != outside)
            {
                return;
            }

            Navigated = true;
            _ = Call("SetFileName", window, file);
            NativeMethods.Respond(window, Accept);
        }
    }
}
