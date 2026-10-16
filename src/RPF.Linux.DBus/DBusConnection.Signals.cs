// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using Tmds.DBus.Protocol;

namespace RPF.Linux.DBus;

/// <summary>Provides explicitly scheduled daemon signal subscriptions.</summary>
public sealed partial class DBusConnection
{
    /// <summary>Observes name ownership changes until disposed, canceled or disconnected.</summary>
    /// <param name="handler">Receives values and connection completion. The handler must not throw.</param>
    /// <param name="synchronizationContext">An explicit callback context; null uses protocol dispatch without capturing the current context.</param>
    /// <param name="cancellationToken">Cancels registration and the resulting subscription's lifetime.</param>
    /// <returns>A disposable subscription. Callbacks already in flight may finish during removal.</returns>
    /// <remarks>Connection closure produces a completion notification. Explicit subscription disposal does not.</remarks>
    [SuppressMessage("Style", "SST2309", Justification = "Null context permanently means protocol dispatch and default token permanently means no cancellation.")]
    [SuppressMessage("Reliability", "CA2025", Justification = "A canceled registration must finish asynchronously; the late task owns and releases its eventual token.")]
    [SuppressMessage("Maintainability", "CA1508", Justification = "Protocol registration can throw after the task assignment and before ownership transfers; that exceptional path requires cleanup.")]
    public async Task<IDisposable> WatchNameOwnerChangedAsync(
        Action<Notification<DBusNameOwnerChange>> handler,
        SynchronizationContext? synchronizationContext = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        PrepareCall(cancellationToken);
        var watch = new SignalWatch(handler);
        watch.RegisterCancellation(cancellationToken);
        Task<IDisposable>? operation = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            operation = _protocol.WatchSignalAsync(
                sender: Daemon,
                path: DaemonPath,
                @interface: Daemon,
                signal: "NameOwnerChanged",
                reader: ReadNameOwnerChange,
                handler: watch.OnNotification,
                synchronizationContext: synchronizationContext,
                flags: ObserverFlags.EmitOnConnectionClosed,
                state: null).AsTask();
            var subscription = await operation.WaitAsync(cancellationToken).ConfigureAwait(false);
            operation = null;
            watch.Attach(subscription);
            cancellationToken.ThrowIfCancellationRequested();
            return watch;
        }
        catch
        {
            watch.Dispose();
            if (operation is not null)
            {
                _ = DisposeLateSubscriptionAsync(operation);
            }

            throw;
        }
    }

    /// <summary>Reads the daemon's three string signal fields.</summary>
    /// <param name="message">The signal.</param>
    /// <param name="state">Unused reader state.</param>
    /// <returns>The ownership change.</returns>
    private static DBusNameOwnerChange ReadNameOwnerChange(Message message, object? state)
    {
        var reader = message.GetBodyReader();
        return new(reader.ReadString(), reader.ReadString(), reader.ReadString());
    }

    /// <summary>Releases a registration that finishes after the canceled caller stopped waiting.</summary>
    /// <param name="operation">The original registration operation.</param>
    /// <returns>A task that retires a late token or observes its registration failure.</returns>
    [SuppressMessage("Style", "SST1429", Justification = "The canceled caller has left; late registration or cleanup failures must be observed without escaping a fire-and-forget task.")]
    private static async Task DisposeLateSubscriptionAsync(Task<IDisposable> operation)
    {
        try
        {
            var subscription = await operation.ConfigureAwait(false);
            subscription.Dispose();
        }
        catch (Exception)
        {
            // Registration already failed or its canceled owner can no longer receive this late failure.
        }
    }

    /// <summary>Detaches callback state immediately and transfers a possibly late protocol token exactly once.</summary>
    private sealed class SignalWatch : IDisposable
    {
        /// <summary>Protects attachment, cancellation registration and detached callback state.</summary>
#if NET9_0_OR_GREATER
        private readonly Lock _gate = new();
#else
        private readonly object _gate = new();
#endif

        /// <summary>The callback while this watch remains active.</summary>
        private Action<Notification<DBusNameOwnerChange>>? _handler;

        /// <summary>The protocol token after registration has completed.</summary>
        private IDisposable? _subscription;

        /// <summary>The optional cancellation callback registration.</summary>
        private CancellationTokenRegistration _cancellation;

        /// <summary>Whether this watch has retired its ownership.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="SignalWatch"/> class.</summary>
        /// <param name="handler">The application callback.</param>
        internal SignalWatch(Action<Notification<DBusNameOwnerChange>> handler) => _handler = handler;

        /// <summary>Retires this watch once without holding its gate during external cleanup.</summary>
        public void Dispose()
        {
            IDisposable? subscription;
            CancellationTokenRegistration cancellation;
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _handler = null;
                subscription = _subscription;
                _subscription = null;
                cancellation = _cancellation;
                _cancellation = default;
            }

            _ = cancellation.Unregister();
            subscription?.Dispose();
        }

        /// <summary>Installs cancellation without publishing a torn registration or blocking an active callback.</summary>
        /// <param name="cancellationToken">The subscription lifetime.</param>
        internal void RegisterCancellation(CancellationToken cancellationToken)
        {
            var cancellation = cancellationToken.UnsafeRegister(static state => ((SignalWatch)state!).Dispose(), this);
            lock (_gate)
            {
                if (!_disposed)
                {
                    _cancellation = cancellation;
                    return;
                }
            }

            _ = cancellation.Unregister();
        }

        /// <summary>Accepts a completed token or immediately releases it after earlier retirement.</summary>
        /// <param name="subscription">The protocol token.</param>
        internal void Attach(IDisposable subscription)
        {
            lock (_gate)
            {
                if (!_disposed)
                {
                    _subscription = subscription;
                    return;
                }
            }

            subscription.Dispose();
        }

        /// <summary>Invokes an active application callback outside the gate and clears terminal state afterward.</summary>
        /// <param name="notification">A signal value or connection completion.</param>
        internal void OnNotification(Notification<DBusNameOwnerChange> notification)
        {
            Action<Notification<DBusNameOwnerChange>>? handler;
            lock (_gate)
            {
                handler = _handler;
            }

            try
            {
                handler?.Invoke(notification);
            }
            finally
            {
                if (notification.IsCompletion)
                {
                    Dispose();
                }
            }
        }
    }
}
