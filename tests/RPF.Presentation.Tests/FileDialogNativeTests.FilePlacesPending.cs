// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks deferred file shortcut resolution and cancellation on real GTK choosers.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFilePlacesPending()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-places-pending-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, FirstPlaceName)).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            foreach (var saving in new[] { false, true })
            {
                foreach (var holdExists in new[] { false, true })
                {
                    foreach (var action in new[] { FileInitialAction.Cancel, FileInitialAction.Dispose, FileInitialAction.Accept })
                    {
                        var result = ExerciseFilePlacesPending(root.FullName, first, second, saving, holdExists, action);
                        await AssertFilePlacesPending(result, action == FileInitialAction.Accept, first, second);
                    }
                }

                await VerifyFilePlaceHintOrdering(root.FullName, saving, failHint: true);
                await VerifyFilePlaceHintOrdering(root.FullName, saving, failHint: false);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the captured native, worker and cancellation observations.</summary>
    /// <param name="result">The observed chooser state.</param>
    /// <param name="completed">Whether startup was released before accepting.</param>
    /// <param name="first">The first shortcut.</param>
    /// <param name="second">The second shortcut.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFilePlacesPending(FilePlacesPendingResult result, bool completed, string first, string second)
    {
        var state = result.State;
        await Assert.That(result.ConstructorCalls).IsEqualTo(0);
        await Assert.That(result.SecondCallsWhileHeld).IsEqualTo(0);
        await Assert.That(result.SecondCalls).IsEqualTo(completed ? 1 : 0);
        await Assert.That(result.EarlyCalls).IsEqualTo(0);
        await Assert.That(state.WorkerThread).IsTrue();
        await Assert.That(state.TimedOut).IsFalse();
        await Assert.That(state.Ticks >= BlockedResponsiveTicks).IsTrue();
        await Assert.That(state.Visible).IsTrue();
        await Assert.That(state.ContentDisabled).IsTrue();
        await Assert.That(state.AcceptHidden).IsTrue();
        await Assert.That(state.CancelEnabled).IsTrue();
        await Assert.That(state.ForcedAcceptSent).IsTrue();
        await Assert.That(state.ReturnedWhileBlocked).IsEqualTo(!completed);
        await Assert.That(state.Accepted).IsEqualTo(completed);
        await Assert.That(state.CorrectFile).IsEqualTo(completed);
        await Assert.That(state.ControlsRestored).IsEqualTo(completed);
        await Assert.That(state.WorkerFinished).IsTrue();
        await Assert.That(state.DisposedAfterLateCompletion).IsTrue();
        string[] expectedPlaces = completed ? [first, second] : [];
        List<string> actualPlaces = [];
        foreach (var path in result.Places)
        {
            if (path == first || path == second)
            {
                actualPlaces.Add(path);
            }
        }

        await Assert.That(actualPlaces.SequenceEqual(expectedPlaces)).IsTrue();
    }

    /// <summary>Holds one shortcut operation while exercising a file chooser.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="first">The first shortcut.</param>
    /// <param name="second">The second shortcut.</param>
    /// <param name="saving">Whether this is a save chooser.</param>
    /// <param name="holdExists">Whether to hold the existence check instead of the resolver.</param>
    /// <param name="action">The operation to perform while held.</param>
    /// <returns>The observed native and managed state.</returns>
    private static FilePlacesPendingResult ExerciseFilePlacesPending(string root, string first, string second, bool saving, bool holdExists, FileInitialAction action)
    {
        var file = Path.Combine(root, saving ? "places-save.txt" : "places-open.txt");
        if (!saving)
        {
            File.WriteAllText(file, "test");
        }

        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.AddToRecent = false;
        model.CustomPlaces.Add(new(first));
        model.CustomPlaces.Add(new(second));
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        var probe = new FilePlaceProbe(gate, first, second, holdExists);
        Func<Guid, string?, string?> resolver = probe.Resolve;
        Func<string, bool> exists = probe.Exists;
        Func<string, string?> hint = probe.Hint;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, hint, null, resolver, exists, null], null)!;
        var constructorCalls = probe.Calls;
        var state = new FileInitialPendingObservation(gate, backend, action, saving, file, root);
        var secondCallsWhileHeld = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            if (gate.Started && !gate.Released)
            {
                secondCallsWhileHeld = Math.Max(secondCallsWhileHeld, probe.SecondCalls);
            }

            state.ObserveBlocked(null, EventArgs.Empty);
        };
        timer.Start();
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            var returnedWhileBlocked = gate.Started && !gate.Released && !gate.Finished;
            var correctFile = accepted && ((string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!).SequenceEqual([file]);
            var dialog = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var places = dialog == 0 ? [] : ReadShortcutFolders(dialog);
            backend.Dispose();
            gate.Release();
            var finished = gate.WaitForFinish();
            PumpFileInitialCompletion();
            dialog = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            var observation = CreateFilePlaceObservation(accepted, correctFile, gate, state, returnedWhileBlocked, finished, dialog == 0);
            return new(observation, constructorCalls, secondCallsWhileHeld, probe.SecondCalls, probe.EarlyCalls, places);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Captures the final chooser observation.</summary>
    /// <param name="accepted">Whether the chooser accepted.</param>
    /// <param name="correctFile">Whether the expected file was returned.</param>
    /// <param name="gate">The blocked operation.</param>
    /// <param name="state">The captured chooser state.</param>
    /// <param name="returnedWhileBlocked">Whether the chooser returned before release.</param>
    /// <param name="finished">Whether the worker finished.</param>
    /// <param name="disposed">Whether the native dialog was disposed.</param>
    /// <returns>The final observation.</returns>
    private static FileInitialPendingResult CreateFilePlaceObservation(
        bool accepted,
        bool correctFile,
        InitialHintGate gate,
        FileInitialPendingObservation state,
        bool returnedWhileBlocked,
        bool finished,
        bool disposed) =>
        new(
            accepted,
            correctFile,
            gate.WorkerThread,
            gate.TimedOut,
            state.Ticks,
            state.Visible,
            state.ContentDisabled,
            state.AcceptHidden,
            state.CancelEnabled,
            state.ForcedAcceptSent,
            returnedWhileBlocked,
            state.ControlsRestored,
            finished,
            disposed);

    /// <summary>Verifies that initial-hint failures precede custom-place collection failures.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="saving">Whether this is a save chooser.</param>
    /// <param name="failHint">Whether the initial hint fails before the custom-place collection is accessed.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFilePlaceHintOrdering(string root, bool saving, bool failHint)
    {
        var expected = new IOException("file hint failed before custom places");
        var places = new ThrowingStartupPlaces();
        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.AddToRecent = false;
        model.CustomPlaces = places;
        Func<string, string?> hint = path => failHint ? throw expected : path;
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, hint, null, null, null, null], null)!;
        var constructorReads = places.CountReads;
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

        await Assert.That(constructorReads).IsEqualTo(0);
        await Assert.That(places.CountReads).IsEqualTo(failHint ? 0 : 1);
        if (failHint)
        {
            await Assert.That(observed).IsSameReferenceAs(expected);
        }
        else
        {
            await Assert.That(observed).IsTypeOf<InvalidOperationException>();
            await Assert.That(observed!.Message).IsEqualTo("custom places accessed too early");
        }
    }

    /// <summary>Tracks shortcut resolution and can hold the first shortcut operation.</summary>
    /// <param name="gate">The gate for the first operation.</param>
    /// <param name="first">The first shortcut.</param>
    /// <param name="second">The second shortcut.</param>
    /// <param name="holdExists">Whether to hold the existence check.</param>
    private sealed class FilePlaceProbe(InitialHintGate gate, string first, string second, bool holdExists)
    {
        /// <summary>The total resolver calls.</summary>
        private int _calls;

        /// <summary>The second shortcut resolver calls.</summary>
        private int _secondCalls;

        /// <summary>The resolver calls before the hint completed.</summary>
        private int _earlyCalls;

        /// <summary>Whether the hint has finished.</summary>
        private int _hintFinished;

        /// <summary>Gets the total resolver calls.</summary>
        public int Calls => Volatile.Read(ref _calls);

        /// <summary>Gets the second shortcut resolver calls.</summary>
        public int SecondCalls => Volatile.Read(ref _secondCalls);

        /// <summary>Gets the resolver calls before the hint completed.</summary>
        public int EarlyCalls => Volatile.Read(ref _earlyCalls);

        /// <summary>Resolves and records a shortcut.</summary>
        /// <param name="knownFolder">The known folder identifier.</param>
        /// <param name="path">The shortcut path.</param>
        /// <returns>The resolved path.</returns>
        public string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            _ = Interlocked.Increment(ref _calls);
            if (Volatile.Read(ref _hintFinished) == 0)
            {
                _ = Interlocked.Increment(ref _earlyCalls);
            }

            if (string.Equals(path, second, StringComparison.Ordinal))
            {
                _ = Interlocked.Increment(ref _secondCalls);
            }

            return !holdExists && string.Equals(path, first, StringComparison.Ordinal) ? gate.Resolve(path!) : path;
        }

        /// <summary>Checks whether a shortcut exists.</summary>
        /// <param name="path">The shortcut path.</param>
        /// <returns>Whether the directory exists.</returns>
        public bool Exists(string path)
        {
            if (holdExists && string.Equals(path, first, StringComparison.Ordinal))
            {
                _ = gate.Resolve(path);
            }

            return Directory.Exists(path);
        }

        /// <summary>Records completion of the initial hint.</summary>
        /// <param name="path">The hint path.</param>
        /// <returns>The unchanged path.</returns>
        public string? Hint(string path)
        {
            Volatile.Write(ref _hintFinished, 1);
            return path;
        }
    }

    /// <summary>Captures one held shortcut operation and the file chooser state.</summary>
    /// <param name="State">The chooser observations.</param>
    /// <param name="ConstructorCalls">The resolver calls during construction.</param>
    /// <param name="SecondCallsWhileHeld">The later shortcut calls before release.</param>
    /// <param name="SecondCalls">The later shortcut calls after completion or cancellation.</param>
    /// <param name="EarlyCalls">The resolver calls before the initial hint completed.</param>
    /// <param name="Places">The native shortcuts in display order.</param>
    private sealed record FilePlacesPendingResult(FileInitialPendingResult State, int ConstructorCalls, int SecondCallsWhileHeld, int SecondCalls, int EarlyCalls, string[] Places);
}
