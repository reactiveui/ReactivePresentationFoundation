// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks the GTK mapping for the Windows Downloads known-folder identifier.</summary>
public sealed class DownloadsKnownFolderTests
{
    /// <summary>The maximum time allowed for a shortcut worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The Windows Downloads known-folder identifier.</summary>
    private static readonly Guid DownloadsId = new("374DE290-123F-4565-9164-39C4925E467B");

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

            var id = DownloadsId;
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
        var id = DownloadsId;
        var resolved = GtkKnownFolders.ResolveCore(id, null, static _ => string.Empty, () => configured);
        await Assert.That(resolved).IsNull();
    }

    /// <summary>XDG treats the home directory as a disabled Downloads directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HomeDirectoryDisablesDownloadsShortcut()
    {
        var home = Path.Combine(Path.GetTempPath(), "rpf-download-home");
        string? Resolve(string downloads) => GtkKnownFolders.ResolveCore(
            DownloadsId,
            null,
            static _ => string.Empty,
            () => downloads,
            () => home + Path.DirectorySeparatorChar);

        await Assert.That(Resolve(home)).IsNull();
        await Assert.That(Resolve(Path.Combine(home, "."))).IsNull();
        await Assert.That(Resolve(Path.Combine(home, "downloads", ".."))).IsNull();
        var child = Path.Combine(home, "Downloads");
        await Assert.That(Resolve(child)).IsEqualTo(child);
    }

    /// <summary>GLib paths cannot silently turn invalid bytes into another filename.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativePathsRejectInvalidUtf8()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("GLib path validation requires Linux.");
            return;
        }

        await Assert.That(GtkKnownFolders.ReadUtf8(0)).IsNull();
        await Assert.That(Decode([0x2f, 0x61, 0xc3, 0xa9, 0])).IsEqualTo("/aé");
        await Assert.That(Decode([0x2f, 0x61, 0xff, 0])).IsNull();
        await Assert.That(Decode([0x2f, 0xe2, 0x82, 0])).IsNull();
    }

    /// <summary>The Cocoa resolver installs an existing configured directory only.</summary>
    /// <param name="exists">Whether the configured directory exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CocoaUsesConfiguredExistingDirectory(bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-cocoa-downloads-");
        try
        {
            var downloads = Path.Combine(root.FullName, "Downloads");
            if (exists)
            {
                _ = Directory.CreateDirectory(downloads);
            }

            var id = DownloadsId;
            var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
            var result = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, getDownloads: () => downloads);
            await Assert.That(result).IsEqualTo(exists ? downloads : null);
            result = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, getDownloads: static () => "relative");
            await Assert.That(result).IsNull();
            result = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, getDownloads: static () => null);
            await Assert.That(result).IsNull();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Cancellation during native lookup discards its result before filesystem work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CocoaDiscardsResultAfterCancellation()
    {
        var id = DownloadsId;
        var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
        var cancelled = false;
        var resolved = false;
        string? GetDownloads()
        {
            cancelled = true;
            return Path.GetTempPath();
        }

        var result = FolderDialogPlaces.ResolveCancellable(
            snapshot,
            Path.GetTempPath(),
            null,
            () => cancelled,
            resolvePath: (_, _, _, _) =>
            {
                resolved = true;
                return Path.GetTempPath();
            },
            getDownloads: GetDownloads);
        await Assert.That(result).IsNull();
        await Assert.That(resolved).IsFalse();
    }

    /// <summary>Pins a NUL-terminated byte string for the native decoder.</summary>
    /// <param name="bytes">The bytes to decode.</param>
    /// <returns>The decoded path, or null.</returns>
    private static unsafe string? Decode(byte[] bytes)
    {
        fixed (byte* address = bytes)
        {
            return GtkKnownFolders.ReadUtf8((nint)address);
        }
    }
}
