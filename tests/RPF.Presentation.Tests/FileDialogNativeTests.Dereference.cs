// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Changes the link option in a veto and shows the same dialog again.</summary>
    /// <param name="parent">The owned temporary directory.</param>
    /// <param name="initial">The option used for the first presentation.</param>
    /// <returns>The paths observed in each acceptance callback and the final results.</returns>
    private static (bool? FirstResult, bool? NextResult, string[] Paths, string Link, string Target) ObserveDereferenceMutation(string parent, bool initial)
    {
        var root = Directory.CreateDirectory(Path.Combine(parent, $"link-option-{Guid.NewGuid():N}")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(root, "target")).FullName;
        var link = Path.Combine(root, "link");
        _ = Directory.CreateSymbolicLink(link, target);
        var dialog = new OpenFolderDialog { InitialDirectory = root, DereferenceLinks = initial, AddToRecent = false };
        List<string> observed = [];
        dialog.FolderOk += (_, args) =>
        {
            observed.Add(dialog.FolderName);
            if (observed.Count != 1)
            {
                return;
            }

            dialog.DereferenceLinks = !initial;
            args.Cancel = true;
        };
        var first = Drive(() => dialog.ShowDialog(), (window, _, tick) => SelectFolderWhenLoaded(window, tick, link));
        var next = Drive(() => dialog.ShowDialog(), (window, _, tick) => SelectFolderWhenLoaded(window, tick, link));
        return (first, next, [.. observed], link, target);
    }

    /// <summary>Checks that a veto cannot change a native picker's captured link option.</summary>
    /// <param name="result">The observed presentations.</param>
    /// <param name="initial">The original link option.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDereferenceMutation(
        (bool? FirstResult, bool? NextResult, string[] Paths, string Link, string Target) result,
        bool initial)
    {
        const int expectedObservations = 3;
        await Assert.That(result.FirstResult).IsTrue();
        await Assert.That(result.NextResult).IsTrue();
        await Assert.That(result.Paths.Length).IsEqualTo(expectedObservations);
        await Assert.That(result.Paths[0]).IsEqualTo(initial ? result.Target : result.Link);
        await Assert.That(result.Paths[1]).IsEqualTo(initial ? result.Target : result.Link);
        await Assert.That(result.Paths[2]).IsEqualTo(initial ? result.Link : result.Target);
    }

    /// <summary>Checks both initial link-option settings.</summary>
    /// <param name="results">The two native observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyDereferenceMutations(
        ((bool? FirstResult, bool? NextResult, string[] Paths, string Link, string Target) On,
         (bool? FirstResult, bool? NextResult, string[] Paths, string Link, string Target) Off) results)
    {
        await VerifyDereferenceMutation(results.On, true);
        await VerifyDereferenceMutation(results.Off, false);
    }
}
