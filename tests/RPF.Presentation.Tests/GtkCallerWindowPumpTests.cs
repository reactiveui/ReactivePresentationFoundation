// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks caller window repainting during shutdown-started modal work.</summary>
[NotInParallel]
public sealed class GtkCallerWindowPumpTests
{
    /// <summary>The bounded caller deadline.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>The thread termination deadline.</summary>
    private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Shutdown-started handlers retain pumping until the public shutdown flag is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallerWindowsPumpInsideShutdownStartedAndStopAfterwards()
    {
        var completion = new TaskCompletionSource<(int During, int After, bool Stopping, bool Started)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                using var context = new GtkCallerWindowPumpContext();
                var dispatcher = Dispatcher.CurrentDispatcher;
                var pump = typeof(Application).Assembly.GetType("Microsoft.Win32.GtkDialogLoop", throwOnError: true)!
                    .GetMethod("PumpCallerWindows", BindingFlags.Static | BindingFlags.NonPublic)!;
                var during = 0;
                var stopping = false;
                var started = false;
                dispatcher.ShutdownStarted += (_, _) =>
                {
                    stopping = PresentationRuntime.IsDispatcherStopping;
                    started = dispatcher.HasShutdownStarted;
                    var before = context.PumpCount;
                    _ = pump.Invoke(null, null);
                    during = context.PumpCount - before;
                };
                context.Show();
                dispatcher.InvokeShutdown();
                var finished = context.PumpCount;
                _ = pump.Invoke(null, null);
                completion.SetResult((during, context.PumpCount - finished, stopping, started));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(Timeout);
        await Assert.That(caller.Join(JoinTimeout)).IsTrue();
        await Assert.That(actual.Stopping).IsTrue();
        await Assert.That(actual.Started).IsFalse();
        await Assert.That(actual.During).IsEqualTo(1);
        await Assert.That(actual.After).IsEqualTo(0);
    }
}
