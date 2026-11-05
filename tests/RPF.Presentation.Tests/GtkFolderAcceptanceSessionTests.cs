// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises reentrant acceptance completion without native GTK objects.</summary>
[NotInParallel]
public sealed class GtkFolderAcceptanceSessionTests
{
    /// <summary>The affirmative response.</summary>
    private const int Accept = 1;

    /// <summary>Maximum time to wait for a validation worker.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A callback changing the revision during selection lookup invalidates completion.</summary>
    /// <param name="changeRevision">Whether the selection getter fires a callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompletionRechecksRevisionAfterNativeReads(bool changeRevision)
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-revision-");
        try
        {
            var entry = new GtkFolderNameEntry();
            var armed = false;
            List<string> Names()
            {
                if (armed && changeRevision)
                {
                    entry.Revision++;
                }

                return [folder.FullName];
            }

            using var session = new GtkFolderAcceptanceSession(0, entry, Names, false);
            await Assert.That(session.FilterResponse(Accept)).IsFalse();
            await Assert.That(WaitUntilReady(session)).IsTrue();
            armed = true;
            var response = session.CompleteResponse();
            await Assert.That(response).IsEqualTo(changeRevision ? null : Accept);
            await Assert.That(session.AcceptedSelection is not null).IsEqualTo(!changeRevision);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>An older completion must not consume a probe installed by a nested response.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionLeavesReentrantReplacementPending()
    {
        var folder = Directory.CreateTempSubdirectory("rpf-acceptance-nested-");
        try
        {
            var entry = new GtkFolderNameEntry();
            GtkFolderAcceptanceSession? session = null;
            var armed = false;
            var nested = false;
            List<string> Names()
            {
                if (armed && !nested)
                {
                    nested = true;
                    _ = session!.FilterResponse(Accept);
                    if (!WaitUntilReady(session))
                    {
                        throw new TimeoutException("The nested acceptance did not complete.");
                    }
                }

                return [folder.FullName];
            }

            using (session = new(0, entry, Names, false))
            {
                await Assert.That(session.FilterResponse(Accept)).IsFalse();
                await Assert.That(WaitUntilReady(session)).IsTrue();
                armed = true;
                await Assert.That(session.CompleteResponse()).IsNull();
                await Assert.That(nested).IsTrue();
                await Assert.That(session.CompleteResponse()).IsEqualTo(Accept);
                await Assert.That(session.AcceptedSelection![0]).IsEqualTo(folder.FullName);
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Waits until the session's current worker has published a result.</summary>
    /// <param name="session">The session under test.</param>
    /// <returns>Whether the worker completed in time.</returns>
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
            Timeout);
    }
}
