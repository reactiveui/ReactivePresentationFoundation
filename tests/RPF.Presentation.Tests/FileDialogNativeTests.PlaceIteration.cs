// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The custom collection's count event.</summary>
    private const string PlaceCountEvent = "count";

    /// <summary>The custom collection's enumerator event.</summary>
    private const string PlaceEnumeratorEvent = "enumerator";

    /// <summary>The custom collection's disposal event.</summary>
    private const string PlaceDisposeEvent = "dispose";

    /// <summary>The first MoveNext callback marker.</summary>
    private const string PlaceFirstMoveEvent = "move1";

    /// <summary>The first Current callback marker.</summary>
    private const string PlaceFirstCurrentEvent = "current1";

    /// <summary>The first resolution callback marker.</summary>
    private const string PlaceFirstResolveEvent = "resolve1";

    /// <summary>The number of instrumented places.</summary>
    private const int ObservedPlaceCount = 2;

    /// <summary>Checks per-item enumeration and error precedence.</summary>
    /// <param name="root">The existing shortcut folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPlaceIteration(string root)
    {
        var normal = ExercisePlaceIteration(root, failFirst: false);
        var failed = ExercisePlaceIteration(root, failFirst: true);
        var failedDisposal = ExercisePlaceIteration(root, failFirst: true, failDispose: true);
        var nullFirst = ExercisePlaceIteration(root, failFirst: false, nullFirst: true);
        string[] expected = [PlaceCountEvent, PlaceEnumeratorEvent, PlaceFirstMoveEvent, PlaceFirstCurrentEvent, PlaceFirstResolveEvent, "move2", "current2", "resolve2", "end", PlaceDisposeEvent];
        await Assert.That(normal.Events.SequenceEqual(expected)).IsTrue();
        await Assert.That(normal.Observed).IsNull();
        await Assert.That(normal.OwnerCallbacks).IsTrue();
        await Assert.That(normal.WorkerCallbacks).IsTrue();
        await Assert.That(failed.Events.SequenceEqual([PlaceCountEvent, PlaceEnumeratorEvent, PlaceFirstMoveEvent, PlaceFirstCurrentEvent, PlaceFirstResolveEvent, PlaceDisposeEvent])).IsTrue();
        await Assert.That(failed.Observed).IsSameReferenceAs(failed.Expected);
        await Assert.That(failed.OwnerCallbacks).IsTrue();
        await Assert.That(failed.WorkerCallbacks).IsTrue();
        string[] failedEvents = [PlaceCountEvent, PlaceEnumeratorEvent, PlaceFirstMoveEvent, PlaceFirstCurrentEvent, PlaceFirstResolveEvent, PlaceDisposeEvent];
        await Assert.That(failedDisposal.Events.SequenceEqual(failedEvents)).IsTrue();
        await Assert.That(failedDisposal.Observed).IsSameReferenceAs(failedDisposal.Expected);
        await Assert.That(failedDisposal.OwnerCallbacks).IsTrue();
        await Assert.That(failedDisposal.WorkerCallbacks).IsTrue();
        await Assert.That(nullFirst.Events.SequenceEqual([PlaceCountEvent, PlaceEnumeratorEvent, PlaceFirstMoveEvent, PlaceFirstCurrentEvent, PlaceDisposeEvent])).IsTrue();
        await Assert.That(nullFirst.Observed is NullReferenceException).IsTrue();
    }

    /// <summary>Runs a native chooser with an instrumented custom-place list.</summary>
    /// <param name="root">The existing shortcut folder.</param>
    /// <param name="failFirst">Whether the first resolver fails.</param>
    /// <param name="nullFirst">Whether the first descriptor is null.</param>
    /// <param name="failDispose">Whether application-owned enumerator cleanup fails.</param>
    /// <returns>The observed call order and original failure.</returns>
    private static (string[] Events, Exception? Observed, Exception Expected, bool OwnerCallbacks, bool WorkerCallbacks) ExercisePlaceIteration(
        string root,
        bool failFirst,
        bool nullFirst = false,
        bool failDispose = false)
    {
        var events = new ConcurrentQueue<string>();
        var expected = new InvalidOperationException("first place failed");
        var cleanupFailure = new InvalidOperationException("place enumerator cleanup failed");
        var owner = Environment.CurrentManagedThreadId;
        var places = new ObservedPlaces(events, owner, nullFirst, failDispose ? FailCleanup : null);
        var model = new OpenFolderDialog { InitialDirectory = root, CustomPlaces = places, AddToRecent = false };
        var workerCallbacks = true;
        string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            workerCallbacks &= Environment.CurrentManagedThreadId != owner;
            events.Enqueue($"resolve{path}");
            if (failFirst)
            {
                throw expected;
            }

            return root;
        }

        Func<Guid, string?, string?> resolver = Resolve;
        Func<string, bool> exists = static _ => true;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, resolver, exists], null)!;
        Exception? observed = null;
        try
        {
            if (failFirst || nullFirst)
            {
                _ = InvokeBackend(backend, "Show");
            }
            else
            {
                _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, _) =>
                {
                    if (message || !places.Disposed)
                    {
                        return;
                    }

                    NativeMethods.Respond(window, Cancel);
                });
            }
        }
        catch (TargetInvocationException exception)
        {
            observed = exception.InnerException;
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        return ([.. events], observed, failDispose ? cleanupFailure : expected, places.OwnerCallbacks, workerCallbacks);

        void FailCleanup() => throw cleanupFailure;
    }

    /// <summary>A collection whose callbacks record their order and owner-thread affinity.</summary>
    /// <param name="events">The shared event log.</param>
    /// <param name="owner">The owner thread identifier.</param>
    /// <param name="nullFirst">Whether the first descriptor is null.</param>
    /// <param name="onDispose">Optional application-owned cleanup callback.</param>
    private sealed class ObservedPlaces(ConcurrentQueue<string> events, int owner, bool nullFirst, Action? onDispose) : IList<FileDialogCustomPlace>, IEnumerator<FileDialogCustomPlace>
    {
        /// <summary>The current item number.</summary>
        private int _index;

        /// <summary>Gets whether collection callbacks remained on the owner thread.</summary>
        internal bool OwnerCallbacks { get; private set; } = true;

        /// <summary>Gets whether the enumerator was disposed.</summary>
        internal bool Disposed { get; private set; }

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Record(PlaceCountEvent);
                return ObservedPlaceCount;
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        FileDialogCustomPlace IEnumerator<FileDialogCustomPlace>.Current
        {
            get
            {
                Record($"current{_index}");
                return nullFirst && _index == 1 ? null! : new(_index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        object IEnumerator.Current => ((IEnumerator<FileDialogCustomPlace>)this).Current;

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Record(PlaceEnumeratorEvent);
            return this;
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        bool IEnumerator.MoveNext()
        {
            _index++;
            Record(_index <= ObservedPlaceCount ? $"move{_index}" : "end");
            return _index <= ObservedPlaceCount;
        }

        void IEnumerator.Reset() => throw new NotSupportedException();

        void IDisposable.Dispose()
        {
            Record(PlaceDisposeEvent);
            Disposed = true;
            onDispose?.Invoke();
        }

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();

        /// <summary>Records a callback and verifies its thread.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name)
        {
            OwnerCallbacks &= Environment.CurrentManagedThreadId == owner;
            events.Enqueue(name);
        }
    }
}
