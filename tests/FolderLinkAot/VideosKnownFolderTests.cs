// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks the Windows Videos known-folder identifier in both Unix folder-dialog paths.</summary>
public sealed class VideosKnownFolderTests
{
    /// <summary>The maximum time allowed for a shortcut worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Both backends use the configured Videos folder only when it exists.</summary>
    /// <param name="exists">Whether the configured folder exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VideosUsesConfiguredExistingDirectory(bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-videos-place-");
        try
        {
            var videos = Path.Combine(root.FullName, "My Videos");
            if (exists)
            {
                _ = Directory.CreateDirectory(videos);
            }

            var requested = Environment.SpecialFolder.Desktop;
            string GetFolder(Environment.SpecialFolder folder)
            {
                requested = folder;
                return videos;
            }

            var id = new Guid("18989B1D-99B5-455B-841C-AB7C74E4DDFC");
            await Assert.That(GtkKnownFolders.ResolveCore(id, null, GetFolder)).IsEqualTo(videos);
            await Assert.That(requested).IsEqualTo(Environment.SpecialFolder.MyVideos);
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(id)],
                resolvePlace: (knownFolder, literal) => GtkKnownFolders.ResolveCore(knownFolder, literal, GetFolder),
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            string[]? gtkPlaces = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out gtkPlaces), Timeout)).IsTrue();
            var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
            var cocoaPlace = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, GetFolder);
            await Assert.That(requested).IsEqualTo(Environment.SpecialFolder.MyVideos);
            await Assert.That(gtkPlaces?.Length).IsEqualTo(exists ? 1 : 0);
            if (exists)
            {
                await Assert.That(gtkPlaces![0]).IsEqualTo(videos);
            }

            await Assert.That(cocoaPlace).IsEqualTo(exists ? videos : null);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
