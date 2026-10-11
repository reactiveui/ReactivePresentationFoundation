// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Runs queued callbacks and timers when its owning thread calls Pump.</summary>
public sealed class Dispatcher
{
    /// <summary>Stores the current.</summary>
    [ThreadStatic]
    private static Dispatcher? _current;

    /// <summary>Stores the owner.</summary>
    private readonly Thread _owner = Thread.CurrentThread;

    /// <summary>Stores the queue.</summary>
    private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _queue = new();

    /// <summary>Stores the timers.</summary>
    private readonly List<DispatcherTimer> _timers = [];

    /// <summary>Gets the current dispatcher.</summary>
    public static Dispatcher CurrentDispatcher => _current ??= new();

    /// <summary>Performs the check access operation.</summary>
    /// <returns>The operation result.</returns>
    public bool CheckAccess() => ReferenceEquals(_owner, Thread.CurrentThread);

    /// <summary>Performs the verify access operation.</summary>
    public void VerifyAccess()
    {
        if (CheckAccess())
        {
            return;
        }

        throw new InvalidOperationException("Dispatcher access requires its owning thread.");
    }

    /// <summary>Performs the begin invoke operation.</summary>
    /// <param name = "action">The action value.</param>
    /// <returns>The operation result.</returns>
    public DispatcherOperation BeginInvoke(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _queue.Enqueue(action);
        return new();
    }

    /// <summary>Performs the begin invoke operation.</summary>
    /// <param name = "method">The method value.</param>
    /// <param name = "args">The args value.</param>
    /// <returns>The operation result.</returns>
    public DispatcherOperation BeginInvoke(Delegate method, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(method);
        return BeginInvoke(() => method.DynamicInvoke(args));
    }

    /// <summary>Performs the pump operation.</summary>
    public void Pump()
    {
        VerifyAccess();
        foreach (var timer in _timers.ToArray())
        {
            timer.Pump(TimeProvider.System.GetUtcNow().UtcDateTime);
        }

        while (_queue.TryDequeue(out var action))
        {
            action();
        }
    }

    /// <summary>Performs the register operation.</summary>
    /// <param name = "timer">The timer value.</param>
    internal void Register(DispatcherTimer timer)
    {
        VerifyAccess();
        if (_timers.Contains(timer))
        {
            return;
        }

        _timers.Add(timer);
    }

    /// <summary>Performs the unregister operation.</summary>
    /// <param name = "timer">The timer value.</param>
    internal void Unregister(DispatcherTimer timer)
    {
        VerifyAccess();
        _ = _timers.Remove(timer);
    }
}
