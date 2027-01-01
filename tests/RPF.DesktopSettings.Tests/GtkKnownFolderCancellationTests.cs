// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using Microsoft.Win32;

namespace RPF.DesktopSettings.Tests;

/// <summary>Checks the boundaries between native and managed shortcut lookups.</summary>
public sealed class GtkKnownFolderCancellationTests
{
    /// <summary>Lookup cancellation prevents later fallbacks, including a second profile query.</summary>
    /// <param name="stopAfter">The number of lookups before the owner closes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    public async Task CancelledFallbackStopsAtCurrentLookup(int stopAfter)
    {
        var calls = 0;
        var path = Path.Combine(Path.GetTempPath(), "independent");
        var profile = Path.Combine(Path.GetTempPath(), "profile");
        var result = GtkKnownFolders.ResolveWithLookups(
            FileDialogCustomPlaces.Music.KnownFolder,
            null,
            new(
                folder =>
                {
                    calls++;
                    return folder == Environment.SpecialFolder.UserProfile ? profile : path;
                },
                Home: () =>
                {
                    calls++;
                    return null;
                },
                Directory: _ =>
                {
                    calls++;
                    return (false, null);
                },
                EnvironmentOverride: _ =>
                {
                    calls++;
                    return (false, null);
                },
                IsCancelled: () => calls >= stopAfter));

        await Assert.That(result).IsNull();
        await Assert.That(calls).IsEqualTo(stopAfter);
    }

    /// <summary>Configured directories and environment overrides stop before the home check.</summary>
    /// <param name="configured">Whether GLib returns a configured folder.</param>
    /// <param name="duringHome">Whether cancellation occurs inside the final home lookup.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task CancelledDirectoryDoesNotReachTheNextLookup(bool configured, bool duringHome)
    {
        var cancelled = false;
        var homeRead = false;
        var folder = Path.GetTempPath();
        var result = GtkKnownFolders.ResolveWithLookups(
            FileDialogCustomPlaces.Desktop.KnownFolder,
            null,
            new(
                static _ => throw new InvalidOperationException("Unexpected managed fallback."),
                Home: () =>
                {
                    homeRead = true;
                    cancelled = true;
                    return Path.Combine(folder, "home");
                },
                Directory: _ =>
                {
                    cancelled = configured && !duringHome;
                    return (configured, folder);
                },
                EnvironmentOverride: _ =>
                {
                    cancelled = !duringHome;
                    return (true, folder);
                },
                IsCancelled: () => cancelled));

        await Assert.That(result).IsNull();
        await Assert.That(homeRead).IsEqualTo(duringHome);
    }

    /// <summary>A Downloads lookup can close the owner before the home query.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelledDownloadsSkipsHome()
    {
        var cancelled = false;
        var result = GtkKnownFolders.ResolveWithLookups(
            new("374DE290-123F-4565-9164-39C4925E467B"),
            null,
            new(
                static _ => throw new InvalidOperationException("Unexpected profile lookup."),
                Downloads: () =>
                {
                    cancelled = true;
                    return Path.GetTempPath();
                },
                IsCancelled: () => cancelled));

        await Assert.That(cancelled).IsTrue();
        await Assert.That(result).IsNull();
    }

    /// <summary>Open choosers accept independent locations and omit XDG directories disabled at home.</summary>
    /// <param name="disabled">Whether both XDG entries point at the home directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActiveLookupHonorsConfiguredFolders(bool disabled)
    {
        var home = Path.Combine(Path.GetTempPath(), "profile");
        var path = disabled ? home : Path.Combine(Path.GetTempPath(), "independent");
        var downloads = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        var lookups = new GtkKnownFolders.Lookups(
            folder => folder == Environment.SpecialFolder.UserProfile ? home : path,
            Downloads: () => path,
            Home: () => home,
            Directory: static _ => (false, null),
            EnvironmentOverride: _ => (true, path),
            IsCancelled: static () => false);
        var expected = disabled ? null : path;
        await Assert.That(GtkKnownFolders.ResolveWithLookups(downloads, null, lookups)).IsEqualTo(expected);
        await Assert.That(GtkKnownFolders.ResolveWithLookups(FileDialogCustomPlaces.Music.KnownFolder, null, lookups)).IsEqualTo(expected);
        await Assert.That(GtkKnownFolders.ResolveWithLookups(FileDialogCustomPlaces.Contacts.KnownFolder, null, lookups)).IsEqualTo(Path.Combine(home, "Contacts"));
        var managed = lookups with { Home = static () => null, EnvironmentOverride = static _ => (false, null) };
        await Assert.That(GtkKnownFolders.ResolveWithLookups(FileDialogCustomPlaces.Music.KnownFolder, null, managed)).IsEqualTo(expected);
    }

    /// <summary>Cancelled profile queries discard the result even if the directory exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelledContactsDoesNotExposeProfile()
    {
        var cancelled = false;
        var result = GtkKnownFolders.ResolveWithLookups(
            FileDialogCustomPlaces.Contacts.KnownFolder,
            null,
            new(
                static _ => throw new InvalidOperationException("Unexpected profile lookup."),
                Home: () =>
                {
                    cancelled = true;
                    return Path.GetTempPath();
                },
                IsCancelled: () => cancelled));

        await Assert.That(cancelled).IsTrue();
        await Assert.That(result).IsNull();
    }
}
