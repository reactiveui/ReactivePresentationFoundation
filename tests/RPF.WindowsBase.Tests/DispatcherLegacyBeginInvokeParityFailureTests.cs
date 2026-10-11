// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that legacy BeginInvoke failures complete or propagate as WPF does.</summary>
public sealed class DispatcherLegacyBeginInvokeParityFailureTests
{
    /// <summary>A handled callback failure completes the operation successfully and is published once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledCallbackFailureCompletesSuccessfullyWithOneRoute()
    {
        var dispatcher = new Dispatcher();
        try
        {
            var expected = new InvalidOperationException("handled legacy failure");
            var routes = 0;
            Exception? routed = null;
            dispatcher.UnhandledException += (_, arguments) =>
            {
                routes++;
                routed = arguments.Exception;
                arguments.Handled = true;
            };
            DispatcherOperationCallback callback = _ => throw expected;
            var operation = dispatcher.BeginInvoke(DispatcherPriority.Normal, callback, arg: null!);
            dispatcher.Pump();
            await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
            await Assert.That(operation.Task.IsCompletedSuccessfully).IsTrue();
            await Assert.That(operation.Result).IsNull();
            await Assert.That(routed).IsSameReferenceAs(expected);
            await Assert.That(routes).IsEqualTo(1);
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>An unhandled callback failure propagates its original exception from the pump exactly once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledCallbackFailurePropagatesOriginalExceptionOnce()
    {
        var dispatcher = new Dispatcher();
        try
        {
            var expected = new InvalidOperationException("unhandled legacy failure");
            var routes = 0;
            dispatcher.UnhandledException += (_, _) => routes++;
            Action callback = () => throw expected;
            var operation = dispatcher.BeginInvoke((Delegate)callback);
            var propagated = Capture(dispatcher.Pump);
            await Assert.That(propagated).IsSameReferenceAs(expected);
            await Assert.That(routes).IsEqualTo(1);
            await Assert.That(operation.Task.Exception?.InnerException).IsSameReferenceAs(expected);
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>A failure thrown by the handler propagates once and is not routed a second time.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlerFailureIsPropagatedOnceWithoutSecondRoute()
    {
        var dispatcher = new Dispatcher();
        try
        {
            var expected = new InvalidOperationException("callback failure");
            var handlerFailure = new InvalidOperationException("handler failure");
            var routes = 0;
            dispatcher.UnhandledException += (_, _) =>
            {
                routes++;
                throw handlerFailure;
            };
            Action callback = () => throw expected;
            var operation = dispatcher.BeginInvoke((Delegate)callback);
            var propagated = Capture(dispatcher.Pump);
            await Assert.That(propagated).IsSameReferenceAs(handlerFailure);
            await Assert.That(routes).IsEqualTo(1);
            await Assert.That(operation.Task.Exception?.InnerException).IsSameReferenceAs(handlerFailure);
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>A filter that declines the route propagates the original failure without raising the handled event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclinedFilterPropagatesWithoutPublishingHandledEvent()
    {
        var dispatcher = new Dispatcher();
        try
        {
            var expected = new InvalidOperationException("filtered legacy failure");
            var routes = 0;
            dispatcher.UnhandledExceptionFilter += static (_, arguments) => arguments.RequestCatch = false;
            dispatcher.UnhandledException += (_, _) => routes++;
            Action callback = () => throw expected;
            var operation = dispatcher.BeginInvoke((Delegate)callback);
            var propagated = Capture(dispatcher.Pump);
            await Assert.That(propagated).IsSameReferenceAs(expected);
            await Assert.That(routes).IsEqualTo(0);
            await Assert.That(operation.Task.Exception?.InnerException).IsSameReferenceAs(expected);
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }
    }

    /// <summary>Captures an exception thrown by a synchronous dispatcher action.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? Capture(Action action)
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
