// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks explicit refresh preserves installed source owners and the existing animation engine.</summary>
[NotInParallel]
public sealed partial class InvalidatePropertyIntegrationTests
{
    /// <summary>Refresh does not force external binding transfer or replace the installed mode.</summary>
    /// <param name="mode">The installed public binding mode.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.TwoWay)]
    [Arguments(BindingMode.OneTime)]
    [Arguments(BindingMode.OneWayToSource)]
    public async Task BindingRefreshPreservesModeIdentityAndExternalTransferPolicy(BindingMode mode)
    {
        var source = new Source { Value = Raw };
        var target = new Element();
        using var expression = target.SetBinding(Element.ValueProperty, new Binding(nameof(Source.Value)) { Source = source, Mode = mode });
        var reads = source.Reads;
        var writes = source.Writes;
        var expected = target.GetValue(Element.ValueProperty);
        source.AssignSilently(Nested);
        target.InvalidateProperty(Element.ValueProperty);
        target.InvalidateProperty(Element.ValueProperty);
        var observed1 = ReferenceEquals(target.GetBindingExpression(Element.ValueProperty), expression);
        var observed2 = Equals(target.GetValue(Element.ValueProperty), expected);
        var observed3 = source.Reads == reads && source.Writes == writes;

        await Assert.That(observed1).IsTrue().Because("Explicit refresh must retain the installed expression identity.");
        await Assert.That(observed2).IsTrue().Because("Unnotified external state must not become an implicit forced binding transfer.");
        await Assert.That(observed3).IsTrue().Because("Refresh must preserve the installed binding mode's existing transfer policy.");
    }

    /// <summary>A pending expression retains later legitimate raw admission after nested effective invalidation.</summary>
    /// <param name="template">Whether the expression owns the template layer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidationInsidePendingExpressionPreservesLateRawAdmission(bool template)
    {
        var source = new Source { Value = Raw };
        var target = new Element();
        var definition = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };
        using var expression = template ? target.SetTemplateBinding(Element.ValueProperty, definition) : target.SetBinding(Element.ValueProperty, definition);
        source.AssignSilently(Nested);
        target.Coercing = _ =>
        {
            target.InvalidateProperty(Element.ValueProperty);
            return Outer;
        };
        expression.UpdateTarget();
        var observed1 = ReferenceEquals(target.GetBindingExpression(Element.ValueProperty), expression);
        target.InvalidateProperty(Element.ValueProperty);
        var observed2 = Equals(target.GetValue(Element.ValueProperty), Nested);
        var observed3 = template || ReferenceEquals(target.ReadLocalValue(Element.ValueProperty), expression);
        var observed4 = target.CaptureRawSourceValues().Exists(static value => Equals(value, Nested));

        await Assert.That(observed1).IsTrue().Because("A nested effective refresh must preserve the pending expression's raw ownership.");
        await Assert.That(observed2).IsTrue().Because("A later explicit refresh must expose the still-owned accepted expression base.");
        await Assert.That(observed3).IsTrue().Because("The owned local expression must retain its inspection identity.");
        await Assert.That(observed4).IsTrue().Because("The actual raw source must remain accepted independently of local projection.");
    }

    /// <summary>Dynamic resource subscriptions continue producing values after explicit property refresh.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DynamicResourceProducerSurvivesRefresh()
    {
        const string ResourceName = "invalidate-live-resource";
        var target = new TextBlock();
        target.Resources[ResourceName] = "first";
        target.SetResourceReference(TextBlock.TextProperty, ResourceName);
        target.InvalidateProperty(TextBlock.TextProperty);
        target.Resources[ResourceName] = "second";
        target.InvalidateProperty(TextBlock.TextProperty);
        var observed1 = target.Text == "second";
        target.Resources[ResourceName] = "third";
        var observed2 = target.Text == "third";

        await Assert.That(observed1).IsTrue().Because("Refresh must retain the accepted resource origin and its live producer.");
        await Assert.That(observed2).IsTrue().Because("A later real resource change must still reach the target.");
    }

    /// <summary>Style sources are reevaluated without fabricating local assignments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StyleOriginSurvivesCoercionRefresh()
    {
        var style = new Style(typeof(Element));
        style.Setters.Add(new Setter(Element.ValueProperty, Raw));
        var target = new Element { Style = style, Ceiling = Constraint };
        target.InvalidateProperty(Element.ValueProperty);
        var observed1 = Equals(target.GetValue(Element.ValueProperty), Constraint);
        var observed2 = ReferenceEquals(target.ReadLocalValue(Element.ValueProperty), DependencyProperty.UnsetValue);
        target.Ceiling = Nested;
        target.InvalidateProperty(Element.ValueProperty);
        var observed3 = Equals(target.GetValue(Element.ValueProperty), Raw);

        await Assert.That(observed1).IsTrue().Because("The current style raw value must participate in effective reevaluation.");
        await Assert.That(observed2).IsTrue().Because("A style refresh must not acquire a local source.");
        await Assert.That(observed3).IsTrue().Because("A later refresh must still see the style source.");
    }

    /// <summary>Inherited source ownership remains attached to the current parent after a no-change refresh.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InheritedContextProducerSurvivesRefresh()
    {
        var initial = new object();
        var replacement = new object();
        var parent = new StackPanel { DataContext = initial };
        var child = new TextBlock();
        _ = parent.Children.Add(child);
        child.InvalidateProperty(FrameworkElement.DataContextProperty);
        var observed1 = ReferenceEquals(child.DataContext, initial);
        parent.DataContext = replacement;
        var observed2 = ReferenceEquals(child.DataContext, replacement);
        var observed3 = ReferenceEquals(child.ReadLocalValue(FrameworkElement.DataContextProperty), DependencyProperty.UnsetValue);

        await Assert.That(observed1).IsTrue().Because("Refresh must preserve the selected inherited context.");
        await Assert.That(observed2).IsTrue().Because("Parent inheritance must remain live after refresh.");
        await Assert.That(observed3).IsTrue().Because("Inherited refresh must not fabricate a local context.");
    }

    /// <summary>Animation remains active while invalidation retires the current modifier and restores the original raw base.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidationPreservesAnimationAndRetiresCurrentBase()
    {
        var brush = new SolidColorBrush(Colors.Red);
        brush.SetValue(Brush.OpacityProperty, RawOpacity);
        brush.SetCurrentValue(Brush.OpacityProperty, CurrentOpacity);
        brush.BeginAnimation(Brush.OpacityProperty, new DoubleAnimation(AnimatedOpacity, AnimatedOpacity, TimeSpan.FromMinutes(1)));
        GradientAnimationClockTests.PumpAnimationTick();
        brush.InvalidateProperty(Brush.OpacityProperty);
        var observed1 = Equals(brush.GetValue(Brush.OpacityProperty), AnimatedOpacity);
        var observed2 = Equals(brush.GetAnimationBaseValue(Brush.OpacityProperty), RawOpacity);
        brush.BeginAnimation(Brush.OpacityProperty, null);
        brush.InvalidateProperty(Brush.OpacityProperty);
        var observed3 = Equals(brush.GetValue(Brush.OpacityProperty), RawOpacity) &&
            Equals(brush.ReadLocalValue(Brush.OpacityProperty), RawOpacity) && brush.CaptureRawSourceValues().Contains(RawOpacity);

        await Assert.That(observed1).IsTrue().Because("Explicit refresh must use the existing animation overlay.");
        await Assert.That(observed2).IsTrue().Because("Invalidation must resolve the preserved raw animation base.");
        await Assert.That(observed3).IsTrue().Because("Removing animation must reveal the original raw local source.");
    }
}
