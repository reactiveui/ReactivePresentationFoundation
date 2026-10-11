// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using TUnit.Core.Interfaces;

namespace RPF.Presentation.Tests;

/// <summary>Runs each thread-affine test and its asynchronous continuations on a fresh owning dispatcher.</summary>
public sealed class DispatcherTestExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => Run(action, completion)) { IsBackground = true, Name = "RPF dispatcher test" };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return new(completion.Task);
    }

    /// <summary>Owns the dispatcher until the body, assertions and focus cleanup finish.</summary>
    /// <param name="action">The complete test body.</param>
    /// <param name="completion">The completion observed by TUnit.</param>
    private static void Run(Func<ValueTask> action, TaskCompletionSource completion)
    {
        var previous = SynchronizationContext.Current;
        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            Exception? failure = null;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            _ = ExecuteBody(action, dispatcher, exception => failure = exception);
            Dispatcher.Run();
            if (failure is null)
            {
                _ = completion.TrySetResult();
            }
            else
            {
                _ = completion.TrySetException(failure);
            }
        }
        catch (Exception exception)
        {
            _ = completion.TrySetException(exception);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Captures test failures and always shuts down on the owning thread.</summary>
    /// <param name="action">The complete test body.</param>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="fail">Records a failure for propagation to TUnit.</param>
    /// <returns>The guarded execution task.</returns>
    private static async Task ExecuteBody(Func<ValueTask> action, Dispatcher dispatcher, Action<Exception> fail)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            fail(exception);
        }
        finally
        {
            try
            {
                _ = Keyboard.Focus(null!);
            }
            catch (Exception exception)
            {
                fail(exception);
            }

            dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
        }
    }
}
