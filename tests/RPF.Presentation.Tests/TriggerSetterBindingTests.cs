// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using RPF.CompiledBindings;
using RPF.Core.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies a Binding and a compiled binding as the value of a setter of a style trigger or of a control template trigger is
/// evaluated for the element while the trigger is active, follows its source, goes away with the trigger and writes back when two-way.
/// </summary>
public sealed class TriggerSetterBindingTests
{
    /// <summary>The tag that makes the triggers active.</summary>
    private const string On = "on";

    /// <summary>What holds the trigger.</summary>
    public enum Host
    {
        /// <summary>A style.</summary>
        Style,

        /// <summary>A control template.</summary>
        Template,
    }

    /// <summary>The kinds of trigger.</summary>
    public enum TriggerKind
    {
        /// <summary>A property trigger.</summary>
        Trigger,

        /// <summary>A data trigger.</summary>
        DataTrigger,

        /// <summary>A multi trigger.</summary>
        MultiTrigger,
    }

    /// <summary>Creates the combinations of what holds the trigger, the kind of trigger and the kind of binding.</summary>
    /// <returns>The arguments of each test.</returns>
    public static IEnumerable<Func<(Host Host, TriggerKind Kind, bool Compiled)>> Cases()
    {
        foreach (var host in new[] { Host.Style, Host.Template })
        {
            foreach (var kind in new[] { TriggerKind.Trigger, TriggerKind.DataTrigger, TriggerKind.MultiTrigger })
            {
                yield return () => (host, kind, false);
                yield return () => (host, kind, true);
            }
        }
    }

    /// <summary>Verifies the value of a setter binding while the trigger is active, and its removal when the trigger stops being active.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <param name="kind">The kind of trigger.</param>
    /// <param name="compiled">Whether the binding is a compiled binding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task ValueFollowsTheSourceWhileTheTriggerIsActive(Host host, TriggerKind kind, bool compiled)
    {
        var source = new SelectableItem { IsSelected = true };
        var item = Create(host, kind, CreateBinding(compiled, BindingMode.OneWay), source);
        var inactive = item.IsSelected;

        item.Tag = On;
        var active = item.IsSelected;
        source.IsSelected = false;
        var followed = item.IsSelected;
        source.IsSelected = true;
        var followedAgain = item.IsSelected;
        item.Tag = null;
        var removed = item.IsSelected;
        source.IsSelected = false;
        source.IsSelected = true;
        var afterRemoval = item.IsSelected;
        item.Tag = On;
        var reactivated = item.IsSelected;

        await Assert.That((inactive, active, followed, followedAgain, removed, afterRemoval, reactivated)).IsEqualTo((false, true, false, true, false, false, true));
    }

    /// <summary>Verifies a two-way binding writes a value the element gives itself while the trigger is active, and not after it stopped.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <param name="kind">The kind of trigger.</param>
    /// <param name="compiled">Whether the binding is a compiled binding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task TwoWayBindingWritesWhileTheTriggerIsActive(Host host, TriggerKind kind, bool compiled)
    {
        var source = new SelectableItem { IsSelected = true };
        var item = Create(host, kind, CreateBinding(compiled, BindingMode.TwoWay), source);

        item.Tag = On;
        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        var written = source.IsSelected;
        source.IsSelected = true;
        var fromSource = item.IsSelected;
        item.Tag = null;
        var writesBefore = source.Writes;
        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, true);
        var writesAfter = source.Writes;

