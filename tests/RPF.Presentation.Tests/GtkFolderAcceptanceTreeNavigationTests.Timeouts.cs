// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks deferred acceptance while a tree navigation is outstanding.</summary>
public sealed partial class GtkFolderAcceptanceTreeNavigationTests
{
    /// <summary>An interval beyond the bounded navigation wait.</summary>
    private static readonly TimeSpan ExpiredNavigationDelay = TimeSpan.FromSeconds(11);

    /// <summary>The bounded native-navigation wait after successful validation.</summary>
    private static readonly TimeSpan NavigationDelay = TimeSpan.FromSeconds(10);

    /// <summary>An interval just short of the bounded navigation wait.</summary>
    private static readonly TimeSpan UnexpiredNavigationDelay = TimeSpan.FromSeconds(9);

    /// <summary>The deadline for test-owned worker synchronization.</summary>
    private static readonly TimeSpan WorkerDeadline = TimeSpan.FromSeconds(5);

    /// <summary>A running filesystem check can outlive the navigation deadline without losing its response.</summary>
    /// <param name="cancel">Whether cancellation occurs while the filesystem callback is blocked.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BlockedFilesystemValidationPreservesResponseUntilCancelled(bool cancel)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var ownerThread = Environment.CurrentManagedThreadId;
        var workerThread = ownerThread;
        bool Exists(string target)
        {
            workerThread = Environment.CurrentManagedThreadId;
            started.Set();
            try
            {
                return release.Wait(WorkerDeadline) && Directory.Exists(target);
            }
            finally
            {
                finished.Set();
            }
        }

        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var clock = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, clock.GetTimestamp, target => new([target], false, Exists));
        try
        {
            await Assert.That(session.FilterResponse(1)).IsFalse();
            await Assert.That(started.Wait(WorkerDeadline)).IsTrue();
            await Assert.That(workerThread).IsNotEqualTo(ownerThread);
            clock.Advance(ExpiredNavigationDelay);
            await Assert.That(session.CompleteResponse()).IsNull();
            await Assert.That(entry.TreeNavigation).IsNotNull();
            entry.TreeCommitted = true;
            if (cancel)
            {
                await Assert.That(session.FilterResponse(Cancel)).IsTrue();
            }

            release.Set();
            await Assert.That(finished.Wait(WorkerDeadline)).IsTrue();
            if (cancel)
            {
                await Assert.That(session.CompleteResponse()).IsNull();
                await Assert.That(session.AcceptedSelection).IsNull();
            }
            else
            {
                await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
                await Assert.That(session.AcceptedSelection![0]).IsEqualTo(path);
            }
        }
        finally
        {
            release.Set();
            _ = finished.Wait(WorkerDeadline);
        }
    }

    /// <summary>A committed valid target survives slow validation and delayed native notifications.</summary>
    /// <param name="commitDuringValidation">Whether GTK commits before validation finishes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SlowValidationPreservesCommittedNavigation(bool commitDuringValidation)
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Advance(ExpiredNavigationDelay);
        entry.TreeCommitted = commitDuringValidation;
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(entry.TreeNavigation).IsNotNull();
        validation.Complete();
        if (!commitDuringValidation)
        {
            await Assert.That(session.CompleteResponse()).IsNull();
            validation.Advance(ExpiredNavigationDelay);
            entry.TreeCommitted = true;
        }

        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection!.Length).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection[0]).IsEqualTo(path);
    }

    /// <summary>A late invalid result still completes as invalid instead of expiring silently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SlowInvalidValidationCompletesInvalidResponse()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var entry = new GtkFolderNameEntry { Folder = Path.GetTempPath(), TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, static () => [Path.GetTempPath()], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Advance(ExpiredNavigationDelay);
        validation.Complete();
        await Assert.That(session.CompleteResponse()).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection).IsNull();
        await Assert.That(entry.TreeNavigation).IsNull();
    }

    /// <summary>Cancellation and disposal discard validation that completes after the old deadline.</summary>
    /// <param name="dispose">Whether to dispose instead of cancelling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SlowValidationCannotSurviveCancellation(bool dispose)
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Advance(ExpiredNavigationDelay);
        if (dispose)
        {
            session.Dispose();
        }
        else
        {
            await Assert.That(session.FilterResponse(Cancel)).IsTrue();
        }

        validation.Complete();
        entry.TreeCommitted = true;
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
    }

    /// <summary>A new request, edit, or selection discards a late validated target.</summary>
    /// <param name="generation">The newer navigation generation.</param>
    /// <param name="edit">The newer edit revision.</param>
    /// <param name="selection">The newer selection revision.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2L, 0L, 0L)]
    [Arguments(1L, 1L, 0L)]
    [Arguments(1L, 0L, 1L)]
    public async Task SlowValidationCannotSurviveNewInput(long generation, long edit, long selection)
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Advance(ExpiredNavigationDelay);
        entry.TreeNavigation = (path, generation, edit, selection);
        entry.TreeCommitted = true;
        validation.Complete();
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(session.AcceptedSelection).IsNull();
        await Assert.That(entry.TreeNavigation!.Value.Generation).IsEqualTo(generation);
    }

    /// <summary>A response started during timeout resynchronization survives retirement of its predecessor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationTimeoutPreservesReentrantResponse()
    {
        var path = Path.GetTempPath();
        var entry = new GtkFolderNameEntry { Folder = path, TreeNavigation = (path, 1, 0, 0) };
        var validation = new DeferredTreeValidation();
        using var session = new GtkFolderAcceptanceSession(0, entry, () => [path], false, validation.GetTimestamp, validation.CreateProbe);
        await Assert.That(session.FilterResponse(1)).IsFalse();
        validation.Complete();
        await Assert.That(session.CompleteResponse()).IsNull();
        entry.OnTreeCancel = () => _ = session.FilterResponse(1);
        validation.Advance(NavigationDelay);
        await Assert.That(session.CompleteResponse()).IsNull();
        await Assert.That(await CompleteAsync(session)).IsEqualTo(1);
        await Assert.That(session.AcceptedSelection![0]).IsEqualTo(path);
    }

    /// <summary>Controls the filesystem worker and monotonic clock independently.</summary>
    private sealed class DeferredTreeValidation
    {
        /// <summary>The validation action held until the test completes it.</summary>
        private Action? _validate;

        /// <summary>The current monotonic timestamp.</summary>
        private long _timestamp;

        /// <summary>Reads the controlled monotonic timestamp.</summary>
        /// <returns>The current timestamp in stopwatch ticks.</returns>
        internal long GetTimestamp() => _timestamp;

        /// <summary>Advances the clock without waiting in real time.</summary>
        /// <param name="duration">The elapsed interval.</param>
        internal void Advance(TimeSpan duration) => _timestamp += (long)(duration.TotalSeconds * Stopwatch.Frequency);

        /// <summary>Creates a real validator whose worker remains queued until completion is requested.</summary>
        /// <param name="target">The captured tree target.</param>
        /// <returns>The controlled validator.</returns>
        internal GtkFolderAcceptanceProbe CreateProbe(string target) => new(() => [target], false, action =>
        {
            _validate = action;
            return new(action);
        });

        /// <summary>Completes the queued filesystem validation.</summary>
        internal void Complete()
        {
            var validate = _validate!;
            _validate = null;
            validate();
        }
    }
}
