// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The original list's descriptor count.</summary>
    private const int OriginalMutationPlaceCount = 2;

    /// <summary>The mutation performed while the first shortcut resolver is held.</summary>
    private enum PlaceMutation
    {
        /// <summary>Append a descriptor to the original list.</summary>
        Add,

        /// <summary>Remove the next descriptor from the original list.</summary>
        Remove,

        /// <summary>Clear the original list.</summary>
        Clear,

        /// <summary>Replace the model property without changing the captured list.</summary>
        Replace,
    }

    /// <summary>Checks live list mutation, cancellation and resolver-error precedence.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPlaceMutation()
    {
        var root = Directory.CreateTempSubdirectory("rpf-place-mutation-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "first")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
            var replacement = Directory.CreateDirectory(Path.Combine(root.FullName, "replacement")).FullName;
            var paths = new PlaceMutationPaths(root.FullName, first, second, replacement);
            foreach (var kind in new[] { "folder", "open", "save" })
            {
                foreach (var mutation in Enum.GetValues<PlaceMutation>())
                {
                    var resumed = ExercisePlaceMutation(paths, kind, mutation, cancel: false, failResolver: false);
                    await AssertPlaceMutation(resumed, mutation, cancel: false, failResolver: false);
                    if (mutation != PlaceMutation.Replace)
                    {
                        var cancelled = ExercisePlaceMutation(paths, kind, mutation, cancel: true, failResolver: false);
                        await AssertPlaceMutation(cancelled, mutation, cancel: true, failResolver: false);
                    }
                }

                var failed = ExercisePlaceMutation(paths, kind, PlaceMutation.Add, cancel: false, failResolver: true);
                await AssertPlaceMutation(failed, PlaceMutation.Add, cancel: false, failResolver: true);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that a held resolver exposes the original list enumerator's semantics.</summary>
    /// <param name="result">The captured native and managed observations.</param>
    /// <param name="mutation">The mutation applied to the model.</param>
    /// <param name="cancel">Whether cancellation precedes resolver completion.</param>
    /// <param name="failResolver">Whether the held resolver fails after release.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertPlaceMutation(PlaceMutationResult result, PlaceMutation mutation, bool cancel, bool failResolver)
    {
        await Assert.That(result.ConstructorCalls).IsEqualTo(0);
        await Assert.That(result.State.Mutated).IsTrue();
        await Assert.That(result.State.OwnerCallbacks).IsTrue();
        await Assert.That(result.State.Ticks >= BlockedResponsiveTicks).IsTrue();
        await Assert.That(result.State.Gate.WorkerThread).IsTrue();
        await Assert.That(result.State.WorkerCallbacks).IsTrue();
        await Assert.That(result.State.Gate.TimedOut).IsFalse();
        await Assert.That(result.WorkerFinished).IsTrue();
        await Assert.That(result.Accepted).IsFalse();
        await Assert.That(result.ReturnedWhileBlocked).IsEqualTo(cancel);
        await Assert.That(result.State.CallsWhileHeld).IsEqualTo(1);
        await Assert.That(result.State.Paths.Count).IsEqualTo(mutation == PlaceMutation.Replace ? OriginalMutationPlaceCount : 1);
        if (cancel || mutation == PlaceMutation.Replace)
        {
            await Assert.That(result.Observed).IsNull();
        }
        else if (failResolver)
        {
            await Assert.That(result.Observed).IsSameReferenceAs(result.State.Expected);
        }
        else
        {
            await Assert.That(result.Observed).IsTypeOf<InvalidOperationException>();
        }

        if (mutation != PlaceMutation.Replace)
        {
            return;
        }

        await Assert.That(result.State.OriginalShortcutsRetained).IsTrue();
    }

    /// <summary>Runs one native chooser while changing its original custom-place list.</summary>
    /// <param name="paths">The initial and shortcut folders.</param>
    /// <param name="kind">The folder, open or save chooser kind.</param>
    /// <param name="mutation">The list or property mutation.</param>
    /// <param name="cancel">Whether to cancel while held.</param>
    /// <param name="failResolver">Whether the first resolver fails.</param>
    /// <returns>The captured result.</returns>
    private static PlaceMutationResult ExercisePlaceMutation(PlaceMutationPaths paths, string kind, PlaceMutation mutation, bool cancel, bool failResolver)
    {
        CommonItemDialog model = kind switch
        {
            "folder" => new OpenFolderDialog(),
            "open" => new OpenFileDialog(),
            _ => new SaveFileDialog(),
        };
        model.InitialDirectory = paths.Root;
        model.AddToRecent = false;
        List<FileDialogCustomPlace> places = [new(paths.First), new(paths.Second)];
        model.CustomPlaces = places;
        var state = new PlaceMutationObservation(model, places, paths, mutation, cancel, failResolver);
        Func<Guid, string?, string?> resolver = state.Resolve;
        Func<string, bool> exists = state.Exists;
        Func<string, string?> hint = static path => path;
        object?[] arguments = kind == "folder" ? [model, null, hint, null, resolver, exists] : [model, null, hint, null, resolver, exists, null];
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, null)!;
        var constructorCalls = state.Paths.Count;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.Tick;
        var accepted = false;
        Exception? observed = null;
        timer.Start();
        try
        {
            try
            {
                accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, state.Step);
            }
            catch (TargetInvocationException exception)
            {
                observed = exception.InnerException;
            }
            catch (Exception exception)
            {
                observed = exception;
            }

            var returnedWhileBlocked = state.Gate.Started && !state.Gate.Released && !state.Gate.Finished;
            backend.Dispose();
            state.Gate.Release();
            var finished = state.Gate.WaitForFinish();
            PumpFileInitialCompletion();
            return new(state, constructorCalls, accepted, observed, returnedWhileBlocked, finished);
        }
        finally
        {
            timer.Stop();
            backend.Dispose();
            state.Gate.Release();
            _ = state.Gate.WaitForFinish();
        }
    }

    /// <summary>Observes one mutation using GTK solely on its owning dispatcher thread.</summary>
    /// <param name="model">The chooser model.</param>
    /// <param name="places">The list whose enumerator is captured.</param>
    /// <param name="paths">The initial and shortcut folders.</param>
    /// <param name="mutation">The mutation to perform.</param>
    /// <param name="cancel">Whether to cancel while blocked.</param>
    /// <param name="failResolver">Whether to fail after releasing the resolver.</param>
    private sealed class PlaceMutationObservation(CommonItemDialog model, List<FileDialogCustomPlace> places, PlaceMutationPaths paths, PlaceMutation mutation, bool cancel, bool failResolver)
    {
        /// <summary>The GTK owner thread.</summary>
        private readonly int _owner = Environment.CurrentManagedThreadId;

        /// <summary>Whether every resolver and existence callback ran on a worker.</summary>
        private int _workerCallbacks = 1;

        /// <summary>Gets the held first resolver.</summary>
        internal InitialHintGate Gate { get; } = new(Environment.CurrentManagedThreadId);

        /// <summary>Gets the resolver call order.</summary>
        internal ConcurrentQueue<string?> Paths { get; } = new();

        /// <summary>Gets the resolver failure whose identity must be preserved.</summary>
        internal IOException Expected { get; } = new("held shortcut resolver failed before invalidated enumeration");

        /// <summary>Gets whether all injected worker callbacks stayed off GTK's thread.</summary>
        internal bool WorkerCallbacks => Volatile.Read(ref _workerCallbacks) != 0;

        /// <summary>Gets whether the owner callback remained on GTK's thread.</summary>
        internal bool OwnerCallbacks { get; private set; } = true;

        /// <summary>Gets whether the original list or model property was changed.</summary>
        internal bool Mutated { get; private set; }

        /// <summary>Gets the responsive ticks before mutation.</summary>
        internal int Ticks { get; private set; }

        /// <summary>Gets the number of resolvers entered before releasing the first.</summary>
        internal int CallsWhileHeld { get; private set; }

        /// <summary>Gets whether property replacement preserved both original native shortcuts.</summary>
        internal bool OriginalShortcutsRetained { get; private set; }

        /// <summary>Holds only the first managed resolver without making native calls.</summary>
        /// <param name="knownFolder">The known-folder identifier.</param>
        /// <param name="path">The descriptor path.</param>
        /// <returns>The resolved path.</returns>
        internal string? Resolve(Guid knownFolder, string? path)
        {
            _ = knownFolder;
            ObserveWorker();
            Paths.Enqueue(path);
            if (path != paths.First)
            {
                return path;
            }

            _ = Gate.Resolve(paths.First);
            return failResolver ? throw Expected : path;
        }

        /// <summary>Performs the injected managed existence check off the GTK thread.</summary>
        /// <param name="path">The resolved shortcut.</param>
        /// <returns>Whether it is an existing directory.</returns>
        internal bool Exists(string path)
        {
            ObserveWorker();
            return Directory.Exists(path);
        }

        /// <summary>Mutates the list after the held operation has pumped several owner-thread ticks.</summary>
        /// <param name="sender">The dispatcher timer.</param>
        /// <param name="args">The timer arguments.</param>
        internal void Tick(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;
            OwnerCallbacks &= Environment.CurrentManagedThreadId == _owner;
            if (Mutated || !Gate.Started || Gate.Released)
            {
                return;
            }

            var windows = NativeMethods.Windows();
            try
            {
                var window = FindWindow(windows, message: false);
                if (window == 0)
                {
                    return;
                }

                Ticks++;
                if (Ticks < BlockedResponsiveTicks)
                {
                    return;
                }

                CallsWhileHeld = Paths.Count;
                ApplyMutation();
                Mutated = true;
                if (cancel)
                {
                    NativeMethods.ClickButton(NativeMethods.ResponseWidget(window, Cancel));
                }
                else
                {
                    Gate.Release();
                }
            }
            finally
            {
                NativeMethods.FreeWindows(windows);
            }
        }

        /// <summary>Checks the installed shortcuts after a property replacement and closes the chooser.</summary>
        /// <param name="window">The chooser window.</param>
        /// <param name="message">Whether this is a message window.</param>
        /// <param name="tick">The current native automation tick.</param>
        internal void Step(nint window, bool message, int tick)
        {
            _ = tick;
            OwnerCallbacks &= Environment.CurrentManagedThreadId == _owner;
            if (message || !Mutated || !Gate.Released || mutation != PlaceMutation.Replace)
            {
                return;
            }

            var shortcuts = ReadShortcutFolders(window);
            if (!shortcuts.Contains(paths.First, StringComparer.Ordinal) || !shortcuts.Contains(paths.Second, StringComparer.Ordinal))
            {
                return;
            }

            OriginalShortcutsRetained = Paths.SequenceEqual([paths.First, paths.Second]) && !shortcuts.Contains(paths.Replacement, StringComparer.Ordinal);
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Changes the original list or replaces the model's property.</summary>
        private void ApplyMutation()
        {
            if (mutation == PlaceMutation.Add)
            {
                places.Add(new(paths.Replacement));
                return;
            }

            if (mutation == PlaceMutation.Remove)
            {
                _ = places.Remove(places[1]);
                return;
            }

            if (mutation == PlaceMutation.Clear)
            {
                places.Clear();
                return;
            }

            model.CustomPlaces = [new(paths.Replacement)];
        }

        /// <summary>Records thread affinity without entering GTK from the worker.</summary>
        private void ObserveWorker()
        {
            if (Environment.CurrentManagedThreadId != _owner)
            {
                return;
            }

            Volatile.Write(ref _workerCallbacks, 0);
        }
    }

    /// <summary>Captures one native list-mutation scenario.</summary>
    /// <param name="State">The owner and worker observations.</param>
    /// <param name="ConstructorCalls">The resolver calls during backend construction.</param>
    /// <param name="Accepted">Whether the chooser accepted a selection.</param>
    /// <param name="Observed">The original propagated exception, when present.</param>
    /// <param name="ReturnedWhileBlocked">Whether cancellation returned before the worker was released.</param>
    /// <param name="WorkerFinished">Whether the late worker completed after cleanup.</param>
    private sealed record PlaceMutationResult(PlaceMutationObservation State, int ConstructorCalls, bool Accepted, Exception? Observed, bool ReturnedWhileBlocked, bool WorkerFinished);

    /// <summary>Groups the directories used by a live list-mutation scenario.</summary>
    /// <param name="Root">The initial folder.</param>
    /// <param name="First">The held shortcut.</param>
    /// <param name="Second">The next shortcut.</param>
    /// <param name="Replacement">The added or replacement shortcut.</param>
    private sealed record PlaceMutationPaths(string Root, string First, string Second, string Replacement);
}
