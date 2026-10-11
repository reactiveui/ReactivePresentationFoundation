// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies actual framework ownership through visual brush inheritance contexts.</summary>
public sealed class FrameworkInheritanceContextTests
{
    /// <summary>Initialization reads the newly committed visual before the context itself is accepted.</summary>
    /// <param name="bitmap">Whether the owner is a bitmap-cache brush.</param>
    /// <returns>The asynchronous initialization timing assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationSeesCommittedVisual(bool bitmap)
    {
        var visual = new FrameworkElement();
        DependencyObject brush = bitmap ? new BitmapCacheBrush() : new VisualBrush();
        var property = bitmap ? BitmapCacheBrush.TargetProperty : VisualBrush.VisualProperty;
        var data = new object();
        var owner = new FrameworkElement { DataContext = data, Tag = brush };
        var observedNewVisual = false;
        object? initializationContext = data;
        visual.Initialized += (_, _) =>
        {
            observedNewVisual = ReferenceEquals(brush.GetValue(property), visual);
            initializationContext = visual.DataContext;
        };
        brush.SetValue(property, visual);

        await Assert.That(observedNewVisual).IsTrue();
        await Assert.That(initializationContext).IsNull();
        await Assert.That(visual.DataContext).IsSameReferenceAs(data);
        GC.KeepAlive(owner);
    }

    /// <summary>A failed initialization callback retains the accepted value and does not initialize twice.</summary>
    /// <param name="bitmap">Whether the owner is a bitmap-cache brush.</param>
    /// <returns>The asynchronous failure and storage assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedInitializationRetainsCommittedVisual(bool bitmap)
    {
        var visual = new FrameworkElement();
        DependencyObject brush = bitmap ? new BitmapCacheBrush() : new VisualBrush();
        var property = bitmap ? BitmapCacheBrush.TargetProperty : VisualBrush.VisualProperty;
        var calls = 0;
        var observedNewVisual = false;
        visual.Initialized += (_, _) =>
        {
            calls++;
            observedNewVisual = ReferenceEquals(brush.GetValue(property), visual);
            throw new InvalidOperationException("initialization");
        };

        await Assert.That(() => brush.SetValue(property, visual)).Throws<InvalidOperationException>();
        await Assert.That(observedNewVisual).IsTrue();
        await Assert.That(brush.GetValue(property)).IsSameReferenceAs(visual);
        await Assert.That(visual.IsInitialized).IsTrue();
        brush.SetValue(property, visual);
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>A throwing initialization leaves no accepted mentor until a genuinely new context offer.</summary>
    /// <param name="bitmap">Whether the owner is a bitmap-cache brush.</param>
    /// <returns>The asynchronous context retry assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedInitializationDoesNotRetryContextOnEqualAssignment(bool bitmap)
    {
        var visual = new FrameworkElement();
        DependencyObject brush = bitmap ? new BitmapCacheBrush() : new VisualBrush();
        var property = bitmap ? BitmapCacheBrush.TargetProperty : VisualBrush.VisualProperty;
        var data = new object();
        var owner = new FrameworkElement { DataContext = data, Tag = brush };
        visual.Initialized += static (_, _) => throw new InvalidOperationException("initialization");

        await Assert.That(() => brush.SetValue(property, visual)).Throws<InvalidOperationException>();
        await Assert.That(visual.DataContext).IsNull();
        brush.SetValue(property, visual);
        await Assert.That(visual.DataContext).IsNull();
        brush.ClearValue(property);
        brush.SetValue(property, visual);
        await Assert.That(visual.DataContext).IsSameReferenceAs(data);
        GC.KeepAlive(owner);
    }

    /// <summary>Reactive observers receive an already initialized child after its effective owner value commits.</summary>
    /// <returns>The asynchronous observation assertion.</returns>
    [Test]
    public async Task TypedObserversSeeInitializedVisual()
    {
        var visual = new FrameworkElement();
        var brush = new VisualBrush();
        var initializedAtNotification = false;
        using var observation = brush.ObserveValue(VisualBrush.VisualProperty).Subscribe(new Observer<object?>(value =>
        {
            if (!ReferenceEquals(value, visual))
            {
                return;
            }

            initializedAtNotification = visual.IsInitialized && ReferenceEquals(brush.Visual, visual);
        }));
        brush.Visual = visual;

        await Assert.That(initializedAtNotification).IsTrue();
    }

    /// <summary>A detached visual receives its brush owner's inherited context without becoming a tree child.</summary>
    /// <returns>The asynchronous native mentor assertions.</returns>
    [Test]
    public async Task VisualBrushProvidesFrameworkMentor()
    {
        var visual = new FrameworkElement();
        var brush = new VisualBrush(visual);
        var data = new object();
        var owner = new FrameworkElement { DataContext = data, Tag = brush };

        await Assert.That(visual.DataContext).IsSameReferenceAs(data);
        await Assert.That(visual.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(visual)).IsNull();
        GC.KeepAlive(owner);
    }

    /// <summary>Removing the brush from its owner retires the mentee's inherited value.</summary>
    /// <returns>The asynchronous detach assertions.</returns>
    [Test]
    public async Task DetachingBrushRetiresFrameworkMentor()
    {
        var visual = new FrameworkElement();
        var brush = new VisualBrush(visual);
        var data = new object();
        var owner = new FrameworkElement { DataContext = data, Tag = brush };
        var before = visual.DataContext;
        owner.Tag = null;

        await Assert.That(before).IsSameReferenceAs(data);
        await Assert.That(visual.DataContext).IsNull();
        GC.KeepAlive(owner);
    }
}
