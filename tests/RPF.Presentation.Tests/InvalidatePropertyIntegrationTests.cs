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
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.TwoWay)]
    [Arguments(BindingMode.OneTime)]
    [Arguments(BindingMode.OneWayToSource)]
    public Task BindingRefreshPreservesModeIdentityAndExternalTransferPolicy(BindingMode mode)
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
        Check(ReferenceEquals(target.GetBindingExpression(Element.ValueProperty), expression), "Explicit refresh must retain the installed expression identity.");
        Check(Equals(target.GetValue(Element.ValueProperty), expected), "Unnotified external state must not become an implicit forced binding transfer.");
        Check(source.Reads == reads && source.Writes == writes, "Refresh must preserve the installed binding mode's existing transfer policy.");
        return Task.CompletedTask;
    }

    /// <summary>A pending expression retains later legitimate raw admission after nested effective invalidation.</summary>
    /// <param name="template">Whether the expression owns the template layer.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task InvalidationInsidePendingExpressionPreservesLateRawAdmission(bool template)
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
        Check(ReferenceEquals(target.GetBindingExpression(Element.ValueProperty), expression), "A nested effective refresh must preserve the pending expression's raw ownership.");
        target.InvalidateProperty(Element.ValueProperty);
        Check(Equals(target.GetValue(Element.ValueProperty), Nested), "A later explicit refresh must expose the still-owned accepted expression base.");
        Check(template || Equals(target.ReadLocalValue(Element.ValueProperty), Nested), "The owned local expression must retain its actual raw source.");
        return Task.CompletedTask;
    }

    /// <summary>Dynamic resource subscriptions continue producing values after explicit property refresh.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DynamicResourceProducerSurvivesRefresh()
    {
        const string Key = "invalidate-live-resource";
        var target = new TextBlock();
        target.Resources[Key] = "first";
        target.SetResourceReference(TextBlock.TextProperty, Key);
        target.InvalidateProperty(TextBlock.TextProperty);
        target.Resources[Key] = "second";
        target.InvalidateProperty(TextBlock.TextProperty);
        Check(target.Text == "second", "Refresh must retain the accepted resource origin and its live producer.");
        target.Resources[Key] = "third";
        Check(target.Text == "third", "A later real resource change must still reach the target.");
        return Task.CompletedTask;
    }

    /// <summary>Style sources are reevaluated without fabricating local assignments.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task StyleOriginSurvivesCoercionRefresh()
    {
        var style = new Style(typeof(Element));
        style.Setters.Add(new Setter(Element.ValueProperty, Raw));
        var target = new Element { Style = style, Ceiling = Constraint };
        target.InvalidateProperty(Element.ValueProperty);
        Check(Equals(target.GetValue(Element.ValueProperty), Constraint), "The current style raw value must participate in effective reevaluation.");
        Check(ReferenceEquals(target.ReadLocalValue(Element.ValueProperty), DependencyProperty.UnsetValue), "A style refresh must not acquire a local source.");
        target.Ceiling = Nested;
        target.InvalidateProperty(Element.ValueProperty);
        Check(Equals(target.GetValue(Element.ValueProperty), Raw), "A later refresh must still see the style source.");
        return Task.CompletedTask;
    }

    /// <summary>Inherited source ownership remains attached to the current parent after a no-change refresh.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task InheritedContextProducerSurvivesRefresh()
    {
        var initial = new object();
        var replacement = new object();
        var parent = new StackPanel { DataContext = initial };
        var child = new TextBlock();
        _ = parent.Children.Add(child);
        child.InvalidateProperty(FrameworkElement.DataContextProperty);
        Check(ReferenceEquals(child.DataContext, initial), "Refresh must preserve the selected inherited context.");
        parent.DataContext = replacement;
        Check(ReferenceEquals(child.DataContext, replacement), "Parent inheritance must remain live after refresh.");
        Check(ReferenceEquals(child.ReadLocalValue(FrameworkElement.DataContextProperty), DependencyProperty.UnsetValue), "Inherited refresh must not fabricate a local context.");
        return Task.CompletedTask;
    }

    /// <summary>Animation stays above current and removing it reveals the same accepted current base.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExistingAnimationOverlayAndCurrentBaseSurviveRefresh()
    {
        var brush = new SolidColorBrush(Colors.Red);
        brush.SetValue(Brush.OpacityProperty, RawOpacity);
        brush.SetCurrentValue(Brush.OpacityProperty, CurrentOpacity);
        brush.BeginAnimation(Brush.OpacityProperty, new DoubleAnimation(AnimatedOpacity, AnimatedOpacity, TimeSpan.FromMinutes(1)));
        brush.InvalidateProperty(Brush.OpacityProperty);
        Check(Equals(brush.GetValue(Brush.OpacityProperty), AnimatedOpacity), "Explicit refresh must use the existing animation overlay.");
        Check(Equals(brush.GetAnimationBaseValue(Brush.OpacityProperty), CurrentOpacity), "The accepted current base must remain below animation.");
        brush.BeginAnimation(Brush.OpacityProperty, null);
        brush.InvalidateProperty(Brush.OpacityProperty);
        Check(
            Equals(brush.GetValue(Brush.OpacityProperty), CurrentOpacity) && Equals(brush.ReadLocalValue(Brush.OpacityProperty), RawOpacity),
            "Removing animation must reveal current without replacing the raw local source.");
        return Task.CompletedTask;
    }
}
