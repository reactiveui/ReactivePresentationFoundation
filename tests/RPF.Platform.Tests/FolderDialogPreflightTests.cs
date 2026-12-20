// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks immutable startup capture and bounded background folder resolution.</summary>
[NotInParallel]
public sealed class FolderDialogPreflightTests
{
    /// <summary>The initial directory hint.</summary>
    private const string Initial = "initial";

    /// <summary>The fallback directory hint.</summary>
    private const string Fallback = "fallback";

    /// <summary>The remembered directory.</summary>
    private const string Remembered = "remembered";

    /// <summary>The first custom place.</summary>
    private const string First = "first";

    /// <summary>The second custom place.</summary>
    private const string Second = "second";

    /// <summary>A marker for completed background work.</summary>
    private const string Sentinel = "sentinel";

    /// <summary>The destination directory name.</summary>
    private const string Destination = "destination";

    /// <summary>The number of places captured before enumeration stops.</summary>
    private const int CapturedPlaceCount = 2;

    /// <summary>The default and initial hint reads before shortcut processing.</summary>
    private const int ExpectedHintReads = 2;

    /// <summary>The interval used to observe queued cancellation.</summary>
    private const int CancellationObservationMilliseconds = 100;

    /// <summary>Bounds background worker scenarios.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Capturing detaches mutable place values and preserves a deferred null failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SnapshotDetachesPlacesAndDefersNullFailure()
    {
        var place = new FileDialogCustomPlace("original");
        var places = new List<FileDialogCustomPlace> { place, null!, new("unreachable") };
        var client = Guid.NewGuid();
        var snapshot = FolderDialogPreflightSnapshot.Capture(client, Initial, Fallback, places, "captured");
        places[0] = new("changed");
        places.Clear();
        await Assert.That(snapshot.Client).IsEqualTo(client);
        await Assert.That(snapshot.Initial).IsEqualTo(Initial);
        await Assert.That(snapshot.Fallback).IsEqualTo(Fallback);
        await Assert.That(snapshot.CurrentDirectory).IsEqualTo("captured");
        await Assert.That(snapshot.Places.Count).IsEqualTo(CapturedPlaceCount);
        await Assert.That(snapshot.Places[0].Path).IsEqualTo("original");
        await Assert.That(snapshot.Places[1].Error?.SourceException).IsTypeOf<NullReferenceException>();
    }

