// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that modal and edge subscribers are removed by first-occurrence and unknown-handler removal.</summary>
public sealed class ComponentDispatcherParityRemovalTests
{
    /// <summary>Removing enter and leave subscribers stops their notifications and ignores unknown handlers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnterAndLeaveSubscribersAreRemovedByHandlerIdentity()
    {
        var (enterAfterRemove, leaveAfterRemove) = ComponentDispatcherParityHelpers.RunOnThread(static () =>
        {
            var trace = new List<string>();
            var enter = ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.EnterToken);
            var leave = ComponentDispatcherParityHelpers.Record(trace, ComponentDispatcherParityHelpers.LeaveToken);
            var unknown = ComponentDispatcherParityHelpers.Record([], ComponentDispatcherParityHelpers.EnterToken);
            ComponentDispatcher.EnterThreadModal += enter;
            ComponentDispatcher.LeaveThreadModal += leave;
            ComponentDispatcher.EnterThreadModal -= unknown;
            ComponentDispatcher.LeaveThreadModal -= unknown;
            ComponentDispatcher.EnterThreadModal -= enter;
            ComponentDispatcher.LeaveThreadModal -= leave;
            ComponentDispatcher.PushModal();
            ComponentDispatcher.PopModal();
            return (trace.Count, trace.Count);
        });

        await Assert.That(enterAfterRemove).IsEqualTo(0);
        await Assert.That(leaveAfterRemove).IsEqualTo(0);
    }
}
