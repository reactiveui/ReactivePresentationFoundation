// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks dispatcher-initiated exit from the blocking application loop.</summary>
public sealed partial class ApplicationSessionTests
{
    /// <summary>Run unwinds after dispatcher shutdown without admitting later queued work.</summary>
    /// <returns>The asynchronous assertions over the real application owner thread.</returns>
    [Test]
    public async Task RunExitsAfterDispatcherShutdownAndCompletesCleanupInOrder()
    {
        var result = await OnUiThread(static () =>
        {
            PresentationRuntime.HostFactory = new TestHostFactory();
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var dispatcher = app.Dispatcher;
            var owner = new Window();
            var order = new List<string>();
            var flagsDuringReturn = (Started: false, Finished: true);
            var flagsDuringFinished = (Started: false, Finished: true);
            var visibleDuringFinished = false;
            var laterRan = false;
            dispatcher.ShutdownStarted += (_, _) => order.Add("started");
            dispatcher.ShutdownFinished += (_, _) =>
            {
                flagsDuringFinished = (dispatcher.HasShutdownStarted, dispatcher.HasShutdownFinished);
                visibleDuringFinished = owner.IsVisible;
                order.Add("finished");
            };
            owner.Closed += (_, _) => order.Add("closed");
            app.Exit += (_, _) => order.Add("exit");
            _ = dispatcher.BeginInvoke(() =>
            {
                dispatcher.InvokeShutdown();
                flagsDuringReturn = (dispatcher.HasShutdownStarted, dispatcher.HasShutdownFinished);
                order.Add("shutdown-return");
                order.Add("callback-return");
            });
            var later = dispatcher.BeginInvoke(() => laterRan = true);
            var code = app.Run(owner);
            order.Add("run-return");
            return (Order: string.Join(",", order), flagsDuringReturn, flagsDuringFinished, visibleDuringFinished,
                dispatcher.HasShutdownFinished, owner.IsVisible, laterRan, later.Status, code, app.Windows.Count);
        });
        await Assert.That(result.Order).IsEqualTo("started,shutdown-return,callback-return,finished,run-return");
        await Assert.That(result.flagsDuringReturn.Started).IsTrue();
        await Assert.That(result.flagsDuringReturn.Finished).IsFalse();
        await Assert.That(result.flagsDuringFinished.Started).IsTrue();
        await Assert.That(result.flagsDuringFinished.Finished).IsFalse();
        await Assert.That(result.visibleDuringFinished).IsTrue();
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.laterRan).IsFalse();
        await Assert.That(result.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.code).IsEqualTo(0);
        await Assert.That(result.Count).IsEqualTo(0);
    }
}
