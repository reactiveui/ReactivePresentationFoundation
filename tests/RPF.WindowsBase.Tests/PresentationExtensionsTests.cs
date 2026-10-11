// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Tests the System.Windows.Presentation dispatcher and task extensions.</summary>
public sealed class PresentationExtensionsTests
{
    /// <summary>The time allowed for an operation that is already complete.</summary>
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies a task handed out by a dispatcher operation maps back to it and other tasks do not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TasksMapBackToTheirDispatcherOperation()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var untyped = dispatcher.InvokeAsync(static () => { });
        var typed = dispatcher.InvokeAsync(static () => 1);
        Task untypedTask = untyped.Task;
        Task typedTask = typed.Task;
        var isUntyped = untypedTask.IsDispatcherOperationTask();
        var isTyped = typedTask.IsDispatcherOperationTask();
        dispatcher.Pump();
        var status = untypedTask.DispatcherOperationWait();
        var typedStatus = typedTask.DispatcherOperationWait(WaitTimeout);

        await Assert.That(isUntyped).IsTrue();
        await Assert.That(isTyped).IsTrue();
        await Assert.That(status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(typedStatus).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(Task.CompletedTask.IsDispatcherOperationTask()).IsFalse();
        await Assert.That(static () => Task.CompletedTask.DispatcherOperationWait()).Throws<NotSupportedException>();
    }

    /// <summary>Verifies the Action-based extension calls run and queue work on the dispatcher.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ActionExtensionsRunOnTheDispatcher()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var calls = new List<string>();
        DispatcherExtensions.Invoke(dispatcher, () => calls.Add("invoke"));
        DispatcherExtensions.Invoke(dispatcher, () => calls.Add("priority"), DispatcherPriority.Send);
        DispatcherExtensions.Invoke(dispatcher, () => calls.Add("timeout"), WaitTimeout);
        DispatcherExtensions.Invoke(dispatcher, () => calls.Add("both"), WaitTimeout, DispatcherPriority.Send);
        var queued = DispatcherExtensions.BeginInvoke(dispatcher, () => calls.Add("begin"));
        var background = DispatcherExtensions.BeginInvoke(dispatcher, () => calls.Add("background"), DispatcherPriority.Background);
        var ranBeforePump = string.Join(",", calls);
        dispatcher.Pump();

        await Assert.That(ranBeforePump).IsEqualTo("invoke,priority,timeout,both");
        await Assert.That(calls).IsEquivalentTo(["invoke", "priority", "timeout", "both", "begin", "background"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(queued.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(background.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(static () => DispatcherExtensions.Invoke(null!, static () => { })).Throws<ArgumentNullException>();
    }
}
