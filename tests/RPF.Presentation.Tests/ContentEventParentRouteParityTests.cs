// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks content routes honor the virtual logical parent fallback.</summary>
public sealed class ContentEventParentRouteParityTests
{
    /// <summary>The child and parent entries in the bubbling route.</summary>
    private const int BubbleRouteLength = 2;

    /// <summary>The bubbling event shared by the route probes.</summary>
    private static readonly RoutedEvent BubbleEvent = EventManager.RegisterRoutedEvent(
        "ContentParentBubble",
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ContentEventParentRouteParityTests));

    /// <summary>The direct event shared by the route probes.</summary>
    private static readonly RoutedEvent DirectEvent = EventManager.RegisterRoutedEvent(
        "ContentParentDirect",
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(ContentEventParentRouteParityTests));

    /// <summary>Uses external overrides and preserves the original content source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BubbleUsesVirtualParentFallback()
    {
        var parent = new FrameworkContentElement();
        var child = new ParentContent(parent);
        new LogicalOwner().Attach(child);
        var calls = new List<object>();
        RoutedEventArgs? observed = null;
        child.AddHandler(BubbleEvent, new RoutedEventHandler((sender, _) => calls.Add(sender)));
        parent.AddHandler(BubbleEvent, new RoutedEventHandler((sender, args) =>
        {
            calls.Add(sender);
            observed = args;
        }));
        child.RaiseEvent(new(BubbleEvent));
        await Assert.That(calls.Count).IsEqualTo(BubbleRouteLength);
        await Assert.That(calls[0]).IsSameReferenceAs(child);
        await Assert.That(calls[1]).IsSameReferenceAs(parent);
        await Assert.That(observed!.Source).IsSameReferenceAs(child);
        await Assert.That(observed.OriginalSource).IsSameReferenceAs(child);
    }

    /// <summary>Prefers the explicit input parent over the virtual fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitInputParentPrecedesVirtualFallback()
    {
        var logicalParent = new FrameworkContentElement();
        var explicitParent = new FrameworkContentElement();
        var child = new ParentContent(logicalParent);
        new LogicalOwner().Attach(child);
        var calls = new List<object>();
        logicalParent.AddHandler(BubbleEvent, new RoutedEventHandler((sender, _) => calls.Add(sender)));
        explicitParent.AddHandler(BubbleEvent, new RoutedEventHandler((sender, _) => calls.Add(sender)));
        ContentOperations.SetParent(child, explicitParent);
        child.RaiseEvent(new(BubbleEvent));
        await Assert.That(calls.Count).IsEqualTo(1);
        await Assert.That(calls[0]).IsSameReferenceAs(explicitParent);
        await Assert.That(child.ParentReads).IsEqualTo(0);
    }

    /// <summary>Does not resolve any parent for a direct event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectEventDoesNotReadVirtualParent()
    {
        var parent = new FrameworkContentElement();
        var child = new ParentContent(parent);
        new LogicalOwner().Attach(child);
        var childCalls = 0;
        var parentCalls = 0;
        child.AddHandler(DirectEvent, new RoutedEventHandler((_, _) => childCalls++));
        parent.AddHandler(DirectEvent, new RoutedEventHandler((_, _) => parentCalls++));
        child.RaiseEvent(new(DirectEvent));
        await Assert.That(childCalls).IsEqualTo(1);
        await Assert.That(parentCalls).IsEqualTo(0);
        await Assert.That(child.ParentReads).IsEqualTo(0);
    }

    /// <summary>Preserves the existing stop at an explicit non-input parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitNonInputParentStopsBeforeFallback()
    {
        var parent = new FrameworkContentElement();
        var child = new ParentContent(parent);
        new LogicalOwner().Attach(child);
        var calls = 0;
        parent.AddHandler(BubbleEvent, new RoutedEventHandler((_, _) => calls++));
        ContentOperations.SetParent(child, new());
        child.RaiseEvent(new(BubbleEvent));
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(child.ParentReads).IsEqualTo(0);
    }

    /// <summary>Does not enable logical routing for unowned framework content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnownedFrameworkContentDoesNotUseOverride()
    {
        var parent = new FrameworkContentElement();
        var child = new ParentContent(parent);
        var calls = 0;
        parent.AddHandler(BubbleEvent, new RoutedEventHandler((_, _) => calls++));
        child.RaiseEvent(new(BubbleEvent));
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(child.ParentReads).IsEqualTo(0);
    }

    /// <summary>Does not enable logical routing for base content overrides.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BareContentDoesNotUseOverride()
    {
        var parent = new FrameworkContentElement();
        var child = new BareParentContent(parent);
        var calls = 0;
        parent.AddHandler(BubbleEvent, new RoutedEventHandler((_, _) => calls++));
        child.RaiseEvent(new(BubbleEvent));
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Supplies a hook without framework logical ownership.</summary>
    /// <param name="parent">The unused parent.</param>
    private sealed class BareParentContent(DependencyObject parent) : ContentElement
    {
        /// <inheritdoc/>
        protected override DependencyObject GetUIParentCore() => parent;
    }

    /// <summary>Supplies a parent using the public extension contract.</summary>
    /// <param name="parent">The fallback parent.</param>
    private sealed class ParentContent(DependencyObject parent) : FrameworkContentElement
    {
        /// <summary>Gets the number of parent-hook calls.</summary>
        internal int ParentReads { get; private set; }

        /// <inheritdoc/>
        protected override DependencyObject GetUIParentCore()
        {
            ParentReads++;
            return parent;
        }
    }

    /// <summary>Provides the logical ownership required for native route continuation.</summary>
    private sealed class LogicalOwner : FrameworkElement
    {
        /// <summary>Assigns a content child's logical ownership.</summary>
        /// <param name="child">The content child.</param>
        internal void Attach(FrameworkContentElement child) => AddLogicalChild(child);
    }
}
