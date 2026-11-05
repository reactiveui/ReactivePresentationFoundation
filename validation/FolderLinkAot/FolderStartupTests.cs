// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Exercises portable Cocoa startup work under Native AOT.</summary>
public sealed class FolderStartupTests
{
    /// <summary>Delay between worker completion checks.</summary>
    private const int PollMilliseconds = 20;

    /// <summary>The shortcut directory name in the fixture.</summary>
    private const string PlaceName = "place";

    /// <summary>Maximum time to await the worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Anchors a relative navigation root against the captured directory in native code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesCapturedRootWithoutDynamicCode()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var directory = Path.GetFullPath(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, directory, root: PlaceName);
        await Assert.That(snapshot.ResolveRoot(PlaceName)).IsEqualTo(Path.Combine(directory, PlaceName));
    }

    /// <summary>Resolves an initial directory and a custom place without dynamic code.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesStartupWithoutDynamicCode()
    {
        await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
        var root = Directory.CreateTempSubdirectory("rpf-startup-aot-");
        var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
        var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
        var shortcut = Directory.CreateDirectory(Path.Combine(physical, PlaceName)).FullName;
        _ = Directory.CreateDirectory(Path.Combine(root.FullName, PlaceName));
        _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "alias"), deep);
        var shortcutInput = Path.Combine(root.FullName, "alias", "..", PlaceName);
        var client = Guid.NewGuid();
        var history = new FolderDialogHistory(new DialogClientStateStore(root.FullName, "folder-startup-aot"));
        history.Remember(client, [shortcut]);
        var snapshot = FolderDialogPreflightSnapshot.Capture(client, string.Empty, root.FullName, [new FileDialogCustomPlace(shortcutInput)]);
        using var preflight = new FolderDialogPreflight(snapshot, history);
        try
        {
            var start = Stopwatch.GetTimestamp();
            FolderDialogPreflightResult? result = null;
            while (Stopwatch.GetElapsedTime(start) < Timeout && !preflight.TryTake(out result))
            {
                await Task.Delay(PollMilliseconds);
            }

            await Assert.That(result is not null).IsTrue();
            await Assert.That(result!.InitialDirectory).IsEqualTo(shortcut);
            await Assert.That(result.Places.Length).IsEqualTo(1);
            await Assert.That(result.Places[0]).IsEqualTo(shortcut);
        }
        finally
        {
            preflight.Dispose();
            root.Delete(recursive: true);
        }
    }
}
