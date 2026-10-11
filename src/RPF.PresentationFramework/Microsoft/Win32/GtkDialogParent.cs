// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Retains an exported Wayland parent while a GTK chooser uses it.</summary>
/// <param name="lease">The live Wayland export.</param>
/// <param name="handle">The compositor-provided export handle.</param>
internal sealed class GtkDialogParent(IDisposable lease, string handle) : IDisposable
{
    /// <summary>The interval between owner event-pump iterations in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>The maximum wait for a compositor export event in seconds.</summary>
    private const int ExportTimeoutSeconds = 10;

    /// <summary>The owner export lease.</summary>
    private readonly IDisposable _lease = lease;

    /// <summary>The compositor-provided handle.</summary>
    private readonly string _handle = handle;

    /// <inheritdoc />
    public void Dispose() => _lease.Dispose();

    /// <summary>Begins and awaits an owner export while dispatching owner events.</summary>
    /// <param name="owner">The optional managed dialog owner.</param>
    /// <returns>The exported parent, or null when the host cannot export one.</returns>
    internal static GtkDialogParent? TryCreate(Window? owner) => TryCreateWithLifetime(owner, null);

    /// <summary>Exports a parent with optional owner-close cancellation.</summary>
    /// <param name="owner">The optional managed dialog owner.</param>
    /// <param name="lifetime">The GTK owner lifetime, when cancellation is supported.</param>
    /// <returns>The exported parent, or null when unavailable or cancelled.</returns>
    internal static GtkDialogParent? TryCreateWithLifetime(Window? owner, GtkDialogOwnerLifetime? lifetime)
    {
        if (lifetime?.IsCancelled == true || owner?.NativeHost is not IWaylandDialogParentHost host)
        {
            return null;
        }

        string? handle = null;
        var frame = new DispatcherFrame(exitWhenRequested: false, exitOnShutdown: true);
        lifetime?.AddFrame(frame);
        IDisposable? lease = null;
        try
        {
            lease = host.TryExportDialogParent(value =>
            {
                handle = value;
                frame.Continue = false;
            });
            if (lease is null)
            {
                return null;
            }

            var result = CompleteExport(host, frame, () => handle, lifetime, lease);
            if (result is null)
            {
                var cancelledLease = lease;
                lease = null;
                cancelledLease.Dispose();
            }

            return result;
        }
        catch
        {
            lease?.Dispose();
            throw;
        }
        finally
        {
            lifetime?.RemoveFrame(frame);
        }
    }

    /// <summary>Imports the retained parent into the chooser before it is shown.</summary>
    /// <param name="dialog">The GTK chooser widget.</param>
    internal void Apply(nint dialog)
    {
        if (GtkWaylandParent.TrySetParent(dialog, _handle))
        {
            return;
        }

        throw new PlatformNotSupportedException("The GTK chooser cannot import its Wayland owner on this display.");
    }

    /// <summary>Waits for and validates the export.</summary>
    /// <param name="host">The exporting host.</param>
    /// <param name="frame">The export frame.</param>
    /// <param name="getHandle">Reads the compositor token.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="lease">The export lease.</param>
    /// <returns>The retained parent, or null after cancellation.</returns>
    private static GtkDialogParent? CompleteExport(IWaylandDialogParentHost host, DispatcherFrame frame, Func<string?> getHandle, GtkDialogOwnerLifetime? lifetime, IDisposable lease)
    {
        WaitForHandle(host, frame, () => getHandle() is not null);
        if (lifetime?.IsCancelled == true)
        {
            return null;
        }

        var handle = getHandle();
        if (string.IsNullOrEmpty(handle) || handle.Contains('\0'))
        {
            throw new InvalidOperationException("The Wayland compositor did not provide a valid dialog parent handle.");
        }

        return new(lease, handle);
    }

    /// <summary>Pumps the owner on the dispatcher until its export arrives or becomes unavailable.</summary>
    /// <param name="host">The owner host.</param>
    /// <param name="frame">The nested dispatcher frame.</param>
    /// <param name="received">Checks whether the export arrived.</param>
    private static void WaitForHandle(IWaylandDialogParentHost host, DispatcherFrame frame, Func<bool> received)
    {
        if (received())
        {
            return;
        }

        var start = Stopwatch.GetTimestamp();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) =>
        {
            if (!host.IsOpen || Stopwatch.GetElapsedTime(start) >= TimeSpan.FromSeconds(ExportTimeoutSeconds))
            {
                frame.Continue = false;
                return;
            }

            host.Pump();
        };
        try
        {
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }
    }
}
