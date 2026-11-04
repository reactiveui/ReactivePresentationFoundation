// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Pumps GTK events inside a real nested RPF dispatcher frame.</summary>
internal static class GtkDialogLoop
{
    /// <summary>The maximum native event burst before dispatcher work resumes.</summary>
    private const int EventBurst = 128;

    /// <summary>The event-pump timer interval in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>The native response signal signature.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="response">The selected response.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ResponseHandler(nint dialog, int response, nint data);

    /// <summary>Handles a native close request after GTK emits its dialog response.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="nativeEvent">The native delete event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero to leave destruction to the owner.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DeleteHandler(nint dialog, nint nativeEvent, nint data);

    /// <summary>Shows a GTK dialog without blocking managed timers or window repainting.</summary>
    /// <param name="dialog">The native dialog.</param>
    /// <param name="checkCallback">Checks for errors captured by native callbacks.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <returns>The selected response identifier.</returns>
    internal static int Run(nint dialog, Action? checkCallback = null, GtkDialogOwnerLifetime? lifetime = null)
    {
        var response = 0;
        var frame = new DispatcherFrame();
        lifetime?.AddFrame(frame);
        ResponseHandler handler = (_, value, _) =>
        {
            response = value;
            frame.Continue = false;
        };
        var signal = NativeMethods.Connect(dialog, "response", Marshal.GetFunctionPointerForDelegate(handler), 0, 0, 0);
        DeleteHandler preventDestroy = static (_, _, _) => 1;
        var deleteSignal = NativeMethods.Connect(dialog, "delete-event", Marshal.GetFunctionPointerForDelegate(preventDestroy), 0, 0, 0);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) =>
        {
            checkCallback?.Invoke();
            if (Application.CurrentOrNull is { } app && app.CheckAccess())
            {
                app.PumpWindows();
            }

            for (var count = 0; count < EventBurst && lifetime?.IsCancelled != true && NativeMethods.EventsPending() != 0; count++)
            {
                _ = NativeMethods.Iterate(0);
                checkCallback?.Invoke();
            }
        };
        try
        {
            if (lifetime?.IsCancelled == true)
            {
                return response;
            }

            NativeMethods.ShowAll(dialog);
            checkCallback?.Invoke();
            if (lifetime?.IsCancelled == true)
            {
                return response;
            }

            NativeMethods.Present(dialog);
            checkCallback?.Invoke();
            timer.Start();
            Dispatcher.PushFrame(frame);
            return response;
        }
        finally
        {
            timer.Stop();
            NativeMethods.Disconnect(dialog, deleteSignal);
            NativeMethods.Disconnect(dialog, signal);
            lifetime?.RemoveFrame(frame);
            GC.KeepAlive(handler);
            GC.KeepAlive(preventDestroy);
        }
    }
}
