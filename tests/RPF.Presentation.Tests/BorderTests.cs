// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies border dependency properties and template value precedence.</summary>
public sealed class BorderTests
{
    /// <summary>The named template part.</summary>
    private const string PartName = "Chrome";

    /// <summary>Dependency-property assignments are reflected by every border CLR wrapper.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DependencyPropertiesExposeStoredValues()
    {
        const double Edge = 3;
        var red = Brushes.Red;
        var white = Brushes.White;
        var border = new Border();
        border.SetValue(Border.BackgroundProperty, red);
        border.SetValue(Border.BorderBrushProperty, white);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(Edge));
        border.SetValue(Border.PaddingProperty, new Thickness(Edge));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(Edge));
        var panel = new StackPanel();
        panel.SetValue(Panel.BackgroundProperty, red);
        await Assert.That(border.Background).IsSameReferenceAs(red);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(white);
        await Assert.That(border.BorderThickness).IsEqualTo(new(Edge));
        await Assert.That(border.Padding).IsEqualTo(new(Edge));
        await Assert.That(border.CornerRadius).IsEqualTo(new(Edge));
        await Assert.That(panel.Background).IsSameReferenceAs(red);
    }

    /// <summary>Border dependency-property identities, metadata and validation match WPF.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DependencyPropertyContractsMatchWpf()
    {
        var backgroundMetadata = (FrameworkPropertyMetadata)Border.BackgroundProperty.GetMetadata(typeof(Border));
        var thicknessMetadata = (FrameworkPropertyMetadata)Border.BorderThicknessProperty.GetMetadata(typeof(Border));
        var paddingMetadata = (FrameworkPropertyMetadata)Border.PaddingProperty.GetMetadata(typeof(Border));
        var border = new Border();

        await Assert.That(Border.BackgroundProperty).IsSameReferenceAs(Panel.BackgroundProperty);
        await Assert.That(Border.BackgroundProperty.OwnerType).IsEqualTo(typeof(Panel));
        await Assert.That(backgroundMetadata.AffectsRender).IsTrue();
        await Assert.That(thicknessMetadata.AffectsMeasure).IsTrue();
        await Assert.That(thicknessMetadata.AffectsRender).IsTrue();
        await Assert.That(paddingMetadata.AffectsMeasure).IsTrue();
        await Assert.That(paddingMetadata.AffectsRender).IsTrue();
        await Assert.That(() => border.BorderThickness = new(double.NaN)).Throws<ArgumentException>();
        await Assert.That(() => border.BorderThickness = new(-1)).Throws<ArgumentException>();
        await Assert.That(() => border.Padding = new(double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => border.Padding = new(-1)).Throws<ArgumentException>();
    }

    /// <summary>Named triggers override border template values while preserving explicit assignments.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TemplateBackgroundRestoresAfterTriggersAndLocalValues()
    {
        var red = Brushes.Red;
        var white = Brushes.White;
        var black = Brushes.Black;
        var border = new Border { Name = PartName };
        border.SetTemplateValue(Border.BackgroundProperty, red);
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => border };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger.Setters.Add(new Setter(Border.BackgroundProperty, white) { TargetName = PartName });
        template.Triggers.Add(trigger);
        var owner = new Control { Template = template };
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        await Assert.That(border.Background).IsSameReferenceAs(red);
        owner.IsEnabled = false;
        await Assert.That(border.Background).IsSameReferenceAs(white);
        border.Background = black;
        await Assert.That(border.Background).IsSameReferenceAs(black);
        border.ClearValue(Border.BackgroundProperty);
        await Assert.That(border.Background).IsSameReferenceAs(white);
        owner.IsEnabled = true;
        await Assert.That(border.Background).IsSameReferenceAs(red);
    }

    /// <summary>Template bindings supply the fallback below named triggers and local values.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TemplateBindingRemainsBelowTriggerAndLocalAssignments()
    {
        var red = Brushes.Red;
        var white = Brushes.White;
        var black = Brushes.Black;
        var border = new Border { Name = PartName };
        _ = border.SetTemplateBinding(nameof(Border.Background), new(nameof(Control.Background))
        {
            RelativeSource = new(RelativeSourceMode.TemplatedParent),
        });
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => border };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger.Setters.Add(new Setter(Border.BackgroundProperty, white) { TargetName = PartName });
        template.Triggers.Add(trigger);
        var owner = new Control { Template = template, Background = red };
        await Assert.That(owner.ApplyTemplate()).IsTrue();
        await Assert.That(border.Background).IsSameReferenceAs(red);
        owner.IsEnabled = false;
        owner.Background = black;
        await Assert.That(border.Background).IsSameReferenceAs(white);
        border.Background = red;
        await Assert.That(border.Background).IsSameReferenceAs(red);
        border.ClearValue(Border.BackgroundProperty);
        await Assert.That(border.Background).IsSameReferenceAs(white);
        owner.IsEnabled = true;
        await Assert.That(border.Background).IsSameReferenceAs(black);
    }
}
