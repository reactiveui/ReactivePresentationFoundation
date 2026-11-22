// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The GLib default idle source priority.</summary>
    private const int DefaultIdlePriority = 200;

    /// <summary>The GLib default event source priority.</summary>
    private const int DefaultSourcePriority = 0;

    /// <summary>The name of the selected child folder.</summary>
    private const string QueuedChildName = "child";

    /// <summary>A one-shot native GLib source callback.</summary>
    /// <param name="window">The native chooser.</param>
    /// <returns>Zero to remove the source.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int QueuedCancelCallback(nint window);

    /// <summary>Checks that native cancellation queued before validation publication wins.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyQueuedCancelBeforeReadyAcceptance(string root)
    {
        var folder = Directory.CreateDirectory(Path.Combine(root, "queued-cancel")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, QueuedChildName)).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(folder, "previous")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = previous, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using var gate = new PendingAcceptanceGate();
        var clicked = false;
        var readyBeforePump = false;
        var cancellationDispatched = false;
        uint source = 0;
        QueuedCancelCallback callback = window =>
        {
            source = 0;
            cancellationDispatched = true;
            NativeMethods.Respond(window, Cancel);
            return 0;
        };
        bool? result;
        try
        {
            gate.Start();
            result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (!clicked)
                {
                    clicked = SubmitQueuedAcceptance(window, tick, folder, child);
                    return;
                }

                if (readyBeforePump || gate.PendingTicket is not { } ticket)
                {
                    return;
                }

                // The owner thread does not pump GTK between queuing Cancel and observing the published result.
                source = NativeMethods.AddQueuedCancel(0, Marshal.GetFunctionPointerForDelegate(callback), window, 0);
                readyBeforePump = PublishQueuedAcceptance(ticket, gate);
            });
        }
        finally
        {
            gate.Release();
            if (source != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(source);
            }

            GC.KeepAlive(callback);
        }

        await Assert.That(readyBeforePump).IsTrue();
        await Assert.That(cancellationDispatched).IsTrue();
        await Assert.That(result).IsFalse();
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(dialog.FolderName).IsEqualTo(previous);
        await Assert.That(gate.WaitForWorkers()).IsTrue();
    }

    /// <summary>Checks that queued keyboard input reaches Cancel before a ready acceptance.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyQueuedKeyboardCancelBeforeReadyAcceptance(string root)
    {
        var nested = Environment.GetEnvironmentVariable("RPF_NESTED_WESTON_PID") is not null;
        if (Environment.GetEnvironmentVariable("GDK_BACKEND") != "x11" && !nested)
        {
            return;
        }

        const nuint shiftLeft = 0xffe1;
        var folder = Directory.CreateDirectory(Path.Combine(root, "queued-keyboard-cancel")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, QueuedChildName)).FullName;
        var previous = Directory.CreateDirectory(Path.Combine(folder, "previous")).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, FolderName = previous, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using var gate = new PendingAcceptanceGate();
        var clicked = false;
        var injected = false;
        var readyBeforePump = false;
        bool? result;
        try
        {
            gate.Start();
            result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    NativeMethods.Respond(window, Cancel);
                    return;
                }

                if (!clicked)
                {
                    clicked = SubmitQueuedAcceptance(window, tick, folder, child);
                    return;
                }

                if (readyBeforePump || gate.PendingTicket is not { } ticket)
                {
                    return;
                }

                var witness = nested ? CreateQueuedWaylandKeyboardWitness(window) : default;
                var shiftSent = SendChooserKey(window, shiftLeft);
                var escapeSent = SendEscape(window);
                SynchronizeQueuedKeyboard(window, nested, witness);
                injected = shiftSent && escapeSent;
                readyBeforePump = PublishQueuedAcceptance(ticket, gate);
            });
        }
        finally
        {
            gate.Release();
        }

        await Assert.That(injected).IsTrue();
        await Assert.That(readyBeforePump).IsTrue();
        await Assert.That(result).IsFalse();
        await Assert.That(events).IsEqualTo(0);
        await Assert.That(dialog.FolderName).IsEqualTo(previous);
        await Assert.That(gate.WaitForWorkers()).IsTrue();
    }

    /// <summary>Waits for the injected key to reach the relevant native connection.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <param name="nested">Whether the private nested Wayland runner is active.</param>
    /// <param name="witness">The Wayland connection and keyboard identifier, when nested.</param>
    private static void SynchronizeQueuedKeyboard(nint window, bool nested, (int Descriptor, uint Keyboard) witness)
    {
        if (nested)
        {
            WaitForQueuedWaylandEscape(witness);
            return;
        }

        var gdkWindow = NativeMethods.EscapeGdkWindow(window);
        var display = NativeMethods.EscapeXDisplay(NativeMethods.EscapeGdkDisplay(gdkWindow));
        _ = NativeMethods.EscapeSync(display, 0);
    }

    /// <summary>Submits the native folder selection when loading completes.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="tick">The automation tick.</param>
    /// <param name="folder">The expected current folder.</param>
    /// <param name="child">The requested child.</param>
    /// <returns>Whether Select was clicked.</returns>
    private static bool SubmitQueuedAcceptance(nint window, int tick, string folder, string child)
    {
        var entry = FindFolderNameEntry(window);
        if (tick < SelectionTick || entry == 0 || CurrentFolder(window) != folder)
        {
            return false;
        }

        _ = Call(EntrySetterName, entry, child);
        ClickFolderSelect(window);
        return true;
    }

    /// <summary>Checks that an always-ready GLib source cannot starve published acceptance.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAcceptanceWithRepeatingIdle(string root)
    {
        await VerifyAcceptanceWithRepeatingSource(root, DefaultIdlePriority, "repeating-idle");
        await VerifyAcceptanceWithRepeatingSource(root, DefaultSourcePriority, "repeating-default-priority");
    }

    /// <summary>Checks acceptance while a bounded, continuously ready GLib source competes for dispatch.</summary>
    /// <param name="root">The owned fixture root.</param>
    /// <param name="priority">The priority of the competing source.</param>
    /// <param name="directory">The unique scenario directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyAcceptanceWithRepeatingSource(string root, int priority, string directory)
    {
        const int MaximumIdleCallbacks = 1000;
        var folder = Directory.CreateDirectory(Path.Combine(root, directory)).FullName;
        var child = Directory.CreateDirectory(Path.Combine(folder, QueuedChildName)).FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false };
        var events = 0;
        dialog.FolderOk += (_, _) => events++;
        using var gate = new PendingAcceptanceGate();
        var clicked = false;
        var readyBeforePump = false;
        var callbacks = 0;
        uint source = 0;
        QueuedCancelCallback callback = _ =>
        {
            callbacks++;
            if (callbacks < MaximumIdleCallbacks)
            {
                return 1;
            }

            source = 0;
            return 0;
        };
        bool? result;
        try
        {
            gate.Start();
            result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
            {
                if (!clicked)
                {
                    clicked = SubmitQueuedAcceptance(window, tick, folder, child);
                }
                else if (!readyBeforePump && gate.PendingTicket is { } ticket)
                {
                    source = NativeMethods.AddQueuedCancel(priority, Marshal.GetFunctionPointerForDelegate(callback), window, 0);
                    readyBeforePump = PublishQueuedAcceptance(ticket, gate);
                }
            });
        }
        finally
        {
            gate.Release();
            if (source != 0)
            {
                _ = NativeMethods.RemoveQueuedCancel(source);
            }

            GC.KeepAlive(callback);
        }

        await Assert.That(readyBeforePump).IsTrue();
        await Assert.That(result).IsTrue();
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(dialog.FolderName).IsEqualTo(child);
        await Assert.That(callbacks < MaximumIdleCallbacks && (priority == DefaultIdlePriority || callbacks > 0)).IsTrue();
    }

    /// <summary>Releases validation and waits for publication without pumping native events.</summary>
    /// <param name="ticket">The production queue ticket.</param>
    /// <param name="gate">The occupied workers.</param>
    /// <returns>Whether the real probe published its result.</returns>
    private static bool PublishQueuedAcceptance(object ticket, PendingAcceptanceGate gate)
    {
        Delegate? action = null;
        foreach (var field in ticket.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (field.GetValue(ticket) is Delegate candidate)
            {
                action = candidate;
                break;
            }
        }

        var target = action!.Target!;
        object? probe = null;
        foreach (var field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            var candidate = field.GetValue(target);
            if (candidate?.GetType().Name == "GtkFolderAcceptanceProbe")
            {
                probe = candidate;
                break;
            }
        }

        var ready = probe!.GetType().GetField("_ready", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var sync = (Lock)probe.GetType().GetField("_gate", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(probe)!;
        gate.Release();
        return SpinWait.SpinUntil(
            () =>
            {
                lock (sync)
                {
                    return (bool)ready.GetValue(probe)!;
                }
            },
            TimeSpan.FromSeconds(BlockedTimeoutSeconds));
    }

    /// <summary>Independent GLib automation declarations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Queues a callback for the next GTK pump.</summary>
        /// <param name="priority">The native source priority.</param>
        /// <param name="callback">The rooted native callback.</param>
        /// <param name="data">The native chooser.</param>
        /// <param name="notify">The optional destroy notification.</param>
        /// <returns>The source identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_idle_add_full")]
        internal static partial uint AddQueuedCancel(int priority, nint callback, nint data, nint notify);

        /// <summary>Removes an undispatched callback before its chooser is destroyed.</summary>
        /// <param name="source">The source identifier.</param>
        /// <returns>Whether the source existed.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
        internal static partial int RemoveQueuedCancel(uint source);
    }
}
