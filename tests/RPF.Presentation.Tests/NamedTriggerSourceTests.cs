// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies actual template instances observe their declared named trigger sources.</summary>
[NotInParallel]
public sealed class NamedTriggerSourceTests
{
    /// <summary>The named condition source.</summary>
    private const string PartName = "part";

    /// <summary>The active source height.</summary>
    private const double ActiveHeight = 10;

    /// <summary>The inactive template value.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The active trigger value.</summary>
    private const double ActiveWidth = 40;

    /// <summary>The replacement template value.</summary>
    private const double ReplacementWidth = 60;

    /// <summary>The binding source member name.</summary>
    private const string FlagPropertyName = "Flag";

    /// <summary>The expected missing template source message fragment.</summary>
    private const string TemplateSourceMessage = "Template source";

    /// <summary>The named trigger index after the two binding triggers.</summary>
    private const int NamedTriggerIndex = 2;

    /// <summary>The opacity used to activate callback observations.</summary>
    private const double CallbackOpacity = 0.5;

    /// <summary>Named conditions observe the child, ignore container changes, and restore setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedChildPublishesAndRestoresWithoutObservingContainer()
    {
        var child = new Border { Name = PartName };
        child.SetTemplateValue(FrameworkElement.WidthProperty, OrdinaryWidth);
        var template = CreateTemplate(child, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        var trigger = (Trigger)template.Triggers[0];
        ((Setter)trigger.Setters[0]).TargetName = PartName;
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        control.Height = ActiveHeight;
        var containerOnly = child.Width;
        child.Height = ActiveHeight;
        var active = child.Width;
        control.Height = 0;
        var retained = child.Width;
        child.Height = 0;
        await Assert.That(containerOnly).IsEqualTo(OrdinaryWidth);
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(retained).IsEqualTo(ActiveWidth);
        await Assert.That(child.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>A null source observes the container while unrelated child changes leave the trigger inactive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullSourceRetainsContainerCondition()
    {
        var child = new Border { Name = PartName };
        var control = new Control { Template = CreateTemplate(child, null, FrameworkElement.HeightProperty, ActiveHeight) };
        _ = control.ApplyTemplate();
        child.Height = ActiveHeight;
        var childOnly = control.Width;
        control.Height = ActiveHeight;
        var active = control.Width;
        control.Height = 0;
        await Assert.That(double.IsNaN(childOnly)).IsTrue();
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>Two source objects sharing one dependency property have independent observations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistinctChildrenSharingPropertyAreBothObserved()
    {
        var first = new Border { Name = PartName };
        var second = new Border { Name = "other" };
        var root = new StackPanel();
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        var template = CreateTemplate(root, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        var trigger = new Trigger { SourceName = "other", Property = FrameworkElement.HeightProperty, Value = ActiveHeight };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ReplacementWidth));
        template.Triggers.Add(trigger);
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        first.Height = ActiveHeight;
        var firstActive = control.Width;
        second.Height = ActiveHeight;
        var secondActive = control.Width;
        second.Height = 0;
        var firstRetained = control.Width;
        first.Height = 0;
        await Assert.That(firstActive).IsEqualTo(ActiveWidth);
        await Assert.That(secondActive).IsEqualTo(ReplacementWidth);
        await Assert.That(firstRetained).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>Named content sources retain their actual dependency object identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkContentElementCanSupplyNamedCondition()
    {
        var source = new FrameworkContentElement();
        var root = new Border();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        scope.RegisterName(PartName, source);
        var template = CreateTemplate(root, PartName, FrameworkContentElement.DataContextProperty, "active");
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        source.DataContext = "active";
        var active = control.Width;
        source.DataContext = null;
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>A registered plain object cannot masquerade as a dependency property condition source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedSourceRequiresActualDependencyObject()
    {
        var root = new Border();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        scope.RegisterName(PartName, new());
        var control = new Control { Template = CreateTemplate(root, PartName, FrameworkElement.HeightProperty, ActiveHeight) };
        var failure = Capture(() => control.ApplyTemplate());
        control.Template = null;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains(TemplateSourceMessage);
    }

    /// <summary>A resolved condition observes and reads the same object after name registrations change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceIdentityIsRetainedForEvaluatorLifetime()
    {
        var source = new Border();
        var replacement = new Border { Height = ActiveHeight };
        var root = new Border();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        scope.RegisterName(PartName, source);
        var control = new Control { Template = CreateTemplate(root, PartName, FrameworkElement.HeightProperty, ActiveHeight) };
        _ = control.ApplyTemplate();
        scope.UnregisterName(PartName);
        scope.RegisterName(PartName, replacement);
        source.Height = ActiveHeight;
        var active = control.Width;
        source.Height = 0;
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>Unknown and explicitly empty source names fail without using the container.</summary>
    /// <param name="name">The unavailable source name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing")]
    [Arguments("")]
    public async Task MissingNamedSourceFailsExplicitly(string name)
    {
        var control = new Control
        {
            Height = ActiveHeight,
            Template = CreateTemplate(new Border(), name, FrameworkElement.HeightProperty, ActiveHeight),
        };
        var failure = Capture(() => control.ApplyTemplate());
        control.Template = null;
        var later = Capture(() => control.Height = 0);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains(TemplateSourceMessage);
        await Assert.That(later).IsNull();
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>Ordinary style sealing rejects every explicit source name.</summary>
    /// <param name="name">The unsupported style source name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(PartName)]
    [Arguments("")]
    public async Task OrdinaryStylesRejectNamedSources(string name)
    {
        var style = new Style(typeof(Control));
        style.Triggers.Add(new Trigger { SourceName = name, Property = FrameworkElement.HeightProperty, Value = ActiveHeight });
        var failure = Capture(style.Seal);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains("Named trigger sources");
    }

    /// <summary>A replacement retires the old child's observation before a new instance activates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateReplacementDetachesOldNamedChild()
    {
        var first = new Border { Name = PartName, Height = ActiveHeight };
        var control = new Control { Template = CreateTemplate(first, PartName, FrameworkElement.HeightProperty, ActiveHeight) };
        _ = control.ApplyTemplate();
        var initial = control.Width;
        var second = new Border { Name = PartName };
        control.Template = CreateTemplate(second, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        _ = control.ApplyTemplate();
        first.Height = 0;
        first.Height = ActiveHeight;
        var retired = control.Width;
        second.Height = ActiveHeight;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(double.IsNaN(retired)).IsTrue();
        await Assert.That(control.Width).IsEqualTo(ActiveWidth);
        await Assert.That(first.TemplatedParent).IsNull();
    }

    /// <summary>A genuine property callback can replace a template during named trigger application.</summary>
    /// <param name="duringConstruction">Whether the first refresh has not yet returned to its owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReplacementDuringCallbackPreventsStaleSetters(bool duringConstruction)
    {
        var first = new Border { Name = PartName, Height = duringConstruction ? ActiveHeight : 0 };
        var second = new Border { Name = PartName, Height = ActiveHeight };
        var replacement = CreateTemplate(second, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        ((Setter)replacement.Triggers[0].Setters[0]).Value = ReplacementWidth;
        var template = CreateTemplate(first, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        template.Triggers[0].Setters.Insert(0, new Setter(UIElement.OpacityProperty, CallbackOpacity));
        var control = new CallbackControl { Template = template };
        if (!duringConstruction)
        {
            _ = control.ApplyTemplate();
        }

        control.Changed = () =>
        {
            control.Changed = null;
            control.Template = replacement;
            _ = control.ApplyTemplate();
        };
        if (duringConstruction)
        {
            _ = control.ApplyTemplate();
        }
        else
        {
            first.Height = ActiveHeight;
        }

        await Assert.That(control.Width).IsEqualTo(ReplacementWidth);
        await Assert.That(control.Template).IsSameReferenceAs(replacement);
        await Assert.That(first.TemplatedParent).IsNull();
        await Assert.That(second.TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>A real binding registration can replace the root before condition construction returns.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementDuringBindingRegistrationPreventsInitialStaleSetters()
    {
        var first = new Border { Name = PartName, Height = ActiveHeight };
        var second = new Border { Name = PartName, Height = ActiveHeight };
        var replacement = CreateTemplate(second, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        ((Setter)replacement.Triggers[0].Setters[0]).Value = ReplacementWidth;
        var source = new CountingSource();
        var template = CreateTemplate(first, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        template.Triggers.Insert(0, new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = source }, Value = true });
        var control = new Control { Template = template };
        source.Added = () =>
        {
            source.Added = null;
            control.Template = replacement;
            _ = control.ApplyTemplate();
        };
        var failure = Capture(() => control.ApplyTemplate());
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("actual event removal callback");
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(control.Width).IsEqualTo(ReplacementWidth);
        await Assert.That(first.TemplatedParent).IsNull();
        await Assert.That(second.TemplatedParent).IsSameReferenceAs(control);
    }

    /// <summary>An initial setter failure survives independent throwing unsubscriptions and value restoration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSetterFailureRetainsExactExceptionDespiteThrowingCleanup()
    {
        var first = new CountingSource();
        var second = new CountingSource();
        var child = new Border { Name = PartName, Height = ActiveHeight };
        var template = CreateTemplate(child, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        template.Triggers.Insert(0, new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = first }, Value = true });
        template.Triggers.Insert(1, new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = second }, Value = true });
        template.Triggers[NamedTriggerIndex].Setters.Insert(0, new Setter(UIElement.OpacityProperty, CallbackOpacity));
        var expected = new InvalidOperationException("original initial setter failure");
        var control = new CallbackControl { Template = template };
        control.Changed = () =>
        {
            control.Changed = null;
            throw expected;
        };
        var failure = Capture(() => control.ApplyTemplate());
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
        await Assert.That(control.Opacity).IsEqualTo(1);
        await Assert.That(double.IsNaN(control.Width)).IsTrue();
    }

    /// <summary>The first real event removal failure survives while every binding and named setter retires.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetirementRetainsFirstExactRemovalFailureAndClearsNamedValues()
    {
        var first = new CountingSource();
        var second = new CountingSource();
        var child = new Border { Name = PartName, Height = ActiveHeight };
        child.SetTemplateValue(FrameworkElement.WidthProperty, OrdinaryWidth);
        var template = CreateTemplate(child, PartName, FrameworkElement.HeightProperty, ActiveHeight);
        ((Setter)template.Triggers[0].Setters[0]).TargetName = PartName;
        template.Triggers.Insert(0, new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = first }, Value = true });
        template.Triggers.Insert(1, new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = second }, Value = true });
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        var active = child.Width;
        var failure = Capture(() => control.Template = null);
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(failure).IsSameReferenceAs(first.RemovalFailure);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
        await Assert.That(child.Width).IsEqualTo(OrdinaryWidth);
        await Assert.That(child.TemplatedParent).IsNull();
    }

    /// <summary>A missing named source releases earlier real subscriptions and preserves its original error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedResolutionFailureReleasesEarlierBindingsDespiteCleanupFailure()
    {
        var source = new CountingSource();
        var second = new CountingSource();
        var template = new ControlTemplate { Factory = static _ => new Border() };
        template.Triggers.Add(new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = source }, Value = true });
        template.Triggers.Add(new DataTrigger { Binding = new Binding(FlagPropertyName) { Source = second }, Value = true });
        template.Triggers.Add(new Trigger { SourceName = "missing", Property = FrameworkElement.HeightProperty, Value = ActiveHeight });
        var control = new Control { Template = template };
        var failure = Capture(() => control.ApplyTemplate());
        var remaining = source.Subscribers;
        control.Template = null;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).Contains(TemplateSourceMessage);
        await Assert.That(remaining).IsEqualTo(0);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
    }

    /// <summary>Creates an actual template whose named condition sets the control width.</summary>
    /// <param name="root">The real factory root.</param>
    /// <param name="name">The condition source name.</param>
    /// <param name="property">The source dependency property.</param>
    /// <param name="value">The matching value.</param>
    /// <returns>The executable template definition.</returns>
    private static ControlTemplate CreateTemplate(FrameworkElement root, string? name, DependencyProperty property, object value)
    {
        var template = new ControlTemplate(typeof(Control)) { Factory = _ => root };
        var trigger = new Trigger { SourceName = name, Property = property, Value = value };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        template.Triggers.Add(trigger);
        return template;
    }

    /// <summary>Captures failures from actual public template and style operations.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The original failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Transfers the template from an actual opacity property callback.</summary>
    private sealed class CallbackControl : Control
    {
        /// <summary>Gets or sets the one-shot replacement callback.</summary>
        public Action? Changed { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != UIElement.OpacityProperty)
            {
                return;
            }

            Changed?.Invoke();
        }
    }

    /// <summary>Counts real binding event subscriptions and throws only after actual removal.</summary>
    private sealed class CountingSource : INotifyPropertyChanged
    {
        /// <summary>Stores the actual subscribed callbacks.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                Subscribers++;
                Added?.Invoke();
            }
            remove
            {
                _handlers -= value;
                Subscribers--;
                throw RemovalFailure;
            }
        }

        /// <summary>Gets the exact failure from actual event removal.</summary>
        public Exception RemovalFailure { get; } = new InvalidOperationException("actual event removal callback");

        /// <summary>Gets or sets a callback from actual binding registration.</summary>
        public Action? Added { get; set; }

        /// <summary>Gets the actual event subscription count.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets the binding condition value.</summary>
        public bool Flag { get; } = true;
    }
}
