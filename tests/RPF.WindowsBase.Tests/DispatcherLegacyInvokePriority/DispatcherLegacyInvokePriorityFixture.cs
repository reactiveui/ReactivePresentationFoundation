// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Runs legacy Invoke priority fixtures on a fresh dispatcher owner thread.</summary>
internal static class DispatcherLegacyInvokePriorityFixture
{
    /// <summary>Bounds each owner-thread fixture, foreign-caller join and queue-publication wait.</summary>
    internal static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Runs a dispatcher fixture on a fresh owner thread and returns its observations.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="callback">The owner-thread fixture.</param>
    /// <returns>The observations captured on the owner thread.</returns>
    internal static T RunOnOwner<T>(Func<Dispatcher, T> callback)
    {
        T result = default!;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                result = callback(dispatcher);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                dispatcher.InvokeShutdown();
            }
        })
        { IsBackground = true };
        thread.Start();
        if (!thread.Join(ThreadTimeout))
        {
            throw new TimeoutException("The dispatcher owner did not finish within its timeout.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }

    /// <summary>Returns the exception thrown by an owner-thread action, or null when it completes.</summary>
    /// <param name="action">The action to observe.</param>
    /// <returns>The thrown exception, or null.</returns>
    internal static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
