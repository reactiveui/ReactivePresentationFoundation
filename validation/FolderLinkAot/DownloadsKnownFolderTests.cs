// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.FolderLinkAot;

/// <summary>Checks the GTK mapping for the Windows Downloads known-folder identifier.</summary>
public sealed class DownloadsKnownFolderTests
{
    /// <summary>The maximum time allowed for a shortcut worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>An absolute configured directory is installed only when it exists.</summary>
    /// <param name="exists">Whether the configured directory exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DownloadsUsesConfiguredExistingDirectory(bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-downloads-place-");
        try
        {
            var downloads = Path.Combine(root.FullName, "My Downloads");
            if (exists)
            {
                _ = Directory.CreateDirectory(downloads);
            }

            var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
            string? Resolve(Guid knownFolder, string? literal) =>
                GtkKnownFolders.ResolveCore(knownFolder, literal, static _ => string.Empty, () => downloads);
            await Assert.That(Resolve(id, null)).IsEqualTo(downloads);
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(id)],
                resolvePlace: Resolve,
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            string[]? places = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out places), Timeout)).IsTrue();
            await Assert.That(places?.Length).IsEqualTo(exists ? 1 : 0);
            if (exists)
            {
                await Assert.That(places![0]).IsEqualTo(downloads);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Missing or relative settings do not become shortcuts in the current directory.</summary>
    /// <param name="configured">The unusable configured value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("relative")]
    public async Task UnusableDownloadsDirectoryIsOmitted(string? configured)
    {
        var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        var resolved = GtkKnownFolders.ResolveCore(id, null, static _ => string.Empty, () => configured);
        await Assert.That(resolved).IsNull();
    }
}
