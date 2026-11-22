// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot;

/// <summary>Checks the Windows profile known-folder identifier in both Unix dialog paths.</summary>
public sealed class ProfileKnownFolderTests
{
    /// <summary>The maximum time allowed for a shortcut worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Both backends offer the configured profile only when it exists.</summary>
    /// <param name="exists">Whether the configured profile exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ProfileUsesConfiguredExistingDirectory(bool exists)
    {
        var root = Directory.CreateTempSubdirectory("rpf-profile-place-");
        try
        {
            var profile = Path.Combine(root.FullName, "profile");
            if (exists)
            {
                _ = Directory.CreateDirectory(profile);
            }

            var requested = Environment.SpecialFolder.Desktop;
            string GetFolder(Environment.SpecialFolder folder)
            {
                requested = folder;
                return profile;
            }

            var id = new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173");
            await Assert.That(GtkKnownFolders.ResolveCore(id, null, GetFolder)).IsEqualTo(profile);
            await Assert.That(requested).IsEqualTo(Environment.SpecialFolder.UserProfile);
            using var probe = new GtkFolderCustomPlacesProbe(
                [new FileDialogCustomPlace(id)],
                resolvePlace: (knownFolder, literal) => GtkKnownFolders.ResolveCore(knownFolder, literal, GetFolder),
                useCapturedDirectory: true,
                capturedDirectory: root.FullName);
            string[]? gtkPlaces = null;
            await Assert.That(SpinWait.SpinUntil(() => probe.TryTake(out gtkPlaces), Timeout)).IsTrue();
            var snapshot = new FolderDialogPlaceSnapshot(id, null, null);
            var cocoaPlace = FolderDialogPlaces.ResolveCancellable(snapshot, root.FullName, null, static () => false, GetFolder);
            await Assert.That(requested).IsEqualTo(Environment.SpecialFolder.UserProfile);
            await Assert.That(gtkPlaces?.Length).IsEqualTo(exists ? 1 : 0);
            if (exists)
            {
                await Assert.That(gtkPlaces![0]).IsEqualTo(profile);
            }

            await Assert.That(cocoaPlace).IsEqualTo(exists ? profile : null);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An unusable native home does not fall back to a different managed path.</summary>
    /// <param name="contacts">Whether to resolve Contacts instead of the profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidNativeHomeDoesNotUseManagedAlias(bool contacts)
    {
        var id = contacts ? FileDialogCustomPlaces.Contacts.KnownFolder : new Guid("5E6C858F-0E22-4760-9AFE-EA3317B67173");
        var alias = Path.Combine(Path.GetTempPath(), "replacement-profile");
        var fallbackCalls = 0;
        string GetFolder(Environment.SpecialFolder folder)
        {
            fallbackCalls += (int)folder + 1;
            return alias;
        }

        var result = GtkKnownFolders.ResolveCore(id, null, GetFolder, getHome: static () => null);
        await Assert.That(result).IsNull();
        result = GtkKnownFolders.ResolveCore(id, null, GetFolder, getHome: static () => "relative");
        await Assert.That(result).IsNull();
        result = GtkKnownFolders.ResolveCore(id, null, GetFolder, getHome: () => alias);
        await Assert.That(result).IsEqualTo(contacts ? Path.Combine(alias, "Contacts") : alias);
        await Assert.That(fallbackCalls).IsEqualTo(0);
    }
}
