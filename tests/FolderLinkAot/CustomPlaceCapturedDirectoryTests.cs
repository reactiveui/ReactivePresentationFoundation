// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks a shortcut prepared after the chooser's startup directory was captured.</summary>
public sealed class CustomPlaceCapturedDirectoryTests
{
    /// <summary>The maximum time allowed for the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Bare names use the supplied desktop even when preparation starts later.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredPreparationUsesDesktopDirectory()
    {
        var root = Directory.CreateTempSubdirectory("rpf-deferred-place-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child")).FullName;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace("child")],
                (knownFolder, path) => knownFolder == FileDialogCustomPlaces.Desktop.KnownFolder ? root.FullName : path,
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            string[] paths = [];
            var ready = SpinWait.SpinUntil(() => probe.TryTake(out paths), Timeout);
            await Assert.That(ready).IsTrue();
            await Assert.That(paths.SequenceEqual([child])).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks real rooted-parent lookup ordering through the AOT-linked implementations.</summary>
    /// <param name="mode">The fixture's parent availability.</param>
    /// <param name="expected">The expected result category.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("missing-first", 0)]
    [Arguments("missing-second", 0)]
    [Arguments("existing", -1)]
    [Arguments("control", 1)]
    public async Task RootedParentLookupUsesRealFilesystem(string mode, int expected)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("This fixture uses Unix literal backslash and colon names.");
            return;
        }

        using var adapter = new RootedFilesystemBenchmarkAdapter(mode);
        await Assert.That(adapter.RunShared()).IsEqualTo(expected);
        await Assert.That(adapter.RunGtk()).IsEqualTo(expected);
    }
}
