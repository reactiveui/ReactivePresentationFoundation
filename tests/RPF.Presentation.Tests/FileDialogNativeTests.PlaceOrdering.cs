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
        await Assert.That(ordered.EarlyRootCalls).IsEqualTo(0);
        await Assert.That(ordered.RootCalls).IsEqualTo(1);
        await Assert.That(ordered.PlaceCalls).IsEqualTo(1);
        await Assert.That(ordered.WorkerFinished).IsTrue();
        await Assert.That(cancelled.EarlyCalls).IsEqualTo(0);
        await Assert.That(cancelled.EarlyRootCalls).IsEqualTo(0);
        await Assert.That(cancelled.RootCalls).IsEqualTo(0);
        await Assert.That(cancelled.PlaceCalls).IsEqualTo(0);
        await Assert.That(cancelled.WorkerFinished).IsTrue();
        await Assert.That(failure.Observed).IsSameReferenceAs(failure.Expected);
        await Assert.That(failure.CountReads).IsEqualTo(0);
        await Assert.That(closed.Accepted).IsFalse();
        await Assert.That(closed.CountReads).IsEqualTo(1);
        await Assert.That(closed.Enumerations).IsEqualTo(0);
        await Assert.That(closed.PlaceCalls).IsEqualTo(0);
        await VerifyRootOrdering(root);
        await VerifyPlaceIteration(root);
    }

    /// <summary>Checks failure precedence for the three startup stages.</summary>
    /// <param name="root">A valid root and initial folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootOrdering(string root)
    {
        var hint = ExerciseStartupFailure(root, failHint: true);
        var rootFailure = ExerciseStartupFailure(root, failHint: false);
        var invalidName = ExerciseNameBeforePlaces(root, repairName: false);
        var repairedName = ExerciseNameBeforePlaces(root, repairName: true);
        var editedName = ExerciseNameBeforePlaces(root, repairName: true, editEntry: true);
        await Assert.That(hint.Observed).IsSameReferenceAs(hint.Expected);
        await Assert.That(hint.RootCalls).IsEqualTo(0);
        await Assert.That(hint.PlaceReads).IsEqualTo(0);
        await Assert.That(rootFailure.Observed).IsSameReferenceAs(rootFailure.Expected);
        await Assert.That(rootFailure.RootCalls).IsEqualTo(1);
        await Assert.That(rootFailure.PlaceReads).IsEqualTo(0);
        await Assert.That(invalidName.Observed is IOException).IsTrue();
        await Assert.That(invalidName.PlaceReads).IsEqualTo(0);
        await Assert.That(repairedName.Observed is InvalidOperationException).IsTrue();
        await Assert.That(repairedName.PlaceReads).IsEqualTo(1);
        await Assert.That(repairedName.Displayed).IsEqualTo("repaired");
        await Assert.That(editedName.Displayed).IsEqualTo("typed");
        await Assert.That(editedName.PlaceReads).IsEqualTo(1);
    }

    /// <summary>Fails a startup stage before the following one can run.</summary>
    /// <param name="root">The existing root and initial folder.</param>
    /// <param name="failHint">Whether the initial hint should fail before the root.</param>
    /// <returns>The observed failure and later-stage activity.</returns>
    private static (Exception? Observed, Exception Expected, int RootCalls, int PlaceReads) ExerciseStartupFailure(string root, bool failHint)
    {
        var expected = new InvalidOperationException("startup stage failed");
        var calls = 0;
        var places = new ThrowingStartupPlaces();
        var model = new OpenFolderDialog { InitialDirectory = root, RootDirectory = root, FolderName = "\ud800", AddToRecent = false, CustomPlaces = places };
        Func<string, string?> hint = path => failHint ? throw expected : path;
        bool RootExists(string path)
        {
            _ = path;
            _ = Interlocked.Increment(ref calls);
            throw expected;
        }

        Func<string, bool> rootExists = RootExists;
        Exception? observed = null;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, rootExists, hint, null], null)!;
        try
        {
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

        return (observed, expected, Volatile.Read(ref calls), places.CountReads);
    }

    /// <summary>Checks malformed names and a name corrected before startup continues.</summary>
    /// <param name="root">A valid initial folder.</param>
    /// <param name="repairName">Whether to replace the name after backend construction.</param>
    /// <param name="editEntry">Whether a reentrant callback edits the entry before startup.</param>
    /// <returns>The failure and custom-place collection reads.</returns>
    private static (Exception? Observed, int PlaceReads, string? Displayed) ExerciseNameBeforePlaces(string root, bool repairName, bool editEntry = false)
    {
        var places = new ThrowingStartupPlaces();
        var model = new OpenFolderDialog { InitialDirectory = root, FolderName = "\ud800", AddToRecent = false, CustomPlaces = places };
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null], null)!;
        var nameEntry = Backend.GetField("_folderNameEntry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var entry = (nint)nameEntry.GetType().GetField("_entry", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(nameEntry)!;
        if (repairName)
        {
            model.FolderName = "repaired";
        }

        if (editEntry)
        {
            _ = Call("SetEntryText", entry, "typed");
        }

        Exception? observed = null;
        try
        {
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

        return (observed, places.CountReads, EntryText(entry));
    }

    /// <summary>Holds the initial hint and observes whether shortcut work starts before it completes.</summary>
    /// <param name="root">The initial folder and shortcut.</param>
    /// <param name="cancelWhileBlocked">Whether to cancel before releasing the hint.</param>
    /// <returns>The worker ordering and completion observations.</returns>
    private static (int EarlyCalls, int PlaceCalls, int EarlyRootCalls, int RootCalls, bool WorkerFinished) ExerciseHintBeforePlaces(string root, bool cancelWhileBlocked)
    {
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var model = new OpenFolderDialog { InitialDirectory = root, RootDirectory = root, FolderName = cancelWhileBlocked ? "\ud800" : InitialHintName, AddToRecent = false };
        model.CustomPlaces.Add(new(root));
        var earlyCalls = 0;
        var placeCalls = 0;
        var earlyRootCalls = 0;
        var rootCalls = 0;
        bool RootExists(string path)
        {
            _ = path;
            _ = Interlocked.Increment(ref rootCalls);
            if (gate.Finished)
            {
                return true;
            }

            _ = Interlocked.Increment(ref earlyRootCalls);
            return true;
        }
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
        Func<string, bool> rootExists = RootExists;
        Func<Guid, string?, string?> placeResolver = ResolvePlace;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, rootExists, hintResolver, null, placeResolver, null], null)!;
        var state = new InitialHintObservation(root, gate, backend, cancelWhileBlocked, disposeWhileBlocked: false);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        timer.Start();
        try
        {
            _ = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            gate.Release();
            var finished = gate.WaitForFinish();
            return (Volatile.Read(ref earlyCalls), Volatile.Read(ref placeCalls), Volatile.Read(ref earlyRootCalls), Volatile.Read(ref rootCalls), finished);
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
