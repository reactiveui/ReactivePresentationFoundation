// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Checks Unix filesystem traversal for GTK custom places.</summary>
public sealed partial class GtkFolderCustomPlacesProbeTests
{
    /// <summary>The child-directory name in the Unix fixtures.</summary>
    private const string UnixChildName = "child";

    /// <summary>Production resolution follows parent components through links and rejects missing ancestors.</summary>
    /// <param name="relative">Whether the descriptors are relative to the captured directory.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnixPathsFollowPhysicalParentsAndPreserveFinalLinks(bool relative)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix symbolic-link traversal requires a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-places-unix-");
        var originalDirectory = Environment.CurrentDirectory;
        try
        {
            var baseDirectory = Directory.CreateDirectory(Path.Combine(root.FullName, "base")).FullName;
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var inner = Directory.CreateDirectory(Path.Combine(physical, "inner")).FullName;
            var child = Directory.CreateDirectory(Path.Combine(physical, UnixChildName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(baseDirectory, UnixChildName));
            _ = Directory.CreateDirectory(Path.Combine(baseDirectory, "existing"));
            _ = Directory.CreateSymbolicLink(Path.Combine(baseDirectory, "link"), inner);
            var finalLink = Path.Combine(physical, "final-link");
            _ = Directory.CreateSymbolicLink(finalLink, child);
            Environment.CurrentDirectory = baseDirectory;
            string Place(string value) => relative ? value : Path.Combine(baseDirectory, value);
            using var probe = new GtkFolderCustomPlacesProbe([
                new FileDialogCustomPlace(Place("link/../child")),
                new FileDialogCustomPlace(Place("missing/../existing")),
                new FileDialogCustomPlace(Place("link/../final-link")),
                new FileDialogCustomPlace(Place("link/../child")),
            ]);

            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([child, finalLink, child], CollectionOrdering.Matching);
        }
        finally
        {
            Environment.CurrentDirectory = originalDirectory;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Relative production paths use the directory captured before worker execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixRelativePathUsesCapturedCurrentDirectory()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix symbolic-link traversal requires a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-gtk-places-cwd-");
        var originalDirectory = Environment.CurrentDirectory;
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var expected = Directory.CreateDirectory(Path.Combine(first, UnixChildName)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(second, UnixChildName));
            Environment.CurrentDirectory = first;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(UnixChildName)],
                (knownFolder, path) =>
                {
                    _ = knownFolder;
                    entered.Set();
                    _ = release.Wait(Timeout);
                    return path;
                });
            await Assert.That(entered.Wait(Timeout)).IsTrue();
            Environment.CurrentDirectory = second;
            release.Set();

            await Assert.That(await TakeAsync(probe)).IsEquivalentTo([expected], CollectionOrdering.Matching);
        }
        finally
        {
            release.Set();
            Environment.CurrentDirectory = originalDirectory;
            root.Delete(recursive: true);
        }
    }
}
