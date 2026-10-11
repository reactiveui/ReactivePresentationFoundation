// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks the Unix Contacts shortcut convention in both folder-dialog paths.</summary>
public sealed class ContactsKnownFolderTests
{
    /// <summary>Maximum time allowed for a shortcut worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Both backends offer an existing profile Contacts directory and omit a missing one.</summary>
    /// <param name="exists">Whether the profile has a Contacts directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContactsUsesExistingProfileDirectory(bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-contacts-place-");
        try
        {
            var contacts = Path.Combine(root.FullName, "Contacts");
            if (exists)
            {
                _ = Directory.CreateDirectory(contacts);
            }

            var requested = Environment.SpecialFolder.Desktop;
            string GetFolder(Environment.SpecialFolder folder)
            {
                requested = folder;
                return root.FullName;
            }

            var id = FileDialogCustomPlaces.Contacts.KnownFolder;
            var path = GtkKnownFolders.ResolveCore(id, null, GetFolder);
            await Assert.That(requested).IsEqualTo(Environment.SpecialFolder.UserProfile);
            await Assert.That(path).IsEqualTo(contacts);
            using var probe = new GtkFolderCustomPlacesProbe(
                [FileDialogCustomPlaces.Contacts],
                resolvePlace: (knownFolder, literal) => GtkKnownFolders.ResolveCore(knownFolder, literal, GetFolder),
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            string[]? gtkPlaces = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out gtkPlaces), Timeout)).IsTrue();
            var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
            var cocoaPlace = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, GetFolder);
            await Assert.That(gtkPlaces?.Length).IsEqualTo(exists ? 1 : 0);
            if (exists)
            {
                await Assert.That(gtkPlaces![0]).IsEqualTo(contacts);
            }

            await Assert.That(cocoaPlace).IsEqualTo(exists ? contacts : null);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An unavailable or relative profile never turns Contacts into a relative shortcut.</summary>
    /// <param name="profile">The unavailable or relative profile path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("relative")]
    public async Task UnusableProfileDoesNotCreateRelativeContactsPath(string profile)
    {
        var id = FileDialogCustomPlaces.Contacts.KnownFolder;
        var gtkPath = GtkKnownFolders.ResolveCore(id, null, _ => profile);
        var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
        var cocoaPath = FolderDialogPlaces.ResolveCancellable(snapshot, Path.GetTempPath(), null, static () => false, _ => profile);
        await Assert.That(gtkPath).IsEqualTo(string.Empty);
        await Assert.That(cocoaPath).IsNull();
    }
}
