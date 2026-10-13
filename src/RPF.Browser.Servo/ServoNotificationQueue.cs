// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Dispatches drained native notifications after native calls return.</summary>
internal sealed class ServoNotificationQueue
{
    /// <summary>The native frame packet kind.</summary>
    private const uint FrameEventKind = 2;

    /// <summary>Stores the pending native packets and their owned frames.</summary>
    private readonly Queue<Notification> _notifications = new();

    /// <summary>Stores the first screenshot failure until the batch is dispatched.</summary>
    private int? _captureErrorStatus;

    /// <summary>Gets whether notifications or a screenshot failure remain to dispatch.</summary>
    internal bool HasPending => _notifications.Count != 0 || _captureErrorStatus.HasValue;

    /// <summary>Adds a drained native packet and its optional owned frame.</summary>
    /// <param name="packet">The native packet.</param>
    /// <param name="frame">The copied frame, when the packet describes a frame.</param>
    internal void Enqueue(in NativeEvent packet, ServoFrame? frame) => _notifications.Enqueue(new(packet, frame));

    /// <summary>Releases all pending notifications and owned frames.</summary>
    internal void Clear()
    {
        _notifications.Clear();
        _captureErrorStatus = null;
    }

    /// <summary>Publishes queued notifications, retaining undispatched items when a callback throws.</summary>
    /// <typeparam name="TState">The callback state type.</typeparam>
    /// <param name="state">The callback state.</param>
    /// <param name="onLoad">Publishes a native load status.</param>
    /// <param name="onFrame">Publishes an owned frame.</param>
    internal void Dispatch<TState>(TState state, Action<TState, int> onLoad, Action<TState, ServoFrame?> onFrame)
        where TState : class
    {
        while (_notifications.TryDequeue(out var notification))
        {
            if (notification.Packet.Kind == 1)
            {
                onLoad(state, notification.Packet.Status);
            }
            else if (notification.Packet.Kind == FrameEventKind)
            {
                onFrame(state, notification.Frame);
            }
            else
            {
                _captureErrorStatus ??= notification.Packet.Status;
            }
        }

        if (_captureErrorStatus is not int status)
        {
            return;
        }

        _captureErrorStatus = null;
        throw new InvalidOperationException($"The native screenshot failed with status {status}.");
    }

    /// <summary>A native packet and its optional owned frame.</summary>
    /// <param name="Packet">The native packet.</param>
    /// <param name="Frame">The owned frame.</param>
    private readonly record struct Notification(NativeEvent Packet, ServoFrame? Frame);
}
