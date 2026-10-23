// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies reactive style trigger activation and precedence.</summary>
public sealed class TriggerTests
{
    /// <summary>The ordinary width in publication expectations.</summary>
    private const double ExpectedOrdinaryWidth = 20;

    /// <summary>The triggered width in publication expectations.</summary>
    private const double ExpectedTriggeredWidth = 40;

    /// <summary>The explicit width in publication expectations.</summary>
    private const double ExpectedLocalWidth = 60;

    /// <summary>Stores the expected property trigger transitions.</summary>
    private static readonly object?[] PropertyChanges = [ExpectedOrdinaryWidth, ExpectedTriggeredWidth, ExpectedOrdinaryWidth];

    /// <summary>Stores the expected context replacement transitions.</summary>
    private static readonly object?[] ContextChanges = [ExpectedOrdinaryWidth, ExpectedTriggeredWidth, ExpectedOrdinaryWidth, ExpectedTriggeredWidth];

    /// <summary>Stores the expected named template target transitions.</summary>
    private static readonly object?[] TemplateChanges = [ExpectedOrdinaryWidth, ExpectedTriggeredWidth, ExpectedLocalWidth, ExpectedTriggeredWidth, ExpectedOrdinaryWidth];

    /// <summary>Property conditions publish immediately and restore ordinary setters.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PropertyTriggerPublishesAndRestoresValuesWithoutPolling()
    {
        const double OrdinaryWidth = 20;
        const double ActiveWidth = 40;
        const double ActiveHeight = 10;
        const double InactiveHeight = 12;
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Style = style };
        var changes = new List<object?>();
        using var subscription = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(changes.Add));
        element.Height = ActiveHeight;
        element.Height = InactiveHeight;
        await Assert.That(changes).IsEquivalentTo(PropertyChanges);
    }

    /// <summary>Explicit assignments override triggers until the local value is cleared.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TriggerPreservesLocalValueAndStyleReplacementDetachesConditions()
    {
        const double OrdinaryWidth = 20;
        const double ActiveWidth = 40;
        const double LocalWidth = 60;
        const double ActiveHeight = 10;
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Width = LocalWidth, Style = style, Height = ActiveHeight };
        var local = element.Width;
        element.ClearValue(FrameworkElement.WidthProperty);
        var triggered = element.Width;
        element.Style = null;
        element.Height = 0;
        var cleared = element.Width;
        await Assert.That(local).IsEqualTo(LocalWidth);
        await Assert.That(triggered).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(cleared)).IsTrue();
    }

    /// <summary>Binding conditions follow nested notifications and replaced data contexts.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DataTriggerFollowsNestedSourceAndContextChanges()
    {
        const double OrdinaryWidth = 20;
        const double ActiveWidth = 40;
        var source = new TriggerSource();
        var replacement = new TriggerSource();
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new DataTrigger { Binding = new Binding("Child.Active"), Value = "True" };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { DataContext = source, Style = style };
        var changes = new List<object?>();
        using var subscription = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(changes.Add));
        source.Child.Active = true;
        element.DataContext = replacement;
        source.Child.Active = false;
        replacement.Child.Active = true;
        var beforeDetach = changes.ToArray();
        element.Style = null;
        var detachedChangeCount = changes.Count;
        replacement.Child.Active = false;
        var detached = element.Width;
        await Assert.That(beforeDetach).IsEquivalentTo(ContextChanges);
        await Assert.That(changes.Count).IsEqualTo(detachedChangeCount);
        await Assert.That(double.IsNaN(detached)).IsTrue();
    }

    /// <summary>Multi triggers require every condition and derived triggers win.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MultiConditionsAndInheritedTriggerPrecedenceAreApplied()
    {
        const double ActiveHeight = 10;
        const double BaseWidth = 20;
        const double DerivedWidth = 40;
        var source = new TriggerSource();
        var inherited = new Style(typeof(FrameworkElement));
        var property = new MultiTrigger();
        property.Conditions.Add(new() { Property = FrameworkElement.HeightProperty, Value = ActiveHeight });
        property.Conditions.Add(new() { Property = FrameworkElement.HorizontalAlignmentProperty, Value = HorizontalAlignment.Stretch });
        property.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseWidth));
        inherited.Triggers.Add(property);
        var style = new Style(typeof(FrameworkElement), inherited);
        var data = new MultiDataTrigger();
        data.Conditions.Add(new() { Binding = new Binding("Child.Active"), Value = "True" });
        data.Conditions.Add(new() { Binding = new Binding("Child.Ready"), Value = true });
        data.Setters.Add(new Setter(FrameworkElement.WidthProperty, DerivedWidth));
        style.Triggers.Add(data);
        var element = new FrameworkElement { DataContext = source, Height = ActiveHeight, Style = style };
        var initial = element.Width;
        source.Child.Active = true;
        var partial = element.Width;
        source.Child.Ready = true;
        var complete = element.Width;
        source.Child.Ready = false;
        var restored = element.Width;
        await Assert.That(initial).IsEqualTo(BaseWidth);
        await Assert.That(partial).IsEqualTo(BaseWidth);
        await Assert.That(complete).IsEqualTo(DerivedWidth);
        await Assert.That(restored).IsEqualTo(BaseWidth);
    }

    /// <summary>Named template triggers override template attributes and preserve local values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TemplateTargetsUseIndependentPrecedenceAndDetachOnReplacement()
    {
        const double TemplateWidth = 20;
        const double TriggerWidth = 40;
        const double LocalWidth = 60;
        const double ActiveHeight = 10;
        var child = new FrameworkElement { Name = "part" };
        child.SetTemplateValue(FrameworkElement.WidthProperty, TemplateWidth);
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => child };
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth) { TargetName = "part" });
        template.Triggers.Add(trigger);
        var control = new Control { Template = template };
        var applied = control.ApplyTemplate();
        var initial = child.Width;
        var found = template.FindName("part", control);
        var changes = new List<object?>();
        using var subscription = child.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(changes.Add));
        control.Height = ActiveHeight;
        child.Width = LocalWidth;
        var local = child.Width;
        child.ClearValue(FrameworkElement.WidthProperty);
        var restored = child.Width;
        control.Template = null;
        var detached = child.Width;
        await Assert.That(applied).IsTrue();
        await Assert.That(initial).IsEqualTo(TemplateWidth);
        await Assert.That(found).IsSameReferenceAs(child);
        await Assert.That(local).IsEqualTo(LocalWidth);
        await Assert.That(restored).IsEqualTo(TriggerWidth);
        await Assert.That(detached).IsEqualTo(TemplateWidth);
        await Assert.That(changes).IsEquivalentTo(TemplateChanges);
    }

    /// <summary>Style triggers outrank control template triggers and inactive values restore.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlTemplateTriggersRestoreAndRespectStyleTriggerPrecedence()
    {
        const double ActiveHeight = 10;
        const double TemplateWidth = 40;
        const double StyleWidth = 60;
        var template = new ControlTemplate(typeof(Control)) { Factory = static _ => new FrameworkElement() };
        var templateTrigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        templateTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TemplateWidth));
        template.Triggers.Add(templateTrigger);
        var style = new Style(typeof(Control));
        var styleTrigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        styleTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyleWidth));
        style.Triggers.Add(styleTrigger);
        var control = new Control { Height = ActiveHeight, Template = template, Style = style };
        _ = control.ApplyTemplate();
        var styled = control.Width;
        control.Style = null;
        var templated = control.Width;
        control.Height = 0;
        var inactive = control.Width;
        await Assert.That(styled).IsEqualTo(StyleWidth);
        await Assert.That(templated).IsEqualTo(TemplateWidth);
        await Assert.That(double.IsNaN(inactive)).IsTrue();
    }

    /// <summary>Reparenting replaces implicit trigger subscriptions and restores new style values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReparentingReplacesImplicitStyleTriggers()
    {
        const double ActiveHeight = 10;
        const double TriggerWidth = 40;
        const double ReplacementWidth = 60;
        var triggered = new Style(typeof(FrameworkElement));
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth));
        triggered.Triggers.Add(trigger);
        var replacement = new Style(typeof(FrameworkElement));
        replacement.Setters.Add(new Setter(FrameworkElement.WidthProperty, ReplacementWidth));
        var first = new StackPanel();
        var second = new StackPanel();
        first.Resources[typeof(FrameworkElement)] = triggered;
        second.Resources[typeof(FrameworkElement)] = replacement;
        var element = new FrameworkElement { Height = ActiveHeight };
        _ = first.Children.Add(element);
        var initial = element.Width;
        _ = first.Children.Remove(element);
        _ = second.Children.Add(element);
        element.Height = 0;
        var final = element.Width;
        await Assert.That(initial).IsEqualTo(TriggerWidth);
        await Assert.That(final).IsEqualTo(ReplacementWidth);
    }

    /// <summary>Rejected styles cannot break subsequent unrelated resource changes.</summary>
    /// <param name="hasPreviousStyle">Whether a valid explicit style already exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedTriggerDoesNotPoisonResourceChanges(bool hasPreviousStyle)
    {
        const double OrdinaryWidth = 20;
        const double TriggerWidth = 40;
        const double PreviousWidth = 10;
        var element = new FrameworkElement();
        Style? previous = null;
        if (hasPreviousStyle)
        {
            previous = new(typeof(FrameworkElement));
            previous.Setters.Add(new Setter(FrameworkElement.WidthProperty, PreviousWidth));
            element.Style = previous;
        }

        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new Trigger { Property = FrameworkElement.WidthProperty, Value = OrdinaryWidth };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth));
        style.Triggers.Add(trigger);
        var rejected = false;
        try
        {
            element.Style = style;
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        var independent = new FrameworkElement();
        independent.Resources["independent"] = true;
        GC.KeepAlive(element);
        await Assert.That(rejected).IsTrue();
        await Assert.That(independent.Resources.Count).IsEqualTo(1);
        await Assert.That(element.Style).IsEqualTo(previous);
        await Assert.That(element.Width).IsEqualTo(hasPreviousStyle ? PreviousWidth : double.NaN);
    }

    /// <summary>Unstable trigger feedback is diagnosed instead of recursively overflowing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnstableTriggerFeedbackIsRejected()
    {
        const double OrdinaryWidth = 20;
        const double TriggerWidth = 40;
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new Trigger { Property = FrameworkElement.WidthProperty, Value = OrdinaryWidth };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerWidth));
        style.Triggers.Add(trigger);
        await Assert.That(() => new FrameworkElement { Style = style }).Throws<InvalidOperationException>();
    }

    /// <summary>Stores the nested trigger model.</summary>
    private sealed class TriggerSource
    {
        /// <summary>Gets the nested source.</summary>
        public TriggerChild Child { get; } = new();
    }

    /// <summary>Publishes changes to data trigger conditions.</summary>
    private sealed class TriggerChild : INotifyPropertyChanged
    {
        /// <summary>Notifies listeners of changed conditions.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether the source is active.</summary>
        public bool Active
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Active)));
            }
        }

        /// <summary>Gets or sets whether the source is ready.</summary>
        public bool Ready
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Ready)));
            }
        }
    }
}
