// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies access key press data and its typed routed delivery.</summary>
public sealed class AccessKeyPressedEventArgsTests
{
    /// <summary>The access key used by the constructor and routing checks.</summary>
    private const string AccessKey = "F";

    /// <summary>The bubbling access key probe event.</summary>
    private static readonly RoutedEvent AccessKeyProbe = EventManager.RegisterRoutedEvent(
        "AccessKeyPressedProbe",
        RoutingStrategy.Bubble,
        typeof(AccessKeyPressedEventHandler),
        typeof(AccessKeyPressedEventArgsTests));

    /// <summary>The default constructor leaves the key, scope and target unset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConstructorLeavesKeyScopeAndTargetUnset()
    {
        var args = new AccessKeyPressedEventArgs();
        await Assert.That(args.Key).IsNull();
        await Assert.That(args.Scope).IsNull();
        await Assert.That(args.Target).IsNull();
    }

    /// <summary>The key constructor stores the key, and scope and target remain writable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyConstructorStoresKeyAndScopeAndTargetAreWritable()
    {
        var scope = new object();
        var target = new Border();
        var args = new AccessKeyPressedEventArgs(AccessKey) { Scope = scope, Target = target };
        await Assert.That(args.Key).IsEqualTo(AccessKey);
        await Assert.That(args.Scope).IsSameReferenceAs(scope);
        await Assert.That(args.Target).IsSameReferenceAs(target);
    }

    /// <summary>A typed handler receives the access key press through the routed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedHandlerReceivesAccessKeyThroughRoute()
    {
        var border = new Border();
        var received = new List<AccessKeyPressedEventArgs>();
        AccessKeyPressedEventHandler handler = (_, e) => received.Add(e);
        border.AddHandler(AccessKeyProbe, handler);
        border.RaiseEvent(new AccessKeyPressedEventArgs(AccessKey) { RoutedEvent = AccessKeyProbe });
        await Assert.That(received.Count).IsEqualTo(1);
        await Assert.That(received[0].Key).IsEqualTo(AccessKey);
        GC.KeepAlive(handler);
    }
}
