// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks validated entry navigation and response ownership.</summary>
[NotInParallel]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1471", Justification = "GTK response codes and the wait deadline are pinned contract values.")]
public sealed class GtkFolderEntryActivationTests
{
    /// <summary>The child folder name used by the entry.</summary>
    private const string ChildName = "child";

    /// <summary>Entry activation navigates on success and reports failure when GTK rejects it.</summary>
    /// <param name="succeeds">Whether the simulated native request succeeds.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EntryActivationUsesValidatedNavigation(bool succeeds)
    {
        var root = Directory.CreateTempSubdirectory("rpf-entry-activation-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, ChildName)).FullName;
            string? requested = null;
            var entry = new GtkFolderNameEntry
            {
                Folder = root.FullName,
                Text = ChildName,
                EntryIntent = (1, 0, 0),
                ResolvedName = child,
                NavigationSucceeds = succeeds,
                OnNavigation = folder => requested = folder,
            };
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [root.FullName], false);
            await Assert.That(session.FilterResponse(2)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            var response = session.CompleteResponse();
            await Assert.That(requested).IsEqualTo(child);
            await Assert.That(response).IsEqualTo(succeeds ? (int?)null : 1);
            await Assert.That(session.AcceptedSelection).IsNull();
            await Assert.That(entry.TreeNavigation is not null).IsEqualTo(succeeds);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A cancellation emitted during a rejected navigation wins over the old response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantCancellationWinsOverRejectedNavigation()
    {
        var root = Directory.CreateTempSubdirectory("rpf-entry-cancel-");
        try
        {
            var child = Directory.CreateDirectory(Path.Combine(root.FullName, ChildName)).FullName;
            var entry = new GtkFolderNameEntry
            {
                Folder = root.FullName,
                Text = ChildName,
                EntryIntent = (1, 0, 0),
                ResolvedName = child,
                NavigationSucceeds = false,
            };
            using var session = new GtkFolderAcceptanceSession(0, entry, () => [root.FullName], false);
            entry.OnNavigation = folder =>
            {
                _ = session.FilterResponse(-6);
            };
            await Assert.That(session.FilterResponse(2)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(session.AcceptedSelection).IsNull();
            await Assert.That(entry.TreeNavigation).IsNull();
            await Assert.That(session.IsResponsePending()).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Waits for the validation worker to publish its result.</summary>
    /// <param name="session">The active session.</param>
    /// <returns>Whether the worker finished within the deadline.</returns>
    private static bool WaitUntilReady(GtkFolderAcceptanceSession session)
    {
        var pending = typeof(GtkFolderAcceptanceSession).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var gate = typeof(GtkFolderAcceptanceProbe).GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var ready = typeof(GtkFolderAcceptanceProbe).GetField("_ready", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return SpinWait.SpinUntil(
            () =>
            {
                var probe = pending.GetValue(session);
                if (probe is null)
                {
                    return false;
                }

                lock ((Lock)gate.GetValue(probe)!)
                {
                    return (bool)ready.GetValue(probe)!;
                }
            },
            TimeSpan.FromSeconds(10));
    }
}
