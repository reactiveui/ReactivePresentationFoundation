// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Verifies shortcut ordering, cancellation, and failure precedence.</summary>
    /// <param name="root">The valid initial folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPlaceOrdering(string root)
    {
        var ordered = ExerciseHintBeforePlaces(root, cancelWhileBlocked: false);
        var cancelled = ExerciseHintBeforePlaces(root, cancelWhileBlocked: true);
        var failure = ExerciseHintFailureBeforePlaces(root);
        var closed = ExerciseCloseDuringPlaceCount(root);
        await Assert.That(ordered.EarlyCalls).IsEqualTo(0);
        await Assert.That(ordered.PlaceCalls).IsEqualTo(1);
        await Assert.That(ordered.WorkerFinished).IsTrue();
        await Assert.That(cancelled.EarlyCalls).IsEqualTo(0);
        await Assert.That(cancelled.PlaceCalls).IsEqualTo(0);
        await Assert.That(cancelled.WorkerFinished).IsTrue();
        await Assert.That(failure.Observed).IsSameReferenceAs(failure.Expected);
        await Assert.That(failure.CountReads).IsEqualTo(0);
        await Assert.That(closed.Accepted).IsFalse();
        await Assert.That(closed.CountReads).IsEqualTo(1);
        await Assert.That(closed.Enumerations).IsEqualTo(0);
        await Assert.That(closed.PlaceCalls).IsEqualTo(0);
    }

    /// <summary>Holds the initial hint and observes whether shortcut work starts before it completes.</summary>
    /// <param name="root">The initial folder and shortcut.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before releasing the hint.</param>
    /// <returns>The worker ordering and completion observations.</returns>
    private static (int EarlyCalls, int PlaceCalls, bool WorkerFinished) ExerciseHintBeforePlaces(string root, bool cancelWhileBlocked)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, FolderName = InitialHintName, AddToRecent = false };
        model.CustomPlaces.Add(new(root));
        var earlyCalls = 0;
        var placeCalls = 0;
        string? ResolvePlace(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            _ = Interlocked.Increment(ref placeCalls);
            if (!gate.Finished)
            {
                _ = Interlocked.Increment(ref earlyCalls);
            }

            return path;
        }

        Func<string, string?> hintResolver = gate.Resolve;
        Func<Guid, string?, string?> placeResolver = ResolvePlace;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, hintResolver, null, placeResolver, null], null)!;
        var state = new InitialHintObservation(root, gate, backend, cancelWhileBlocked, disposeWhileBlocked: false);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        timer.Start();
        try
        {
            _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            gate.Release();
            var finished = gate.WaitForFinish();
            return (Volatile.Read(ref earlyCalls), Volatile.Read(ref placeCalls), finished);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Checks that a failed hint wins over a failing custom-place collection.</summary>
    /// <param name="root">The initial folder hint.</param>
    /// <returns>The observed failure and custom collection reads.</returns>
    private static (Exception? Observed, Exception Expected, int CountReads) ExerciseHintFailureBeforePlaces(string root)
    {
        var expected = new IOException("initial hint failed");
        var places = new ThrowingStartupPlaces();
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false, CustomPlaces = places };
        Func<string, string?> resolver = _ => throw expected;
        IDisposable? backend = null;
        Exception? observed = null;
        try
        {
            backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, resolver, null], null)!;
            _ = InvokeBackend(backend, "Show");
        }
        catch (TargetInvocationException exception)
        {
            observed = exception.InnerException;
        }
        catch (Exception exception)
        {
            observed = exception;
        }
        finally
        {
            backend?.Dispose();
        }

        return (observed, expected, places.CountReads);
    }

    /// <summary>Closes the chooser from the custom collection's count callback.</summary>
    /// <param name="root">The valid initial folder.</param>
    /// <returns>The result and subsequent collection and resolver activity.</returns>
    private static (bool Accepted, int CountReads, int Enumerations, int PlaceCalls) ExerciseCloseDuringPlaceCount(string root)
    {
        IDisposable? backend = null;
        var calls = 0;
        var places = new ClosingStartupPlaces(() => backend!.Dispose());
        var model = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false, CustomPlaces = places };
        Func<Guid, string?, string?> resolve = (knownFolder, path) =>
        {
            _ = knownFolder;
            _ = Interlocked.Increment(ref calls);
            return path;
        };
        try
        {
            backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, resolve, null], null)!;
            var accepted = (bool)InvokeBackend(backend, "Show")!;
            return (accepted, places.CountReads, places.Enumerations, Volatile.Read(ref calls));
        }
        finally
        {
            backend?.Dispose();
        }
    }

    /// <summary>A caller-owned place collection that fails if its count is requested.</summary>
    private sealed class ThrowingStartupPlaces : IList<FileDialogCustomPlace>
    {
        /// <summary>Gets the number of count reads.</summary>
        internal int CountReads { get; private set; }

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                CountReads++;
                throw new InvalidOperationException("custom places accessed too early");
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator() => throw new NotSupportedException();

        IEnumerator IEnumerable.GetEnumerator() => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();
    }

    /// <summary>A custom collection that closes its chooser while count is read.</summary>
    /// <param name="close">The committed close operation.</param>
    private sealed class ClosingStartupPlaces(Action close) : IList<FileDialogCustomPlace>
    {
        /// <summary>Gets the number of count reads.</summary>
        internal int CountReads { get; private set; }

        /// <summary>Gets the number of enumeration attempts.</summary>
        internal int Enumerations { get; private set; }

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                CountReads++;
                close();
                return 1;
            }
        }

        bool ICollection<FileDialogCustomPlace>.IsReadOnly => true;

        FileDialogCustomPlace IList<FileDialogCustomPlace>.this[int index] { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Enumerations++;
            throw new InvalidOperationException("Cancelled places must not be enumerated.");
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        void ICollection<FileDialogCustomPlace>.Add(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.Clear() => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Contains(FileDialogCustomPlace item) => throw new NotSupportedException();

        void ICollection<FileDialogCustomPlace>.CopyTo(FileDialogCustomPlace[] array, int arrayIndex) => throw new NotSupportedException();

        int IList<FileDialogCustomPlace>.IndexOf(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.Insert(int index, FileDialogCustomPlace item) => throw new NotSupportedException();

        bool ICollection<FileDialogCustomPlace>.Remove(FileDialogCustomPlace item) => throw new NotSupportedException();

        void IList<FileDialogCustomPlace>.RemoveAt(int index) => throw new NotSupportedException();
    }
}
