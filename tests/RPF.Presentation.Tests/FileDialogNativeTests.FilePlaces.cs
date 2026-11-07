// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Verifies custom-place parent traversal for file choosers.</summary>
    /// <param name="root">The test directory.</param>
    /// <param name="input">A path traversing a symbolic link and parent component.</param>
    /// <param name="expected">The actual filesystem destination.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFileDialogPlaceTraversal(string root, string input, string expected)
    {
        foreach (CommonItemDialog model in new CommonItemDialog[] { new OpenFileDialog(), new SaveFileDialog() })
        {
            model.AddToRecent = false;
            model.CustomPlaces.Add(new(input));
            model.CustomPlaces.Add(new(Path.Combine(root, "absent", "..", FirstPlaceName)));
            var finalLink = Path.Combine(root, "alias");
            model.CustomPlaces.Add(new(finalLink));
            using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null], null)!;
            var chooser = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            await Assert.That(ReadShortcutFolders(chooser)).IsEquivalentTo(new[] { expected, finalLink }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
    }
}