    /// <summary>A relative root uses the process directory captured before startup can pump callbacks.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RelativeRootUsesCapturedDirectory()
    {
        var original = Environment.CurrentDirectory;
        var directory = Directory.CreateTempSubdirectory("rpf-root-capture-");
        var later = Directory.CreateDirectory(Path.Combine(directory.FullName, "later"));
        try
        {
            Environment.CurrentDirectory = directory.FullName;

            // The process reports its directory canonically, so on macOS the /var temporary folder reads back below /private/var.
            var captured = Environment.CurrentDirectory;
            var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, root: "root");
            Environment.CurrentDirectory = later.FullName;
            await Assert.That(snapshot.AnchorRoot("root")).IsEqualTo(Path.Combine(captured, "root"));
            using var preflight = new FolderDialogPreflight(snapshot, new FolderDialogHistory());
            await Assert.That(preflight.TryTake(out var result)).IsTrue();
            await Assert.That(result).IsNotNull();
        }
        finally
        {
            Environment.CurrentDirectory = original;
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Unavailable process directories only fail when a relative root needs them.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RootDirectoryCaptureFailureIsDeferred()
    {
        var expected = new IOException("root base directory unavailable");
        string Fail() => throw expected;
        var relative = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, getCurrentDirectory: Fail, root: "root");
        await Assert.That(() => relative.AnchorRoot("root")).Throws<IOException>();
        await Assert.That(relative.AnchorRoot(null)).IsNull();
        var absolute = Path.GetFullPath("root");
        await Assert.That(relative.AnchorRoot(absolute)).IsEqualTo(absolute);
        var rootOnly = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, getCurrentDirectory: Fail, root: absolute);
        await Assert.That(rootOnly.CurrentDirectoryError).IsNull();
        await Assert.That(rootOnly.AnchorRoot(absolute)).IsEqualTo(absolute);
    }

    /// <summary>Root preparation uses only the prefix visible to a native Shell string.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RootUsesPrefixBeforeNull()
    {
        var absolute = Path.GetFullPath("root");
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, root: $"{absolute}\0\uD800");
        await Assert.That(snapshot.AnchorRoot($"{absolute}\0\uD800")).IsEqualTo(absolute);
        await Assert.That(snapshot.AnchorRoot("\0ignored")).IsNull();
        var empty = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, getCurrentDirectory: static () => throw new IOException(), root: "\0ignored");
        await Assert.That(empty.CurrentDirectoryError).IsNull();
    }

    /// <summary>History priority precedes ordered place resolution and completion is consumed once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ResolvesHistoryBeforeOrderedPlaces()
    {
        var history = new FolderDialogHistory();
        var client = Guid.NewGuid();
        history.Remember(client, [Remembered]);
        var events = new List<string?>();
        var snapshot = FolderDialogPreflightSnapshot.Capture(client, Initial, Fallback, [new(First), new(Second)]);
        using var job = new FolderDialogPreflight(
            snapshot,
            history,
            resolveDirectory: (path, _) =>
            {
                events.Add(path);
                return path == Remembered ? path : null;
            },
            resolvePlace: (place, _) =>
            {
                events.Add(place.Path);
                return place.Path;
            });
        var result = WaitForResult(job);
        await Assert.That(result?.InitialDirectory).IsEqualTo(Remembered);
        await Assert.That(result?.Places.SequenceEqual([First, Second]) == true).IsTrue();
        string?[] expectedEvents = [Fallback, Initial, Remembered, First, Second];
        await Assert.That(events.SequenceEqual(expectedEvents)).IsTrue();
        await Assert.That(job.TryTake(out _)).IsFalse();
    }

    /// <summary>An initial-directory error takes priority over a previously captured place error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HintFailurePrecedesDeferredPlaceFailure()
    {
        var expected = new IOException("hint failed");
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, Initial, Fallback, [null!]);
        using var job = new FolderDialogPreflight(snapshot, new(), resolveDirectory: (_, _) => throw expected);
        var observed = await Assert.That(() => WaitForResult(job)).Throws<IOException>();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>A null place is reported only after initial-directory resolution completes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeferredPlaceFailureIsDeliveredByPolling()
    {
        var calls = 0;
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, Initial, Fallback, [null!]);
        using var job = new FolderDialogPreflight(
            snapshot,
            new(),
            resolveDirectory: (_, _) =>
            {
                calls++;
                return "resolved";
            });
        await Assert.That(() => WaitForResult(job)).Throws<NullReferenceException>();
        await Assert.That(calls).IsEqualTo(ExpectedHintReads);
    }

    /// <summary>An already closed owner never queues filesystem or place work.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AlreadyCancelledOwnerSkipsFilesystemWork()
    {
        var calls = 0;
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, Initial, Fallback, [new("place")]);
        using var job = new FolderDialogPreflight(
            snapshot,
            new(),
            (_, _) =>
            {
                _ = Interlocked.Increment(ref calls);
                return Initial;
            },
            (_, _) =>
            {
                _ = Interlocked.Increment(ref calls);
                return "place";
            },
            new(true));
        using var sentinel = new FolderDialogPreflight(snapshot, new(), resolveDirectory: static (_, _) => Sentinel, resolvePlace: static (_, _) => null);
        _ = WaitForResult(sentinel);
        await Assert.That(job.TryTake(out _)).IsFalse();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Cancellation during a known-folder lookup prevents the following filesystem resolution.</summary>
    /// <param name="cancel">Whether the owner closes while the lookup is blocked.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task KnownFolderLookupObservesCancellationBeforeFilesystemResolution(bool cancel)
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var owner = new CancellationTokenSource();
        var calls = 0;
        var place = new FolderDialogPlaceSnapshot(FileDialogCustomPlaces.Documents.KnownFolder, string.Empty, null);
        var work = Task.Run(() => FolderDialogPlaces.ResolveCancellable(
            place,
            Path.GetTempPath(),
            null,
            () => owner.IsCancellationRequested,
            folder =>
            {
                _ = folder;
                started.Set();
                _ = release.Wait(Timeout);
                return "known-folder";
            },
            (path, _, _, _) =>
            {
                _ = Interlocked.Increment(ref calls);
                return path;
            }));

        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            if (cancel)
            {
                await owner.CancelAsync();
            }

            release.Set();
            var result = await work.WaitAsync(Timeout);
            await Assert.That(result).IsEqualTo(cancel ? null : "known-folder");
            await Assert.That(calls).IsEqualTo(cancel ? 0 : 1);
        }
        finally
        {
            release.Set();
            await work.WaitAsync(Timeout);
        }
    }

    /// <summary>Two blocked workers bound concurrency and queued cancellation removes filesystem work.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancellationDiscardsBlockedAndQueuedWork()
    {
        const int Workers = 2;
        using var started = new CountdownEvent(Workers);
        using var finished = new CountdownEvent(Workers);
        using var release = new ManualResetEventSlim();
        using var queuedCalled = new ManualResetEventSlim();
        string? Block(string? path, string currentDirectory)
        {
            _ = currentDirectory;
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout);
                return path;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        var snapshot = FolderDialogPreflightSnapshot.Capture(null, Initial, Fallback, null);
        using var owner = new CancellationTokenSource();
        using var first = new FolderDialogPreflight(snapshot, new(), Block, ownerClosed: owner.Token);
        using var second = new FolderDialogPreflight(snapshot, new(), resolveDirectory: Block);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            using var queuedOwner = new CancellationTokenSource();
            using var queued = new FolderDialogPreflight(
                snapshot,
                new(),
                (_, _) =>
                {
                    queuedCalled.Set();
                    return "queued";
                },
                ownerClosed: queuedOwner.Token);
            await Assert.That(queuedCalled.Wait(TimeSpan.FromMilliseconds(CancellationObservationMilliseconds))).IsFalse();
            await owner.CancelAsync();
            await queuedOwner.CancelAsync();
            first.Dispose();
            second.Dispose();
            await Assert.That(first.TryTake(out _)).IsFalse();
            release.Set();
            await Assert.That(finished.Wait(Timeout)).IsTrue();
            using var sentinel = new FolderDialogPreflight(snapshot, new(), resolveDirectory: static (_, _) => Sentinel);
            await Assert.That(WaitForResult(sentinel)?.InitialDirectory).IsEqualTo(Sentinel);
            await Assert.That(queuedCalled.IsSet).IsFalse();
            await Assert.That(first.TryTake(out _)).IsFalse();
            await Assert.That(second.TryTake(out _)).IsFalse();
            await Assert.That(queued.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Empty startup completes even when both filesystem workers are occupied.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EmptySnapshotDoesNotWaitForOccupiedWorkers()
    {
        const int Workers = 2;
        using var started = new CountdownEvent(Workers);
        using var finished = new CountdownEvent(Workers);
        using var release = new ManualResetEventSlim();
        string? Block(string? path, string currentDirectory)
        {
            _ = currentDirectory;
            _ = started.Signal();
            try
            {
                _ = release.Wait(Timeout);
                return path;
            }
            finally
            {
                _ = finished.Signal();
            }
        }

        var occupiedSnapshot = FolderDialogPreflightSnapshot.Capture(null, Initial, Fallback, null);
        using var first = new FolderDialogPreflight(occupiedSnapshot, new(), resolveDirectory: Block);
        using var second = new FolderDialogPreflight(occupiedSnapshot, new(), resolveDirectory: Block);
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            var currentDirectoryRead = false;
            var emptySnapshot = FolderDialogPreflightSnapshot.Capture(
                null,
                string.Empty,
                string.Empty,
                [],
                getCurrentDirectory: () =>
                {
                    currentDirectoryRead = true;
                    return "unused";
                });
            using var empty = new FolderDialogPreflight(emptySnapshot, new());
            await Assert.That(empty.TryTake(out var result)).IsTrue();
            await Assert.That(currentDirectoryRead).IsFalse();
            await Assert.That(result?.InitialDirectory).IsNull();
            await Assert.That(result?.Places).IsEmpty();
            await Assert.That(empty.TryTake(out _)).IsFalse();
        }
        finally
        {
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Relative hints and absolute places preserve physical Unix parent traversal.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CapturedDirectoryPreservesUnixParentTraversal()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Unix path traversal semantics require a Unix filesystem.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-preflight-");
        try
        {
            var physical = Directory.CreateDirectory(Path.Combine(root.FullName, "physical")).FullName;
            var deep = Directory.CreateDirectory(Path.Combine(physical, "deep")).FullName;
            var destination = Directory.CreateDirectory(Path.Combine(physical, Destination)).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root.FullName, Destination));
            _ = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "alias"), deep);
            var hint = Path.Combine("alias", "..", Destination);
            var place = new FileDialogCustomPlace(Path.Combine(root.FullName, hint));
            var places = new List<FileDialogCustomPlace> { place, new(root.FullName), new(place.Path) };
            var snapshot = FolderDialogPreflightSnapshot.Capture(null, hint, string.Empty, places, root.FullName);
            places.Clear();
            using var job = new FolderDialogPreflight(snapshot, new());
            var result = WaitForResult(job);

            // Parent traversal through the alias lands in the canonical directory, below /private/var on macOS.
            var physicalDestination = PhysicalPath.Resolve(destination);
            await Assert.That(result?.InitialDirectory).IsEqualTo(physicalDestination);
            await Assert.That(result?.Places.SequenceEqual([physicalDestination, root.FullName, physicalDestination]) == true).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Enumeration failures propagate after earlier unusable shortcuts are skipped.</summary>
    /// <param name="invalidFirst">Whether the earlier shortcut is malformed.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnumerationFailureRetainsOriginalPriority(bool invalidFirst)
    {
        var expected = new InvalidOperationException("place enumeration failed");
        var places = new ThrowingPlaces(new(invalidFirst ? "\uD800" : string.Empty), expected);
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, places);
        await Assert.That(snapshot.Places.Count).IsEqualTo(CapturedPlaceCount);
        await Assert.That(snapshot.Places[1].Error?.SourceException).IsSameReferenceAs(expected);
        using var job = new FolderDialogPreflight(snapshot, new());
        var observed = await Assert.That(() => WaitForResult(job)).Throws<InvalidOperationException>();
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>Preflight skips an unrepresentable place and keeps a later valid one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MalformedPlaceDoesNotPreventLaterPlace()
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, [new("\ud800"), new(root)]);
        using var job = new FolderDialogPreflight(snapshot, new());
        var result = WaitForResult(job);
        await Assert.That(result?.Places.SequenceEqual([root]) == true).IsTrue();
    }

    /// <summary>A captured process-directory failure matters only when a relative hint needs it.</summary>
    /// <param name="relative">Whether the selected hint needs the process directory.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CapturedDirectoryFailureIsLazy(bool relative)
    {
        var root = Directory.CreateTempSubdirectory("rpf-preflight-cwd-");
        try
        {
            var expected = new IOException("current directory unavailable");
            var snapshot = FolderDialogPreflightSnapshot.Capture(null, relative ? "relative" : root.FullName, string.Empty, null, getCurrentDirectory: () => throw expected);
            using var job = new FolderDialogPreflight(snapshot, new());
            if (relative)
            {
                var observed = await Assert.That(() => WaitForResult(job)).Throws<IOException>();
                await Assert.That(observed).IsSameReferenceAs(expected);
            }
            else
            {
                await Assert.That(WaitForResult(job)?.InitialDirectory).IsEqualTo(root.FullName);
            }
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Unused hints and absolute places ignore an unavailable captured process directory.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnusedDirectoryFailureDoesNotHideAbsolutePlaces()
    {
        var root = Directory.CreateTempSubdirectory("rpf-preflight-places-");
        try
        {
            var snapshot = FolderDialogPreflightSnapshot.Capture(
                null,
                string.Empty,
                string.Empty,
                [new("relative"), new(root.FullName)],
                getCurrentDirectory: static () => throw new IOException("current directory unavailable"));
            using var job = new FolderDialogPreflight(snapshot, new());
            var result = WaitForResult(job);
            await Assert.That(result?.InitialDirectory).IsNull();
            await Assert.That(result?.Places.SequenceEqual([root.FullName]) == true).IsTrue();
        }
        finally
        {
            root.Delete(true);
        }
    }

    /// <summary>Polls a one-shot result with a bounded deadline.</summary>
    /// <param name="job">The startup operation.</param>
    /// <returns>The delivered result.</returns>
    private static FolderDialogPreflightResult? WaitForResult(FolderDialogPreflight job)
    {
        FolderDialogPreflightResult? result = null;
        if (!SpinWait.SpinUntil(() => job.TryTake(out result), Timeout))
        {
            throw new TimeoutException("The folder startup preflight did not complete.");
        }

        return result;
    }

    /// <summary>A caller-owned collection whose enumeration fails after one place.</summary>
    /// <param name="first">The first descriptor.</param>
    /// <param name="failure">The enumeration failure.</param>
    private sealed class ThrowingPlaces(FileDialogCustomPlace first, Exception failure) : IList<FileDialogCustomPlace>
    {
        /// <inheritdoc />
        public int Count => 1;

        /// <inheritdoc />
        public bool IsReadOnly => true;

        /// <inheritdoc />
        public FileDialogCustomPlace this[int index]
        {
            get => index == 0 ? first : throw new ArgumentOutOfRangeException(nameof(index));
            set => throw new NotSupportedException();
        }

        /// <inheritdoc />
        public IEnumerator<FileDialogCustomPlace> GetEnumerator()
        {
            yield return first;
            throw failure;
        }

        /// <inheritdoc />
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <inheritdoc />
        public int IndexOf(FileDialogCustomPlace item) => ReferenceEquals(first, item) ? 0 : -1;

        /// <inheritdoc />
        public bool Contains(FileDialogCustomPlace item) => ReferenceEquals(first, item);

        /// <inheritdoc />
        public void CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => array[arrayIndex] = first;

        /// <inheritdoc />
        public void Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        /// <inheritdoc />
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc />
        public void Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        /// <inheritdoc />
        public bool Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        /// <inheritdoc />
        public void RemoveAt(int index) => throw new NotSupportedException();
    }
}
