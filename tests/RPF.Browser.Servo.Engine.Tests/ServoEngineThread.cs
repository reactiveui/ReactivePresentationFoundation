// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Serializes real native Servo operations on one process-lifetime test thread.</summary>
internal static class ServoEngineThread
{
    /// <summary>The test work queued for the process-lifetime engine thread.</summary>
    private static readonly System.Collections.Concurrent.BlockingCollection<Action> Work = new();

    /// <summary>The single thread that owns the engine's process-global initialization.</summary>
    private static readonly Thread OwnerThread = StartOwnerThread();

    /// <summary>Runs synchronous engine work on the persistent Servo owner thread.</summary>
    /// <typeparam name="T">The immutable result returned to the caller.</typeparam>
    /// <param name="operation">A synchronous operation that performs native engine calls.</param>
    /// <returns>The operation result, or its original exception.</returns>
    internal static Task<T> InvokeAsync<T>(Func<T> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        if (Thread.CurrentThread == OwnerThread)
        {
            return Task.FromResult(operation());
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Work.Add(() =>
        {
            try
            {
                completion.SetResult(operation());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });

        return completion.Task;
    }

    /// <summary>Starts the test-only thread that owns every real engine operation.</summary>
    /// <returns>The running background thread.</returns>
    private static Thread StartOwnerThread()
    {
        var thread = new Thread(static () =>
        {
            foreach (var operation in Work.GetConsumingEnumerable())
            {
                operation();
            }
        })
        {
            IsBackground = true,
            Name = "Servo native engine tests",
        };
        thread.Start();
        return thread;
    }
}
