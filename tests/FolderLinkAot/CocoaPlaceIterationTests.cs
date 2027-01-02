// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;
using RPF.Platform;

namespace RPF.FolderLinkAot.Tests;

/// <summary>Checks Cocoa's owner-thread collection and worker lookup order.</summary>
public sealed class CocoaPlaceIterationTests
{
    /// <summary>The count callback marker.</summary>
    private const string CountEvent = "count";

    /// <summary>The enumerator callback marker.</summary>
    private const string EnumeratorEvent = "enumerator";

    /// <summary>The enumerator disposal marker.</summary>
    private const string DisposeEvent = "dispose";

    /// <summary>The first MoveNext callback marker.</summary>
    private const string FirstMoveEvent = "move1";

    /// <summary>The first Current callback marker.</summary>
    private const string FirstCurrentEvent = "current1";

    /// <summary>The first worker lookup marker.</summary>
    private const string FirstResolveEvent = "resolve1";

    /// <summary>The maximum worker wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Each place resolves before the caller advances to the next descriptor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolvesBeforeAdvancingOwnerEnumerator()
    {
        var result = Run(failFirst: false, nullFirst: false, disposeFailure: false, stopOnCount: false);
        string[] expected = [CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, FirstResolveEvent, "move2", "current2", "resolve2", "end", DisposeEvent];
        await Assert.That(result.Events.SequenceEqual(expected)).IsTrue();
        await Assert.That(result.Success).IsTrue();
        await Assert.That(result.OwnerCallbacks).IsTrue();
        await Assert.That(result.WorkerCallbacks).IsTrue();
    }

    /// <summary>A failing or null first item prevents advancing to the second item.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstFailurePreventsLaterCallbacks()
    {
        var failure = Run(failFirst: true, nullFirst: false, disposeFailure: false, stopOnCount: false);
        var missing = Run(failFirst: false, nullFirst: true, disposeFailure: false, stopOnCount: false);
        await Assert.That(failure.Observed).IsSameReferenceAs(failure.Expected);
        await Assert.That(failure.Events.SequenceEqual([CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, FirstResolveEvent, DisposeEvent])).IsTrue();
        await Assert.That(missing.Observed is NullReferenceException).IsTrue();
        await Assert.That(missing.Events.SequenceEqual([CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, DisposeEvent])).IsTrue();
    }

    /// <summary>Enumerator disposal retains normal foreach error precedence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalFailureSupersedesBodyFailure()
    {
        var result = Run(failFirst: true, nullFirst: false, disposeFailure: true, stopOnCount: false);
        await Assert.That(result.Observed).IsSameReferenceAs(result.DisposeFailure);
        await Assert.That(result.Events.SequenceEqual([CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, FirstResolveEvent, DisposeEvent])).IsTrue();
    }

