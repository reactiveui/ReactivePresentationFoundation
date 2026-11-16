// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies virtualized item cleanup data, including the cancel flag.</summary>
public sealed class CleanUpVirtualizedItemEventArgsTests
{
    /// <summary>The constructor stores the item and its container, names the clean-up event and leaves cleanup enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorStoresItemAndContainer()
    {
        var item = new object();
        var container = new Border();
        var args = new CleanUpVirtualizedItemEventArgs(item, container);
        await Assert.That(args.Value).IsSameReferenceAs(item);
        await Assert.That(args.UIElement).IsSameReferenceAs(container);
        await Assert.That(args.Cancel).IsFalse();
        await Assert.That(args.RoutedEvent).IsSameReferenceAs(VirtualizingStackPanel.CleanUpVirtualizedItemEvent);
    }

    /// <summary>The cancel flag can be set and read back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancelFlagIsReadWrite()
    {
        var args = new CleanUpVirtualizedItemEventArgs(new object(), new Border()) { Cancel = true };
        await Assert.That(args.Cancel).IsTrue();
    }
}
