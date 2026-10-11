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
    /// <summary>Maximum restored-control ticks to wait for GTK's initial selection.</summary>
    private const int InitialNameSelectionTicks = 20;

    /// <summary>Checks the initial file name survives a forced response during shortcut discovery.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyFilePlacesInitialName()
    {
        var root = Directory.CreateTempSubdirectory("rpf-file-place-initial-name-");
        try
        {
            var place = Directory.CreateDirectory(Path.Combine(root.FullName, "shortcut")).FullName;
            foreach (var saving in new[] { false, true })
            {
                var file = Path.Combine(root.FullName, saving ? "prefilled-save.txt" : "prefilled-open.txt");
                var result = ExerciseFilePlacesInitialName(root.FullName, place, file, saving);
                await Assert.That(result.ForcedAcceptSent).IsTrue();
                await Assert.That(result.Ticks >= BlockedResponsiveTicks).IsTrue();
                await Assert.That(result.WorkerThread).IsTrue();
                await Assert.That(result.WorkerFinished).IsTrue();
                await Assert.That(result.TimedOut).IsFalse();
                await Assert.That(result.ControlsRestored).IsTrue();
                await Assert.That(result.SelectedNames.SequenceEqual([file])).IsTrue();
                await Assert.That(result.Accepted).IsFalse();
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Observes GTK's selection without setting it through automation.</summary>
    /// <param name="root">The initial directory.</param>
    /// <param name="place">The shortcut whose resolver is held.</param>
    /// <param name="file">The prefilled file name.</param>
    /// <param name="saving">Whether to use a save chooser.</param>
    /// <returns>The native and worker observations.</returns>
    private static FilePlacesInitialNameResult ExerciseFilePlacesInitialName(string root, string place, string file, bool saving)
    {
        if (!saving)
        {
            File.WriteAllText(file, "test");
        }

        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.FileName = file;
        model.AddToRecent = false;
        model.CustomPlaces.Add(new(place));
        var gate = new InitialHintGate(Environment.CurrentManagedThreadId);
        Func<Guid, string?, string?> resolver = (_, path) => gate.Resolve(path!);
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, resolver, null, null], null)!;
        var state = new FileInitialPendingObservation(gate, backend, FileInitialAction.Accept, saving, file, root);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += state.ObserveBlocked;
        timer.Start();
        var controlsRestored = false;
        var restoredTicks = 0;
        string[] selectedNames = [];
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                if (message || !gate.Released || tick < SelectionTick || CurrentFolder(window) != root)
                {
                    return;
                }

                var chooser = FindHiddenChooser(window);
                var accept = NativeMethods.ResponseWidget(window, Accept);
                controlsRestored = chooser != 0 && accept != 0 && NativeMethods.Visible(accept) != 0 &&
                    NativeMethods.InitialHintSensitive(chooser) != 0 && NativeMethods.InitialHintSensitive(accept) != 0;
                if (!controlsRestored)
                {
                    return;
                }

                selectedNames = SelectedNames(window);
                restoredTicks++;
                if (!selectedNames.SequenceEqual([file]) && restoredTicks < InitialNameSelectionTicks)
                {
                    return;
                }

                NativeMethods.Respond(window, Cancel);
            });
            gate.Release();
            var finished = gate.WaitForFinish();
            return new(accepted, state.ForcedAcceptSent, state.Ticks, gate.WorkerThread, finished, gate.TimedOut, controlsRestored, selectedNames);
        }
        finally
        {
            timer.Stop();
            gate.Release();
            _ = gate.WaitForFinish();
        }
    }

    /// <summary>Captures the native selection and startup observations.</summary>
    /// <param name="Accepted">Whether the chooser accepted a response.</param>
    /// <param name="ForcedAcceptSent">Whether Accept was emitted during discovery.</param>
    /// <param name="Ticks">The responsive ticks while the resolver was blocked.</param>
    /// <param name="WorkerThread">Whether the resolver ran off the owner thread.</param>
    /// <param name="WorkerFinished">Whether the resolver completed.</param>
    /// <param name="TimedOut">Whether the resolver watchdog expired.</param>
    /// <param name="ControlsRestored">Whether GTK controls were restored.</param>
    /// <param name="SelectedNames">The native selection after restoration.</param>
    private sealed record FilePlacesInitialNameResult(
        bool Accepted,
        bool ForcedAcceptSent,
        int Ticks,
        bool WorkerThread,
        bool WorkerFinished,
        bool TimedOut,
        bool ControlsRestored,
        string[] SelectedNames);
}
