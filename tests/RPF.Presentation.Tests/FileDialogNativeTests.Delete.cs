// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Receives a GTK widget destruction notification.</summary>
    /// <param name="widget">The destroyed widget.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void DestroyNotice(nint widget, nint data);

    /// <summary>Checks whether a window-manager close destroys the chooser before backend cleanup.</summary>
    /// <returns>The cancellation and lifetime observations.</returns>
    private static (bool Accepted, bool DestroyedBeforeDispose, bool DestroyedAfterDispose) ObserveChooserClose()
    {
        using var backend = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        var window = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        _ = NativeMethods.CloseTestRef(window);
        var destroyed = false;
        DestroyNotice callback = (_, _) => destroyed = true;
        _ = NativeMethods.CloseTestConnect(window, "destroy", Marshal.GetFunctionPointerForDelegate(callback), 0, 0, 0);
        try
        {
            var sent = false;
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (current, message, tick) =>
            {
                if (message || sent || tick < SelectionTick)
                {
                    return;
                }

                sent = true;
                NativeMethods.CloseTestWindow(current);
            });
            var before = destroyed;
            backend.Dispose();
            return (accepted, before, destroyed);
        }
        finally
        {
            backend.Dispose();
            NativeMethods.HiddenSettingsUnref(window);
            GC.KeepAlive(callback);
        }
    }

    /// <summary>Closes a validation message through GTK's native close request.</summary>
    /// <returns>Whether the modal message returned after the close request.</returns>
    private static bool ObserveMessageClose()
    {
        using var backend = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        var sent = false;
        _ = Drive(() => InvokeBackend(backend, "Message", "Validation message"), (window, message, _) =>
        {
            if (!message || sent)
            {
                return;
            }

            sent = true;
            NativeMethods.CloseTestWindow(window);
        });
        return sent;
    }

    /// <summary>Closes the chooser after its native loop returns but before backend disposal.</summary>
    /// <param name="folder">An existing selected folder.</param>
    /// <returns>The acceptance and subsequent cancellation observations.</returns>
    private static (bool Accepted, bool Cancelled, bool StillVisible) ObserveCloseAfterAcceptance(string folder)
    {
        using var backend = CreateBackend(new OpenFolderDialog { InitialDirectory = folder, AddToRecent = false });
        var window = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
        var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (current, message, tick) =>
        {
            if (message)
            {
                return;
            }

            SelectFolderWhenLoaded(current, tick, folder);
        });
        NativeMethods.CloseTestWindow(window);
        var cancelledProperty = Backend.GetProperty("IsCancelled", BindingFlags.Instance | BindingFlags.NonPublic)!;
        const int eventLimit = 128;
        for (var count = 0; count < eventLimit && !(bool)cancelledProperty.GetValue(backend)!; count++)
        {
            _ = Call("Iterate", 0);
        }

        return (accepted, (bool)cancelledProperty.GetValue(backend)!, NativeMethods.Visible(window) != 0);
    }

    /// <summary>Checks native close observations for choosers and validation messages.</summary>
    /// <param name="close">The chooser destruction observations.</param>
    /// <param name="messageClosed">Whether the message close returned.</param>
    /// <param name="afterAcceptance">The close observation after acceptance.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyNativeClose(
        (bool Accepted, bool DestroyedBeforeDispose, bool DestroyedAfterDispose) close,
        bool messageClosed,
        (bool Accepted, bool Cancelled, bool StillVisible) afterAcceptance)
    {
        await Assert.That(close.Accepted).IsFalse();
        await Assert.That(close.DestroyedBeforeDispose).IsFalse();
        await Assert.That(close.DestroyedAfterDispose).IsTrue();
        await Assert.That(messageClosed).IsTrue();
        await Assert.That(afterAcceptance.Accepted).IsTrue();
        await Assert.That(afterAcceptance.Cancelled).IsTrue();
        await Assert.That(afterAcceptance.StillVisible).IsTrue();
    }

    /// <summary>Native calls used to observe chooser close and lifetime.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Keeps the GTK object alive while its destruction is observed.</summary>
        /// <param name="widget">The GTK object.</param>
        /// <returns>The borrowed GTK object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_ref")]
        internal static partial nint CloseTestRef(nint widget);

        /// <summary>Connects the destruction observer.</summary>
        /// <param name="widget">The GTK object.</param>
        /// <param name="signal">The signal name.</param>
        /// <param name="callback">The managed callback.</param>
        /// <param name="data">The callback data.</param>
        /// <param name="destroy">The destroy notifier.</param>
        /// <param name="flags">The connection flags.</param>
        /// <returns>The signal handler identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nuint CloseTestConnect(nint widget, string signal, nint callback, nint data, nint destroy, int flags);

        /// <summary>Requests a native window-manager close.</summary>
        /// <param name="window">The GTK window.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_close")]
        internal static partial void CloseTestWindow(nint window);
    }
}