        await Assert.That((written, fromSource)).IsEqualTo((false, true));
        await Assert.That(writesAfter).IsEqualTo(writesBefore);
    }

    /// <summary>Verifies a one-way binding does not write.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <param name="kind">The kind of trigger.</param>
    /// <param name="compiled">Whether the binding is a compiled binding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task OneWayBindingDoesNotWrite(Host host, TriggerKind kind, bool compiled)
    {
        var source = new SelectableItem { IsSelected = true };
        var item = Create(host, kind, CreateBinding(compiled, BindingMode.OneWay), source);

        item.Tag = On;
        item.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);

        await Assert.That(source.IsSelected).IsTrue();
    }

    /// <summary>Verifies a setter binding of a trigger that is active at the start of the element is evaluated at once.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <param name="compiled">Whether the binding is a compiled binding.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Host.Style, false)]
    [Arguments(Host.Style, true)]
    [Arguments(Host.Template, false)]
    [Arguments(Host.Template, true)]
    public async Task TriggerThatIsActiveFromTheStartAppliesTheBinding(Host host, bool compiled)
    {
        var source = new SelectableItem { IsSelected = true };
        var item = Create(host, TriggerKind.Trigger, CreateBinding(compiled, BindingMode.TwoWay), source, On);

        await Assert.That(item.IsSelected).IsTrue();
    }

    /// <summary>Verifies each element a trigger applies to evaluates the binding for its own data context.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Host.Style)]
    [Arguments(Host.Template)]
    public async Task EachElementUsesItsOwnDataContext(Host host)
    {
        var firstSource = new SelectableItem { IsSelected = true };
        var secondSource = new SelectableItem();
        var binding = CreateBinding(false, BindingMode.TwoWay);
        var first = Create(host, TriggerKind.Trigger, binding, firstSource, On);
        var second = Create(host, TriggerKind.Trigger, binding, secondSource, On);

        second.SetCurrentValue(ListBoxItem.IsSelectedProperty, true);

        await Assert.That((first.IsSelected, second.IsSelected, firstSource.IsSelected, secondSource.IsSelected)).IsEqualTo((true, true, true, true));
    }

    /// <summary>Verifies a setter binding of a template trigger that targets a named element is evaluated for that element and writes back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateTriggerBindingOfANamedTargetWritesBack()
    {
        var source = new SelectableItem { Name = "first" };
        var template = new ControlTemplate(typeof(ListBoxItem)) { VisualTree = new(typeof(TextBox), "part") };
        var trigger = new Trigger { Property = FrameworkElement.TagProperty, Value = On };
        trigger.Setters.Add(new Setter(TextBox.TextProperty, new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay }, "part"));
        template.Triggers.Add(trigger);
        var item = new ListBoxItem { DataContext = source, Template = template };
        _ = item.ApplyTemplate();
        var part = (TextBox)template.FindName("part", item);

        item.Tag = On;
        var shown = part.Text;
        part.SetCurrentValue(TextBox.TextProperty, "typed");
        var written = source.Name;
        source.Name = "second";
        var followed = part.Text;
        item.Tag = null;

        await Assert.That((shown, written, followed)).IsEqualTo(("first", "typed", "second"));
        await Assert.That(part.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Creates a compiled binding to whether an item is selected.</summary>
    /// <param name="compiled">Whether to create a compiled binding.</param>
    /// <param name="mode">The direction of the binding.</param>
    /// <returns>The binding.</returns>
    private static BindingBase CreateBinding(bool compiled, BindingMode mode)
    {
        if (!compiled)
        {
            return new Binding(nameof(SelectableItem.IsSelected)) { Mode = mode };
        }

        var binding = CompiledBinding.Create<SelectableItem, bool>(
            static item => CompiledBindingValue.From(item.IsSelected),
            static (item, value) =>
            {
                item.IsSelected = value;
                return true;
            },
            static (item, observer) => observer.Observe(item, nameof(SelectableItem.IsSelected)));
        binding.Mode = mode;
        return binding;
    }

    /// <summary>Creates a trigger of a kind that is active while the tag of the element is <see cref="On"/>.</summary>
    /// <param name="kind">The kind of trigger.</param>
    /// <param name="setter">The setter of the trigger.</param>
    /// <returns>The trigger.</returns>
    private static TriggerBase CreateTrigger(TriggerKind kind, Setter setter)
    {
        if (kind == TriggerKind.DataTrigger)
        {
            var data = new DataTrigger { Binding = new Binding(nameof(FrameworkElement.Tag)) { RelativeSource = RelativeSource.Self }, Value = On };
            data.Setters.Add(setter);
            return data;
        }

        if (kind == TriggerKind.MultiTrigger)
        {
            var multi = new MultiTrigger();
            multi.Conditions.Add(new(FrameworkElement.TagProperty, On));
            multi.Conditions.Add(new(UIElement.IsEnabledProperty, true));
            multi.Setters.Add(setter);
            return multi;
        }

        var trigger = new Trigger { Property = FrameworkElement.TagProperty, Value = On };
        trigger.Setters.Add(setter);
        return trigger;
    }

    /// <summary>Creates an item whose style or template has a trigger that sets whether it is selected through a binding.</summary>
    /// <param name="host">What holds the trigger.</param>
    /// <param name="kind">The kind of trigger.</param>
    /// <param name="binding">The binding the setter has as its value.</param>
    /// <param name="source">The data context of the item.</param>
    /// <param name="tag">The tag of the item.</param>
    /// <returns>The item.</returns>
    private static ListBoxItem Create(Host host, TriggerKind kind, BindingBase binding, SelectableItem source, string? tag = null)
    {
        var trigger = CreateTrigger(kind, new(ListBoxItem.IsSelectedProperty, binding));
        if (host == Host.Style)
        {
            var style = new Style(typeof(ListBoxItem));
            style.Triggers.Add(trigger);
            return new ListBoxItem { DataContext = source, Style = style, Tag = tag };
        }

        var template = new ControlTemplate(typeof(ListBoxItem)) { Factory = static _ => new Border() };
        template.Triggers.Add(trigger);
        var item = new ListBoxItem { DataContext = source, Template = template, Tag = tag };
        _ = item.ApplyTemplate();
        return item;
    }
}
