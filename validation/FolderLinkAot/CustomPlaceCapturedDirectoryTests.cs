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

    /// <summary>Relative paths use the supplied earlier directory even when preparation starts later.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredPreparationUsesCapturedDirectory()
    {
        var root = Directory.CreateTempSubdirectory("rpf-deferred-place-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, "child")).FullName;
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace("child")],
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
}