    /// <summary>Dispatcher shutdown in Count stops before acquiring an enumerator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherStopDuringCountStopsEnumeration()
    {
        var result = Run(failFirst: false, nullFirst: false, disposeFailure: false, stopOnCount: true);
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Events.SequenceEqual([CountEvent])).IsTrue();
    }

    /// <summary>Dispatcher shutdown in Current skips lookup and disposes the enumerator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherStopDuringCurrentStopsLookup()
    {
        var result = Run(failFirst: false, nullFirst: false, disposeFailure: false, stopOnCount: false, stopOnCurrent: true);
        await Assert.That(result.Success).IsFalse();
        await Assert.That(result.Events.SequenceEqual([CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, DisposeEvent])).IsTrue();
    }

    /// <summary>A mutation during a worker wait is detected by the original list enumerator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MutationDuringLookupIsObservedBeforeNextPlace()
    {
        const int FirstPlaceWait = 2;
        var places = new List<FileDialogCustomPlace> { new("first"), new("second") };
        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, Path.GetTempPath());
        var waits = 0;
        var resolutions = 0;
        bool WaitAndMutate(Func<bool> ready)
        {
            waits++;
            if (waits == FirstPlaceWait)
            {
                places.Add(new("third"));
            }

            return Wait(ready);
        }

        string? Resolve(FolderDialogPlaceSnapshot place, string current)
        {
            _ = current;
            _ = Interlocked.Increment(ref resolutions);
            return place.Path;
        }

        var request = new FolderDialogStartupRequest(snapshot, null, "name", () => places, new(), WaitAndMutate, default) { ResolvePlace = Resolve };
        _ = await Assert.That(() => FolderDialogStartupPreparation.Run(request, out _, out _)).Throws<InvalidOperationException>();
        await Assert.That(resolutions).IsEqualTo(1);
    }

    /// <summary>Closing during a blocked lookup returns without waiting or advancing the collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerClosureAbandonsBlockedLookup()
    {
        using var cancellation = new CancellationTokenSource();
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var finished = new ManualResetEventSlim();
        var events = new ConcurrentQueue<string>();
        var preparation = Task.Run(() =>
        {
            var collection = new ObservedPlaces(events, Environment.CurrentManagedThreadId, false, null, static () => { }, static () => { });
            var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, Path.GetTempPath());
            bool WaitOrCancel(Func<bool> ready) => SpinWait.SpinUntil(() => cancellation.IsCancellationRequested || ready(), Timeout) && !cancellation.IsCancellationRequested;
            string? Resolve(FolderDialogPlaceSnapshot place, string current)
            {
                _ = current;
                events.Enqueue($"resolve{place.Path}");
                started.Set();
                _ = release.Wait(Timeout);
                finished.Set();
                throw new InvalidOperationException("late lookup failure");
            }

            var request = new FolderDialogStartupRequest(snapshot, null, "name", () => collection, new(), WaitOrCancel, cancellation.Token) { ResolvePlace = Resolve };
            return FolderDialogStartupPreparation.Run(request, out _, out _);
        });
        try
        {
            await Assert.That(started.Wait(Timeout)).IsTrue();
            await cancellation.CancelAsync();
            await Assert.That(SpinWait.SpinUntil(() => preparation.IsCompleted, Timeout)).IsTrue();
            await Assert.That(await preparation).IsFalse();
            await Assert.That(events.SequenceEqual([CountEvent, EnumeratorEvent, FirstMoveEvent, FirstCurrentEvent, FirstResolveEvent, DisposeEvent])).IsTrue();
        }
        finally
        {
            await cancellation.CancelAsync();
            release.Set();
            _ = finished.Wait(Timeout);
        }
    }

    /// <summary>Runs the detached startup coordinator with a controlled collection.</summary>
    /// <param name="failFirst">Whether the first resolver throws.</param>
    /// <param name="nullFirst">Whether the first descriptor is null.</param>
    /// <param name="disposeFailure">Whether enumerator disposal throws.</param>
    /// <param name="stopOnCount">Whether Count signals dispatcher shutdown.</param>
    /// <param name="stopOnCurrent">Whether Current signals dispatcher shutdown.</param>
    /// <returns>The callback observations.</returns>
    private static (bool Success, string[] Events, Exception? Observed, Exception Expected, Exception DisposeFailure, bool OwnerCallbacks, bool WorkerCallbacks) Run(
        bool failFirst,
        bool nullFirst,
        bool disposeFailure,
        bool stopOnCount,
        bool stopOnCurrent = false)
    {
        var events = new ConcurrentQueue<string>();
        var expected = new InvalidOperationException("lookup failed");
        var disposal = new InvalidOperationException("dispose failed");
        var owner = Environment.CurrentManagedThreadId;
        var stopped = false;
        var collection = new ObservedPlaces(events, owner, nullFirst, disposeFailure ? disposal : null, () => stopped = stopOnCount, () => stopped = stopOnCurrent);
        var worker = true;
        string? Resolve(FolderDialogPlaceSnapshot place, string current)
        {
            _ = current;
            worker &= Environment.CurrentManagedThreadId != owner;
            events.Enqueue($"resolve{place.Path}");
            return failFirst ? throw expected : place.Path;
        }

        var snapshot = FolderDialogPreflightSnapshot.Capture(null, string.Empty, string.Empty, null, Path.GetTempPath());
        var request = new FolderDialogStartupRequest(snapshot, null, "name", () => collection, new(), Wait, default)
        {
            ResolvePlace = Resolve,
            StopRequested = () => stopped,
        };
        Exception? observed = null;
        var success = false;
        try
        {
            success = FolderDialogStartupPreparation.Run(request, out _, out _);
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        return (success, [.. events], observed, expected, disposal, collection.OwnerCallbacks, worker);
    }

    /// <summary>Waits for one detached worker result.</summary>
    /// <param name="ready">Consumes a completed result.</param>
    /// <returns>Whether delivery occurred.</returns>
    private static bool Wait(Func<bool> ready) => SpinWait.SpinUntil(ready, Timeout);

    /// <summary>A custom collection that records callback order and thread affinity.</summary>
    /// <param name="events">The shared event log.</param>
    /// <param name="owner">The owner thread.</param>
    /// <param name="nullFirst">Whether its first item is null.</param>
    /// <param name="disposeFailure">An optional disposal failure.</param>
    /// <param name="onCount">An action invoked by Count.</param>
    /// <param name="onCurrent">An action invoked by Current.</param>
    private sealed class ObservedPlaces(ConcurrentQueue<string> events, int owner, bool nullFirst, Exception? disposeFailure, Action onCount, Action onCurrent)
        : IList<FileDialogCustomPlace>, IEnumerator<FileDialogCustomPlace>
    {
        /// <summary>The number of instrumented places.</summary>
        private const int PlaceCount = 2;

        /// <summary>The current item position.</summary>
        private int _index;

        /// <summary>Gets whether collection callbacks stayed on the owner thread.</summary>
        internal bool OwnerCallbacks { get; private set; } = true;

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Record(CountEvent);
                onCount();
                return PlaceCount;
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        FileDialogCustomPlace IEnumerator<FileDialogCustomPlace>.Current
        {
            get
            {
                Record($"current{_index}");
                onCurrent();
                return nullFirst && _index == 1 ? null! : new(_index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        object IEnumerator.Current => ((IEnumerator<FileDialogCustomPlace>)this).Current;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Record(EnumeratorEvent);
            return this;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        bool IEnumerator.MoveNext()
        {
            _index++;
            Record(_index <= PlaceCount ? $"move{_index}" : "end");
            return _index <= PlaceCount;
        }

        void IEnumerator.Reset() => throw new NotSupportedException();

        void IDisposable.Dispose()
        {
            Record(DisposeEvent);
            if (disposeFailure is null)
            {
                return;
            }

            ExceptionDispatchInfo.Capture(disposeFailure).Throw();
        }

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();

        /// <summary>Records a callback and checks its thread.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name)
        {
            OwnerCallbacks &= Environment.CurrentManagedThreadId == owner;
            events.Enqueue(name);
        }
    }
}
