// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks native string boundaries in folder hints under Native AOT.</summary>
public sealed class FolderHintStringsAotTests
{
    /// <summary>Root and custom-place preparation ignore text after the first NUL.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootAndPlaceUseNativePrefix()
    {
        const int timeoutSeconds = 10;
        var root = Path.GetTempPath();
        var input = $"{root}\0\uD800";
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, root: input);
        await Assert.That(snapshot.AnchorRoot(input)).IsEqualTo(root);
        var place = new FolderDialogPlaceSnapshot(Guid.Empty, input, null);
        await Assert.That(FolderDialogPlaces.ResolveCancellable(place, root, null, static () => false)).IsEqualTo(root);
        using var probe = new GtkFolderCustomPlacesProbe([new FileDialogCustomPlace(input)], directoryExists: static _ => true);
        string[]? paths = null;
        await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out paths), TimeSpan.FromSeconds(timeoutSeconds))).IsTrue();
        await Assert.That(paths?.Length).IsEqualTo(1);
        await Assert.That(paths?[0]).IsEqualTo(root);
    }
}
