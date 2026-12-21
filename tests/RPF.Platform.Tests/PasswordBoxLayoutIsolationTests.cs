// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Threading;

namespace RPF.Platform.Tests;

/// <summary>Checks that password input fixtures retire their queued layout.</summary>
[NotInParallel]
public sealed class PasswordBoxLayoutIsolationTests
{
    /// <summary>The successor's finite layout extent.</summary>
    private const double Extent = 40;

    /// <summary>A later text-free layout must not measure a password after its temporary measurer is restored.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PasswordInputFixtureDoesNotLeaveTextLayoutForAnotherRoot()
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => RunScenario(completion)) { IsBackground = true };
        thread.Start();
        await Assert.That(await completion.Task).IsTrue();
    }

    /// <summary>Runs both layouts on a fresh owner dispatcher and restores ambient state after shutdown.</summary>
    /// <param name="completion">The result published after cleanup.</param>
    private static void RunScenario(TaskCompletionSource<bool> completion)
    {
        var previousContext = SynchronizationContext.Current;
        var previousMeasurer = TextServices.Measurer;
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? failure = null;
        var valid = false;
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            TextServices.Measurer = null;
            _ = ExecuteScenario(dispatcher, value => valid = value, exception => failure = exception);
            Dispatcher.Run();
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
        finally
        {
            try
            {
                dispatcher.InvokeShutdown();
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
            finally
            {
                TextServices.Measurer = previousMeasurer;
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }
        }

        if (failure is null)
        {
            completion.SetResult(valid);
        }
        else
        {
            completion.SetException(failure);
        }
    }

    /// <summary>Runs the real fixture before a successor with no text backend.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="observe">Records successor validity.</param>
    /// <param name="fail">Records any scenario failure.</param>
    /// <returns>The scenario task.</returns>
    private static async Task ExecuteScenario(Dispatcher dispatcher, Action<bool> observe, Action<Exception> fail)
    {
        try
        {
            TextServices.Measurer = new LayoutIsolation.LeftoverMeasurer();
            var decorated = new TextBlock();
            var run = new Run("first");
            decorated.Inlines.Add(new Underline(run));
            decorated.Measure(new(Extent, Extent));
            decorated.Arrange(new(0, 0, Extent, Extent));
            run.Text = "second";
            TextServices.Measurer = null;
            await Assert.That(decorated.IsMeasureValid).IsFalse();
            await new PasswordBoxWindowInputTests().PointerDragSelectsMaskedCharactersAndEndsOnRelease();
            dispatcher.VerifyAccess();
            await Assert.That(decorated.IsMeasureValid).IsTrue();
            await Assert.That(TextServices.Measurer).IsNull();
            var successor = new Border();
            successor.Measure(new(Extent, Extent));
            successor.Arrange(new(0, 0, Extent, Extent));
            successor.UpdateLayout();
            observe(successor.IsMeasureValid && successor.IsArrangeValid);
        }
        catch (Exception exception)
        {
            fail(exception);
        }
        finally
        {
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        }
    }
}
