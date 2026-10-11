// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks Panel's native declared child slots independently from retained physical storage.</summary>
[NotInParallel]
public sealed class PanelVisualSlotTests
{
    /// <summary>The number of original slots in the range control.</summary>
    private const int InitialCount = 3;

    /// <summary>The slot count after appending to a partially removed range.</summary>
    private const int AppendedCount = 4;

    /// <summary>The number of requested removals in the native control.</summary>
    private const int RemovalCount = 2;

    /// <summary>Empty panels reject every requested child with native parameter identity.</summary>
    /// <param name="index">The invalid child index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(0)]
    [Arguments(1)]
    public async Task EmptyPanelRejectsChild(int index)
    {
        var owner = new StackPanel();
        var error = Capture(() => VisualTreeHelper.GetChild(owner, index));
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(0);
        await Assert.That(error is ArgumentOutOfRangeException { ParamName: "index" }).IsTrue();
    }

    /// <summary>The two protected hooks are native overrides declared by Panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedHookShapeMatchesNative()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var method = typeof(Panel).GetMethod("GetVisualChild", flags)!;
        var getter = typeof(Panel).GetProperty("VisualChildrenCount", flags)!.GetMethod!;
        await Assert.That(method is { IsFamily: true, IsVirtual: true, IsFinal: false } && method.GetBaseDefinition().DeclaringType == typeof(Visual)).IsTrue();
        await Assert.That(getter is { IsFamily: true, IsVirtual: true, IsFinal: false } && getter.GetBaseDefinition().DeclaringType == typeof(Visual)).IsTrue();
    }

    /// <summary>A failed range leaves a null declared slot even after a new visual is appended.</summary>
    /// <param name="append">Whether to append after the failed callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedRangeRetainsDeclaredNullSlot(bool append)
    {
        var owner = new StackPanel();
        var first = new ObservedChild();
        var second = new Border();
        var third = new Border();
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        _ = owner.Children.Add(third);
        var original = new InvalidOperationException("slot failure");
        first.Removed = () => throw original;
        var error = Capture(() => owner.Children.RemoveRange(0, RemovalCount));
        var appended = new Border();
        if (append)
        {
            _ = owner.Children.Add(appended);
        }

        await Assert.That(ReferenceEquals(error, original)).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(append ? AppendedCount : InitialCount);
        await Assert.That(VisualTreeHelper.GetChild(owner, 0) is null).IsTrue();
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetChild(owner, 1), second)).IsTrue();
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetChild(owner, InitialCount - 1), third)).IsTrue();
        await Assert.That(!append || ReferenceEquals(VisualTreeHelper.GetChild(owner, InitialCount), appended)).IsTrue();
    }

    /// <summary>Declared tree queries preserve un-compacted slots inside actual visual callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeCallbackObservesDeclaredSlots()
    {
        var owner = new StackPanel();
        var first = new ObservedChild();
        var second = new Border();
        var third = new Border();
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        _ = owner.Children.Add(third);
        var count = -1;
        var nullSlot = false;
        var retainedSecond = false;
        first.Removed = () =>
        {
            count = VisualTreeHelper.GetChildrenCount(owner);
            nullSlot = VisualTreeHelper.GetChild(owner, 0) is null;
            retainedSecond = ReferenceEquals(VisualTreeHelper.GetChild(owner, 1), second);
        };
        owner.Children.RemoveRange(0, RemovalCount);
        await Assert.That(count).IsEqualTo(InitialCount);
        await Assert.That(nullSlot && retainedSecond).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(1);
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetChild(owner, 0), third)).IsTrue();
    }

    /// <summary>Raw protected attachments do not become declared Panel collection slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignRawVisualIsNotADeclaredPanelSlot()
    {
        var owner = new RawPanel();
        var raw = new DrawingVisual();
        owner.Own(raw);
        var error = Capture(() => VisualTreeHelper.GetChild(owner, 0));
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(raw), owner)).IsTrue();
        await Assert.That(VisualTreeHelper.GetChildrenCount(owner)).IsEqualTo(0);
        await Assert.That(error is ArgumentOutOfRangeException { ParamName: "index" }).IsTrue();
    }

    /// <summary>Captures an actual application failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original exception, if any.</returns>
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

    /// <summary>Publishes a callback from actual physical removal.</summary>
    private sealed class ObservedChild : Border
    {
        /// <summary>Gets or sets the removal observer.</summary>
        internal Action? Removed { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject? oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (VisualParent is not null)
            {
                return;
            }

            Removed?.Invoke();
        }
    }

    /// <summary>Exposes only the native protected physical attachment operation.</summary>
    private sealed class RawPanel : Panel
    {
        /// <summary>Adds a physical child outside the UIElementCollection.</summary>
        /// <param name="child">The raw visual.</param>
        internal void Own(Visual child) => AddVisualChild(child);
    }
}
