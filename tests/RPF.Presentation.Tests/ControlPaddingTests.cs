// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies control padding contributes to default content layout.</summary>
public sealed class ControlPaddingTests
{
    /// <summary>The content width.</summary>
    private const double ContentWidth = 40;

    /// <summary>The content height.</summary>
    private const double ContentHeight = 30;

    /// <summary>The uniform content inset.</summary>
    private const double Inset = 6;

    /// <summary>The combined opposite insets.</summary>
    private const double BothInsets = Inset + Inset;

    /// <summary>A changed inset used to prove the composition layout path is invalidated.</summary>
    private const double UpdatedInset = Inset + 1;

    /// <summary>The available layout extent.</summary>
    private const double Extent = 100;

    /// <summary>Padding adds to desired size and offsets the child, through the border of the theme template of a user control, as in WPF.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PaddingMeasuresAndArrangesDefaultContent()
    {
        var child = new Border
        {
            Width = ContentWidth,
            Height = ContentHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var control = new UserControl { Content = child, Padding = new(Inset) };
        var parent = new Grid();
        _ = parent.Children.Add(control);
        parent.Measure(new(Extent, Extent));
        var desired = control.DesiredSize;
        parent.Arrange(new(0, 0, Extent, Extent));
        await Assert.That(desired).IsEqualTo(new(ContentWidth + BothInsets, ContentHeight + BothInsets));
        await Assert.That(child.TranslatePoint(default, control)).IsEqualTo(new(Inset, Inset));
        await Assert.That(control.IsMeasureValid).IsTrue();
        await Assert.That(parent.IsMeasureValid).IsTrue();
        control.Padding = new(UpdatedInset);

        // As in WPF, padding affects the measure of the parent, and the template border that takes it measures again.
        await Assert.That(((UIElement)VisualTreeHelper.GetChild(control, 0)).IsMeasureValid).IsFalse();
        await Assert.That(parent.IsMeasureValid).IsFalse();
    }

    /// <summary>Control padding retains WPF's unrestricted value contract.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PaddingAcceptsValuesPermittedByWpf()
    {
        var control = new Control { Padding = new(-Inset, double.NaN, double.PositiveInfinity, double.NegativeInfinity) };
        var metadata = (FrameworkPropertyMetadata)Control.PaddingProperty.GetMetadata(typeof(Control));
        await Assert.That(control.Padding.Left).IsEqualTo(-Inset);
        await Assert.That(double.IsNaN(control.Padding.Top)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(control.Padding.Right)).IsTrue();
        await Assert.That(double.IsNegativeInfinity(control.Padding.Bottom)).IsTrue();
        await Assert.That(Control.PaddingProperty.OwnerType).IsEqualTo(typeof(Control));
        await Assert.That(metadata.AffectsMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.AffectsRender).IsFalse();
    }

    /// <summary>Control border properties retain WPF ownership and reject invalid thickness.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BorderPropertiesUseControlOwnershipAndValidateThickness()
    {
        var brush = new SolidColorBrush(Colors.Red);
        var control = new Control { BorderBrush = brush, BorderThickness = new(Inset) };
        foreach (var invalid in new[] { new Thickness(double.NaN), new Thickness(double.NegativeInfinity), new Thickness(-1) })
        {
            await Assert.That(() => control.BorderThickness = invalid).Throws<ArgumentException>();
        }

        var brushMetadata = (FrameworkPropertyMetadata)Control.BorderBrushProperty.GetMetadata(typeof(Control));
        var thicknessMetadata = (FrameworkPropertyMetadata)Control.BorderThicknessProperty.GetMetadata(typeof(Control));
        await Assert.That(Control.BorderBrushProperty).IsSameReferenceAs(Border.BorderBrushProperty);
        await Assert.That(Control.BorderThicknessProperty).IsSameReferenceAs(Border.BorderThicknessProperty);
        await Assert.That(Control.BorderBrushProperty.OwnerType).IsEqualTo(typeof(Border));
        await Assert.That(Control.BorderThicknessProperty.OwnerType).IsEqualTo(typeof(Border));
        await Assert.That(brushMetadata.AffectsRender).IsFalse();
        await Assert.That(thicknessMetadata.AffectsMeasure).IsFalse();
        await Assert.That(thicknessMetadata.AffectsRender).IsFalse();
        await Assert.That(control.BorderBrush).IsSameReferenceAs(brush);
        await Assert.That(control.BorderThickness).IsEqualTo(new(Inset));
    }

    /// <summary>Control background shares WPF's Panel dependency-property identity.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task BackgroundUsesPanelOwnership()
    {
        var metadata = (FrameworkPropertyMetadata)Control.BackgroundProperty.GetMetadata(typeof(Control));
        await Assert.That(Control.BackgroundProperty).IsSameReferenceAs(Panel.BackgroundProperty);
        await Assert.That(Control.BackgroundProperty.OwnerType).IsEqualTo(typeof(Panel));
        await Assert.That(metadata.AffectsRender).IsFalse();
    }
}
