// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises failure handling during a visible GTK startup wait.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>A captured keyboard callback failure escapes after the blocked startup probe is retired.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StartupKeyboardFailurePropagatesWhileRootProbeIsBlocked()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_STARTUP_KEYBOARD_FAILURE_TESTS") != "1")
        {
            Skip.Test("Run on an isolated GTK display with RPF_STARTUP_KEYBOARD_FAILURE_TESTS=1.");
            return;
        }

        if (!HasIsolatedKeyboardFailureDirectories())
        {
            Skip.Test("Use separate fresh rpf-dialog-test-* data and state directories under the system temporary directory.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-keyboard-failure-");
        var selected = Path.Combine(root.FullName, "selected.txt");
        await File.WriteAllTextAsync(selected, "test");
        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        var expected = new IOException("startup keyboard callback failure");
        var model = new OpenFileDialog { InitialDirectory = root.FullName, RootDirectory = root.FullName, FileName = selected, AddToRecent = false };
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        try
        {
            var result = DriveStartupKeyboardFailure(backend, gate, expected);

            var cleanup = RunOnGtkWorker(() => InspectKeyboardFailureCleanup(backend, result.Probe));

            await Assert.That(result.Injected).IsTrue();
            await Assert.That(result.KeyMonitorConnected).IsTrue();
            await Assert.That(result.Observed).IsSameReferenceAs(expected);
            await Assert.That(gate.Started).IsTrue();
            await Assert.That(gate.WorkerThread).IsTrue();
            await Assert.That(gate.Finished).IsFalse();
            await Assert.That(cleanup.closed).IsTrue();
            await Assert.That(cleanup.cancelled).IsTrue();
            await Assert.That(cleanup.detached).IsTrue();
            await Assert.That(cleanup.presentation).IsFalse();
            await Assert.That(cleanup.keyMonitorDisconnected).IsTrue();
        }
        finally
        {
            gate.Release();
            gate.WaitForFinish();
            _ = RunOnGtkWorker(() =>
            {
                backend.Dispose();
                return true;
            });
            root.Delete(recursive: true);
        }

        await Assert.That(gate.Finished).IsTrue();
        await Assert.That(gate.TimedOut).IsFalse();
    }

    /// <summary>Checks that GTK uses isolated recent-file state directories.</summary>
    /// <returns>Whether both test directories are safe to use.</returns>
    private static bool HasIsolatedKeyboardFailureDirectories()
    {
        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        return IsIsolatedRecentDirectory(data, Path.GetTempPath()) &&
            IsIsolatedRecentDirectory(state, Path.GetTempPath()) &&
            !string.Equals(data, state, StringComparison.Ordinal) && GlibUsesRecentDirectory(data!);
    }

    /// <summary>Observes the chooser and its discarded probe on the GTK owner thread.</summary>
    /// <param name="backend">The chooser backend.</param>
    /// <param name="probe">The previously blocked probe.</param>
    /// <returns>The probe and chooser cleanup state.</returns>
    private static (bool closed, bool cancelled, bool detached, bool presentation, bool keyMonitorDisconnected) InspectKeyboardFailureCleanup(IDisposable backend, object? probe)
    {
        var closed = probe is not null && (bool)probe.GetType().GetField("_closed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(probe)!;
        var cancelled = (bool)Backend.GetProperty("IsCancelled", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var detached = Backend.GetField("_folderRootProbe", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend) is null;
        var presentation = (bool)Backend.GetField("_startupPresentationActive", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var keyMonitorDisconnected = (nuint)Backend.GetField("_startupKeySignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)! == 0;
        return (closed, cancelled, detached, presentation, keyMonitorDisconnected);
    }

    /// <summary>Injects the callback failure while the visible startup probe is blocked.</summary>
    /// <param name="backend">The GTK chooser backend.</param>
    /// <param name="gate">The blocked root probe.</param>
    /// <param name="expected">The failure to capture.</param>
    /// <returns>The observed exception, original probe and injection observations.</returns>
    private static (Exception? Observed, object? Probe, bool Injected, bool KeyMonitorConnected) DriveStartupKeyboardFailure(
        IDisposable backend,
        RootProbeGate gate,
        Exception expected)
    {
        object? probe = null;
        Exception? observed = null;
        var injected = false;
        var keyMonitorConnected = false;
        try
        {
            _ = Drive(
                () => RunOnGtkWorker(() => InvokeBackend(backend, "Show")),
                (window, message, tick) =>
                {
                    _ = window;
                    _ = tick;
                    if (message || !gate.Started || injected)
                    {
                        return;
                    }

                    probe = Backend.GetField("_folderRootProbe", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend);
                    keyMonitorConnected = (nuint)Backend.GetField("_startupKeySignal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)! != 0;
                    injected = true;
                    _ = InvokeBackend(backend, "CaptureStartupKeyboardFailure", expected);
                });
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        return (observed, probe, injected, keyMonitorConnected);
    }
}
