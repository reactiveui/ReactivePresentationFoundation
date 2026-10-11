// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks popup logical membership independently of its transient visual surface.</summary>
[NotInParallel]
public sealed class PopupLogicalOwnershipTests
{
    /// <summary>The native observation owner's bounded extent.</summary>
    private const double OwnerExtent = 100;

    /// <summary>The small popup child extent.</summary>
    private const double ChildExtent = 20;

#if NATIVE_WPF
    /// <summary>The native observation window's offscreen horizontal position.</summary>
    private const double OffscreenPosition = -32000;
#endif

    /// <summary>Closed popups own exactly their current child and release replaced or cleared children.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClosedPopupOwnsReplacesAndClearsLogicalChild()
    {
        var result = DatePickerDefaultPresentationTests.Observe(static () =>
        {
            var first = new Border();
            var second = new Border();
            var popup = new Popup { Child = first };
            var initial = ReferenceEquals(first.Parent, popup) && first.IsInitialized && System.Windows.Media.VisualTreeHelper.GetParent(first) is null;
            var initialChildren = ObserveChildren(popup);
            popup.Child = second;
            var replacement = first.Parent is null && ReferenceEquals(second.Parent, popup) && System.Windows.Media.VisualTreeHelper.GetParent(second) is null;
            var replacementChildren = ObserveChildren(popup);
            popup.Child = null;
            return (Initial: initial, InitialChildren: initialChildren.Count == 1 && ReferenceEquals(initialChildren.First, first),
                Replaced: replacement, ReplacementChildren: replacementChildren.Count == 1 && ReferenceEquals(replacementChildren.First, second),
                Cleared: second.Parent is null && ObserveChildren(popup).Count == 0);
        });
        await Assert.That(result.Initial).IsTrue();
        await Assert.That(result.InitialChildren).IsTrue();
        await Assert.That(result.Replaced).IsTrue();
        await Assert.That(result.ReplacementChildren).IsTrue();
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>A child initialization callback can replace the popup child without leaving stale membership.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildInitializationReplacementOwnsLatestMembership()
    {
        var result = DatePickerDefaultPresentationTests.Observe(static () =>
        {
            var popup = new Popup();
            var first = new Border();
            var second = new Border();
            first.Initialized += (_, _) => popup.Child = second;
            popup.Child = first;
            var children = ObserveChildren(popup);
            return ReferenceEquals(popup.Child, second) && first.Parent is null && ReferenceEquals(second.Parent, popup)
                && children.Count == 1 && ReferenceEquals(children.First, second);
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Closed popup children receive inherited context through their actual logical parent.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClosedChildReceivesLiveLogicalContext()
    {
        var result = DatePickerDefaultPresentationTests.Observe(static () =>
        {
            var first = new object();
            var second = new object();
            var child = new Border();
            var popup = new Popup { DataContext = first, Child = child };
            var initial = ReferenceEquals(child.DataContext, first);
            popup.DataContext = second;
            return (Initial: initial, Changed: ReferenceEquals(child.DataContext, second));
        });
        await Assert.That(result.Initial).IsTrue();
        await Assert.That(result.Changed).IsTrue();
    }

    /// <summary>Showing and closing changes visual ownership while the popup retains its logical child.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OpenReplaceClosePreservesPopupLogicalOwner()
    {
#if NATIVE_WPF
        var result = DatePickerDefaultPresentationTests.Observe(ObserveOpenReplacement);
#else
        var result = await PopupTests.OnUiThread(static _ => ObserveOpenReplacement());
#endif
        await Assert.That(result.Opened).IsTrue();
        await Assert.That(result.Replaced).IsTrue();
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.RetainedVisual).IsTrue();
        await Assert.That(result.Reopened).IsTrue();
        await Assert.That(result.Cleared).IsTrue();
    }

    /// <summary>Observes the same open/replacement/close scenario on native and deterministic portable hosts.</summary>
    /// <returns>The observed logical and visual membership states.</returns>
    private static (bool Opened, bool Replaced, bool Closed, bool RetainedVisual, bool Reopened, bool Cleared) ObserveOpenReplacement()
    {
        var target = new Border { Width = ChildExtent, Height = ChildExtent };
        var owner = new Window { Content = target, Width = OwnerExtent, Height = OwnerExtent };
#if NATIVE_WPF
        owner.Left = OffscreenPosition;
        owner.ShowInTaskbar = false;
#endif
        var first = new Border { Width = ChildExtent, Height = ChildExtent };
        var second = new Border { Width = ChildExtent, Height = ChildExtent };
        var popup = new Popup { Child = first, PlacementTarget = target };
        try
        {
            owner.Show();
            Pump(owner);
            popup.IsOpen = true;
            Pump(owner);
            var opened = ReferenceEquals(first.Parent, popup) && System.Windows.Media.VisualTreeHelper.GetParent(first) is not null;
            popup.Child = second;
            Pump(owner);
            var replaced = first.Parent is null && System.Windows.Media.VisualTreeHelper.GetParent(first) is null
                && ReferenceEquals(second.Parent, popup) && System.Windows.Media.VisualTreeHelper.GetParent(second) is not null;
            var visualParent = System.Windows.Media.VisualTreeHelper.GetParent(second);
            popup.IsOpen = false;
            Pump(owner);
            var closed = ReferenceEquals(second.Parent, popup) && !second.IsLoaded;
            var retainedVisual = visualParent is not null && ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(second), visualParent);
            popup.IsOpen = true;
            Pump(owner);
            var reopened = ReferenceEquals(second.Parent, popup) && second.IsLoaded
                && ReferenceEquals(System.Windows.Media.VisualTreeHelper.GetParent(second), visualParent);
            popup.IsOpen = false;
            Pump(owner);
            popup.Child = null;
            return (opened, replaced, closed, retainedVisual, reopened,
                second.Parent is null && System.Windows.Media.VisualTreeHelper.GetParent(second) is null);
        }
        finally
        {
            popup.IsOpen = false;
            owner.Close();
            Pump(owner);
        }
    }

    /// <summary>Completes queued binding and lifetime work on the observation owner thread.</summary>
    /// <param name="owner">The presentation owner.</param>
    private static void Pump(Window owner)
    {
#if NATIVE_WPF
        owner.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle, new Action(static () => { }));
#else
        owner.Dispatcher.Pump();
#endif
    }

    /// <summary>Captures logical membership without introducing a deferred enumeration pipeline.</summary>
    /// <param name="popup">The logical owner.</param>
    /// <returns>The count and first child.</returns>
    private static (int Count, object? First) ObserveChildren(Popup popup)
    {
        var count = 0;
        object? first = null;
        foreach (var child in LogicalTreeHelper.GetChildren(popup))
        {
            first ??= child;
            count++;
        }

        return (count, first);
    }
}
