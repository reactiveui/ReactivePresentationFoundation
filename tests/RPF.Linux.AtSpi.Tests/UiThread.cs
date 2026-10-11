// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.AtSpi.Tests;

/// <summary>Runs a real dispatcher on its own thread, so tests can build elements and let the bridge hop onto the UI thread as it would in an application.</summary>
internal sealed class UiThread : IDisposable
{
    /// <summary>How long startup and shutdown may take.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(20);

    /// <summary>The thread that owns the dispatcher.</summary>
    private readonly Thread _thread;

    /// <summary>Initializes a new instance of the <see cref="UiThread"/> class.</summary>
    /// <param name="dispatcher">The dispatcher the thread runs.</param>
    /// <param name="thread">The thread.</param>
    private UiThread(Dispatcher dispatcher, Thread thread)
    {
        Dispatcher = dispatcher;
        _thread = thread;
    }

    /// <summary>Gets the dispatcher of the thread.</summary>
    internal Dispatcher Dispatcher { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispatcher.InvokeShutdown();
        _ = _thread.Join(Deadline);
    }

    /// <summary>Starts the thread.</summary>
    /// <returns>The running thread.</returns>
    internal static async Task<UiThread> StartAsync()
    {
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            ready.SetResult(Dispatcher.CurrentDispatcher);
            Dispatcher.Run();
        })
        { IsBackground = true };
        thread.Start();
        return new(await ready.Task.WaitAsync(Deadline), thread);
    }

    /// <summary>Runs a function on the UI thread and returns what it returns.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="work">The function.</param>
    /// <returns>The result.</returns>
    internal async Task<T> InvokeAsync<T>(Func<T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Dispatcher.BeginInvoke(() =>
        {
            try
            {
                completion.SetResult(work());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });
        return await completion.Task.WaitAsync(Deadline);
    }

    /// <summary>Runs an action on the UI thread.</summary>
    /// <param name="work">The action.</param>
    /// <returns>A task that finishes when the action has run.</returns>
    internal Task InvokeAsync(Action work) => InvokeAsync(() =>
    {
        work();
        return 0;
    });
}
