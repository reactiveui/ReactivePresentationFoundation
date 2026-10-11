// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Verifies the triggers of the default style of a control type take part in its styling the way the triggers of a WPF theme style do.</summary>
public sealed class DefaultStyleTriggerTests
{
    /// <summary>Verifies a trigger of the default style replaces the value of its setter while its condition holds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerReplacesTheSetterWhileItsConditionHolds()
    {
        var probe = new TriggerProbe();
        var initial = probe.Background;

        probe.IsEnabled = false;
        var triggered = probe.Background;
        probe.IsEnabled = true;

        await Assert.That(initial).IsSameReferenceAs(Brushes.Red);
        await Assert.That(triggered).IsSameReferenceAs(Brushes.Blue);
        await Assert.That(probe.Background).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Verifies the style of the application takes precedence over an active trigger of the default style, and a local value over both.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationStyleAndLocalValueTakePrecedence()
    {
        var style = new Style(typeof(TriggerProbe));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Green));
        var probe = new TriggerProbe { IsEnabled = false, Style = style };
        var styled = probe.Background;

        probe.Background = Brushes.Yellow;
        var local = probe.Background;
        probe.ClearValue(Control.BackgroundProperty);
        probe.Style = null;

        await Assert.That(styled).IsSameReferenceAs(Brushes.Green);
        await Assert.That(local).IsSameReferenceAs(Brushes.Yellow);
        await Assert.That(probe.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>
    /// Verifies a trigger of the default style can supply the template: like the template of a setter it is held back until the default
    /// style is activated, and it gives way to the template of the setter when its condition ends.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerSuppliesTheTemplate()
    {
        var probe = new TriggerProbe();
        var deferred = probe.Template;

        probe.UpdateDefaultStyle();
        var untagged = probe.Template;
        probe.Tag = nameof(TriggerProbe);
        var tagged = probe.Template;
        probe.Tag = null;

        await Assert.That(deferred).IsNull();
        await Assert.That(untagged).IsSameReferenceAs(TriggerProbe.UntaggedTemplate);
        await Assert.That(tagged).IsSameReferenceAs(TriggerProbe.TaggedTemplate);
        await Assert.That(probe.Template).IsSameReferenceAs(TriggerProbe.UntaggedTemplate);
        await Assert.That(TriggerProbe.UntaggedTemplate.IsSealed).IsTrue();
    }

    /// <summary>
    /// Verifies the resources of the default style take part in resource lookup for the control and the elements below it, after the
    /// resources of the control and of its own style, as the resources of a WPF theme style do.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourcesOfTheDefaultStyleAreFound()
    {
        var probe = new TriggerProbe();
        var child = new Border();
        probe.AddChild(child);
        var fromTheme = (probe.TryFindResource(TriggerProbe.ResourceKey), child.TryFindResource(TriggerProbe.ResourceKey));

        var style = new Style(typeof(TriggerProbe));
        style.Resources.Add(TriggerProbe.ResourceKey, Brushes.Green);
        probe.Style = style;
        var fromStyle = child.TryFindResource(TriggerProbe.ResourceKey);
        probe.Resources[TriggerProbe.ResourceKey] = Brushes.Yellow;

        await Assert.That(fromTheme.Item1).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(fromTheme.Item2).IsSameReferenceAs(Brushes.Orange);
        await Assert.That(fromStyle).IsSameReferenceAs(Brushes.Green);
        await Assert.That(child.TryFindResource(TriggerProbe.ResourceKey)).IsSameReferenceAs(Brushes.Yellow);
        await Assert.That(new Border().TryFindResource(TriggerProbe.ResourceKey)).IsNull();
    }

    /// <summary>Verifies a control type that derives from one with a default style gets the triggers of that style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedTypeGetsTheTriggers()
    {
        var probe = new DerivedProbe { IsEnabled = false };

        await Assert.That(probe.Background).IsSameReferenceAs(Brushes.Blue);
    }

    /// <summary>A control whose default style has a setter and triggers.</summary>
    private class TriggerProbe : Control
    {
        /// <summary>Registers the default style without changing the style of any shipping control.</summary>
        static TriggerProbe()
        {
            var style = new Style(typeof(TriggerProbe));
            style.Setters.Add(new Setter(BackgroundProperty, Brushes.Red));
            style.Setters.Add(new Setter(TemplateProperty, TaggedTemplate));
            var disabled = new Trigger { Property = IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(BackgroundProperty, Brushes.Blue));
            style.Triggers.Add(disabled);
            var untagged = new Trigger { Property = TagProperty, Value = null };
            untagged.Setters.Add(new Setter(TemplateProperty, UntaggedTemplate));
            style.Triggers.Add(untagged);
            style.Resources.Add(ResourceKey, Brushes.Orange);
            var registry = typeof(Control).Assembly.GetType("System.Windows.Controls.DefaultControlStyle", throwOnError: true)!;
            var register = registry.GetMethod("RegisterStyle", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            _ = register.Invoke(null, [typeof(TriggerProbe), style]);
        }

        /// <summary>Gets the key of the resource the default style defines.</summary>
        internal static object ResourceKey { get; } = new();

        /// <summary>Gets the template of the setter, which a control with a tag has.</summary>
        internal static ControlTemplate TaggedTemplate { get; } = new(typeof(TriggerProbe)) { VisualTree = new(typeof(Border)) };

        /// <summary>Gets the template of the trigger, which a control without a tag has.</summary>
        internal static ControlTemplate UntaggedTemplate { get; } = new(typeof(TriggerProbe)) { VisualTree = new(typeof(Grid)) };

        /// <summary>Makes an element a logical and visual child of the control.</summary>
        /// <param name="child">The element.</param>
        internal void AddChild(UIElement child)
        {
            AddLogicalChild(child);
            AddVisualChild(child);
        }
    }

    /// <summary>A control that has no default style of its own.</summary>
    private sealed class DerivedProbe : TriggerProbe;
}
#endif
