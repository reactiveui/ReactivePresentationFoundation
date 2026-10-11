// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks held startup Return across native Wayland keyboard focus changes.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyWaylandHeldFileReturn()
    {
        var root = Directory.CreateTempSubdirectory("rpf-wayland-held-return-");
        try
        {
            var path = Path.Combine(root.FullName, "selected.txt");
            await File.WriteAllTextAsync(path, "test");
            foreach (var saving in new[] { false, true })
            {
                foreach (var releaseOutside in new[] { true, false })
                {
                    await VerifyWaylandHeldFileReturnCase(root.FullName, saving ? Path.Combine(root.FullName, "saved.txt") : path, saving, releaseOutside);
                }
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs one native focus round trip.</summary>
    /// <param name="root">The chooser root.</param>
    /// <param name="path">The selected path.</param>
    /// <param name="saving">Whether to save.</param>
    /// <param name="releaseOutside">Whether to release outside the chooser.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyWaylandHeldFileReturnCase(string root, string path, bool saving, bool releaseOutside)
    {
        FileDialog model = saving ? new SaveFileDialog() : new OpenFileDialog();
        model.InitialDirectory = root;
        model.RootDirectory = root;
        model.FileName = path;
        model.AddToRecent = false;
        var gate = new RootProbeGate(RunOnGtkWorker(static () => Environment.CurrentManagedThreadId));
        Func<string, bool> exists = gate.Exists;
        var backend = RunOnGtkWorker(() => (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, exists], null)!);
        var witness = RunOnGtkWorker(() => new WaylandHeldFocusWitness((nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!));
        var state = new WaylandHeldReturnObservation(gate, path, saving, releaseOutside);
        try
        {
            var accepted = Drive(() => RunOnGtkWorker(() => (bool)InvokeBackend(backend, "Show")!), state.Step);
            await Assert.That(state.TimeoutDiagnostic).IsNull();
            await Assert.That(witness.NativeSeatFocusLost).IsTrue();
            await Assert.That(state.FocusLost).IsTrue();
            await Assert.That(state.FocusReturned).IsTrue();
            await Assert.That(state.Released).IsTrue();
            await Assert.That(state.FreshSent).IsTrue();
            await Assert.That(gate.TimedOut).IsFalse();
            await Assert.That(accepted).IsTrue();
            var names = RunOnGtkWorker(() => (string[])Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!);
            await Assert.That(names.SequenceEqual([path])).IsTrue();
        }
        finally
        {
            _ = RunOnGtkWorker(() =>
            {
                state.Detach();
                witness.Detach();
                backend.Dispose();
                return true;
            });
            gate.Release();
            gate.WaitForFinish();
        }
    }
}
