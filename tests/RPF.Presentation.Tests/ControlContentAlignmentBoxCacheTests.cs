// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies all public enum assignments retain layout, binding and notification behavior.</summary>
public sealed class ControlContentAlignmentBoxCacheTests
{
    /// <summary>The number of defined alignment values on each axis.</summary>
    private const int ValidCount = 4;

    /// <summary>The allocated content extent.</summary>
    private const double Extent = 100;

    /// <summary>The explicit child extent.</summary>
    private const double ChildExtent = 20;

    /// <summary>The centered position of the explicit child.</summary>
    private const double CenterOffset = 40;

    /// <summary>The trailing position of the explicit child.</summary>
    private const double EndOffset = 80;

    /// <summary>Every defined value reaches bindings and observers exactly once per effective change.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AllDefinedAssignmentsPreserveLayoutBindingsAndNotifications()
    {
        var child = new Border { Width = ChildExtent, Height = ChildExtent };
        var source = new UserControl { Content = child, OverridesDefaultStyle = true };
        var target = new Control();
        var horizontal = new List<object?>();
        var vertical = new List<object?>();
        using var horizontalSubscription = source.ObserveValue(Control.HorizontalContentAlignmentProperty).Subscribe(new Observer<object?>(horizontal.Add));
        using var verticalSubscription = source.ObserveValue(Control.VerticalContentAlignmentProperty).Subscribe(new Observer<object?>(vertical.Add));
        _ = target.SetBinding(Control.HorizontalContentAlignmentProperty, new Binding(nameof(Control.HorizontalContentAlignment)) { Source = source });
        _ = target.SetBinding(Control.VerticalContentAlignmentProperty, new Binding(nameof(Control.VerticalContentAlignment)) { Source = source });
        double[] expectedOffsets = [0, CenterOffset, EndOffset, CenterOffset];
        for (var index = 0; index < ValidCount; index++)
        {
            source.HorizontalContentAlignment = (HorizontalAlignment)index;
            source.VerticalContentAlignment = (VerticalAlignment)index;
            source.HorizontalContentAlignment = (HorizontalAlignment)index;
            source.VerticalContentAlignment = (VerticalAlignment)index;
            source.Measure(new(Extent, Extent));
            source.Arrange(new(0, 0, Extent, Extent));
            await Assert.That(child.Bounds.X).IsEqualTo(expectedOffsets[index]);
            await Assert.That(child.Bounds.Y).IsEqualTo(expectedOffsets[index]);
            await Assert.That(target.HorizontalContentAlignment).IsEqualTo((HorizontalAlignment)index);
            await Assert.That(target.VerticalContentAlignment).IsEqualTo((VerticalAlignment)index);
            await Assert.That(source.ReadLocalValue(Control.HorizontalContentAlignmentProperty)).IsTypeOf<HorizontalAlignment>();
            await Assert.That(source.ReadLocalValue(Control.VerticalContentAlignmentProperty)).IsTypeOf<VerticalAlignment>();
        }

        source.ClearValue(Control.HorizontalContentAlignmentProperty);
        source.ClearValue(Control.VerticalContentAlignmentProperty);
        await Assert.That(horizontal.Count).IsEqualTo(ValidCount + 1);
        await Assert.That(vertical.Count).IsEqualTo(ValidCount + 1);
        await Assert.That(horizontal[0]).IsEqualTo(HorizontalAlignment.Stretch);
        await Assert.That(vertical[0]).IsEqualTo(VerticalAlignment.Stretch);
        for (var index = 0; index < ValidCount; index++)
        {
            await Assert.That(horizontal[index + 1]).IsEqualTo((HorizontalAlignment)index);
            await Assert.That(vertical[index + 1]).IsEqualTo((VerticalAlignment)index);
        }

        await Assert.That(source.ReadLocalValue(Control.HorizontalContentAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(source.ReadLocalValue(Control.VerticalContentAlignmentProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Undefined CLR and direct dependency-property assignments retain normal validation without publishing changes.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InvalidAssignmentsDoNotChangeValuesOrNotifications()
    {
        var source = new UserControl
        {
            Content = new Border { Width = ChildExtent, Height = ChildExtent },
            HorizontalContentAlignment = HorizontalAlignment.Right,
            VerticalContentAlignment = VerticalAlignment.Bottom,
        };
        source.Measure(new(Extent, Extent));
        source.Arrange(new(0, 0, Extent, Extent));
        var horizontal = new List<object?>();
        var vertical = new List<object?>();
        using var horizontalSubscription = source.ObserveValue(Control.HorizontalContentAlignmentProperty).Subscribe(new Observer<object?>(horizontal.Add));
        using var verticalSubscription = source.ObserveValue(Control.VerticalContentAlignmentProperty).Subscribe(new Observer<object?>(vertical.Add));
        foreach (var invalid in new[] { -1, ValidCount, int.MinValue, int.MaxValue })
        {
            await Assert.That(() => source.HorizontalContentAlignment = (HorizontalAlignment)invalid).Throws<ArgumentException>();
            await Assert.That(() => source.VerticalContentAlignment = (VerticalAlignment)invalid).Throws<ArgumentException>();
            await Assert.That(() => source.SetValue(Control.HorizontalContentAlignmentProperty, (HorizontalAlignment)invalid)).Throws<ArgumentException>();
            await Assert.That(() => source.SetValue(Control.VerticalContentAlignmentProperty, (VerticalAlignment)invalid)).Throws<ArgumentException>();
        }

        await Assert.That(source.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(source.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Bottom);
        await Assert.That(source.IsArrangeValid).IsTrue();
        await Assert.That(horizontal.Count).IsEqualTo(1);
        await Assert.That(vertical.Count).IsEqualTo(1);
    }
}
