using System.Runtime.CompilerServices;
using Tmds.DBus.Protocol;
using RpfBus = RPF.Linux.DBus.DBusConnection;

internal static partial class Program
{
    private sealed class Target(string name)
    {
        internal readonly byte[] Payload = new byte[4096];
        internal readonly TaskCompletionSource<bool> Received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int Calls;
        internal void OnSignal(Notification<RPF.Linux.DBus.DBusNameOwnerChange> notification)
        {
            if (notification.HasValue && notification.Value.Name == name && notification.Value.NewOwner.Length != 0)
            {
                Interlocked.Increment(ref Calls);
                Received.TrySetResult(true);
            }
        }
    }

    private sealed record WatchState(WeakReference Target, WeakReference Payload, IDisposable Handle,
        CancellationTokenSource Token, int ObservedCalls) : IDisposable
    {
        public void Dispose() { Handle.Dispose(); Token.Dispose(); }
    }

    private sealed record SessionState(WeakReference Wrapper, WeakReference Protocol, CancellationTokenSource Token);

    private static async Task<object> LifetimeAsync(string address)
    {
        using var receiver = await RpfBus.ConnectAsync(address).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        using var publisher = await RpfBus.ConnectAsync(address).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        using var active = await CreateWatchAsync(receiver, publisher, "active").ConfigureAwait(false);
        using var removed = await CreateWatchAsync(receiver, publisher, "dispose").ConfigureAwait(false);
        using var canceled = await CreateWatchAsync(receiver, publisher, "cancel").ConfigureAwait(false);
        // Dispose/cancel after acquisition, keeping both returned handles and token sources strongly alive.
        removed.Handle.Dispose();
        canceled.Token.Cancel();
        _ = await receiver.GetIdAsync().ConfigureAwait(false);
        var sessions = new List<SessionState>();
        for (var batch = 0; batch < 2; batch++)
            for (var index = 0; index < 8; index++)
                sessions.Add(await RetireSessionAsync(address).ConfigureAwait(false));
        var attempts = 0;
        for (; attempts < 12; attempts++)
        {
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            if (AllReleased(removed, canceled, sessions)) break;
            await Task.Delay(30).ConfigureAwait(false);
        }
        var passed = AllReleased(removed, canceled, sessions) && active.Target.IsAlive && active.Payload.IsAlive;
        var report = new { passed, collectionAttempts = attempts + 1,
            activeTargetAlive = active.Target.IsAlive, activePayloadAlive = active.Payload.IsAlive,
            disposedTargetAlive = removed.Target.IsAlive, disposedPayloadAlive = removed.Payload.IsAlive,
            canceledTargetAlive = canceled.Target.IsAlive, canceledPayloadAlive = canceled.Payload.IsAlive,
            positiveSignalCalls = new[] { active.ObservedCalls, removed.ObservedCalls, canceled.ObservedCalls },
            sessionCount = sessions.Count, factoryTokensKeptAlive = true,
            sessions = sessions.Select(s => new { wrapperAlive = s.Wrapper.IsAlive, protocolAlive = s.Protocol.IsAlive }).ToArray(),
            scope = "Bounded weak retention observations after returned allocation frames, real positive signals and protocol barriers. Active watch/connection/CTS/disposed handles deliberately rooted; no universal leak-freedom claim." };
        foreach (var session in sessions) session.Token.Dispose();
        GC.KeepAlive(receiver); GC.KeepAlive(publisher); GC.KeepAlive(active); GC.KeepAlive(removed); GC.KeepAlive(canceled); GC.KeepAlive(sessions);
        return report;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool AllReleased(WatchState removed, WatchState canceled, List<SessionState> sessions)
        => !removed.Target.IsAlive && !removed.Payload.IsAlive && !canceled.Target.IsAlive && !canceled.Payload.IsAlive
            && sessions.All(s => !s.Wrapper.IsAlive && !s.Protocol.IsAlive);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WatchState> CreateWatchAsync(RpfBus receiver, RpfBus publisher, string suffix)
    {
        var name = "org.rpf.Retention." + suffix + ".n" + Guid.NewGuid().ToString("N");
        Target? target = new(name);
        var token = new CancellationTokenSource();
        var handle = await receiver.WatchNameOwnerChangedAsync(target.OnSignal, cancellationToken: token.Token)
            .WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await publisher.ProtocolConnection.RequestNameAsync(name).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await target.Received.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        _ = await receiver.GetIdAsync().ConfigureAwait(false); // Same dispatcher barrier after callback returned.
        var result = new WatchState(new(target), new(target.Payload), handle, token, target.Calls);
        target = null;
        return result;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<SessionState> RetireSessionAsync(string address)
    {
        var token = new CancellationTokenSource();
        RpfBus? connection = await RpfBus.ConnectAsync(address, token.Token).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        var id = await connection.GetIdAsync().ConfigureAwait(false);
        token.Cancel(); // Factory registration must already be detached after successful handoff.
        if (id != await connection.GetIdAsync().ConfigureAwait(false)) throw new InvalidDataException("Successful factory token later closed connection.");
        var result = new SessionState(new(connection), new(connection.ProtocolConnection), token);
        Task<Exception?>? closed = connection.WaitForDisconnectAsync();
        connection.Dispose();
        _ = await closed.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        closed = null; connection = null;
        return result;
    }
}
