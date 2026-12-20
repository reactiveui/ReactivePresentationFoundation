// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises real setup failures, callback retirement and transferred template ownership.</summary>
[NotInParallel]
public sealed class TemplateOwnershipFailureCleanupTests
{
    /// <summary>The original trigger contribution.</summary>
    private const double OriginalOpacity = 0.5;

    /// <summary>The replacement trigger contribution.</summary>
    private const double ReplacementOpacity = 0.75;

    /// <summary>The original owner font.</summary>
    private const double OriginalFont = 30;

    /// <summary>The replacement owner font.</summary>
    private const double ReplacementFont = 40;

    /// <summary>The bounded header layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The actual named template part.</summary>
    private const string PartName = "ActualPart";

    /// <summary>A failed initial trigger evaluation releases its condition before the template retires.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedTriggerSetupDoesNotRemainSubscribed()
    {
        var control = new Control();
        var root = new Border();
        var template = new ControlTemplate { Factory = _ => root };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, OriginalOpacity) { TargetName = "MissingPart" });
        template.Triggers.Add(trigger);
        control.Template = template;
        var original = Capture(() => control.ApplyTemplate());
        control.Template = null;
        var later = Capture(() =>
        {
            control.IsEnabled = false;
            control.IsEnabled = true;
        });
        await Assert.That(original).IsTypeOf<InvalidOperationException>();
        await Assert.That(later).IsNull();
        await Assert.That(control.VisualChildren.Count).IsEqualTo(0);
        await Assert.That(root.TemplatedParent).IsNull();
    }

    /// <summary>A real font callback transfers a presenter before the old owner can copy foreground or content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PresenterTransferStopsOldAppearanceAndContent()
    {
        var red = new SolidColorBrush(Colors.Red);
        var blue = new SolidColorBrush(Colors.Blue);
        var first = new ContentControl { FontSize = OriginalFont, Foreground = red, Content = "old" };
        var second = new ContentControl { FontSize = ReplacementFont, Foreground = blue, Content = "new" };
        var presenter = new TransferPresenter();
        presenter.FontCallback = () =>
        {
            first.Template = null;
            second.Template = new() { Factory = _ => presenter };
            _ = second.ApplyTemplate();
        };
        first.Template = new() { Factory = _ => presenter };
        var failure = Capture(() => first.ApplyTemplate());
        await Assert.That(failure).IsNull();
        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(second);
        await Assert.That(presenter.VisualParent).IsSameReferenceAs(second);
        await Assert.That(presenter.Content).IsEqualTo("new");
        await Assert.That(presenter.GetValue(Control.FontSizeProperty)).IsEqualTo(ReplacementFont);
        await Assert.That(presenter.GetValue(Control.ForegroundProperty)).IsSameReferenceAs(blue);
    }

    /// <summary>A throwing actual header detach callback cannot leave the old item host next to an explicit root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingHeaderDetachStillRetiresBothDefaultHosts()
    {
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, DataContext = new(), Header = new Border() };
        _ = control.Items.Add(new Border());
        control.Measure(new(LayoutExtent, LayoutExtent));
        var items = control.VisualChildren[0];
        var header = (FrameworkElement)control.VisualChildren[1];
        var expected = new InvalidOperationException("original header detach callback");
        header.DataContextChanged += (_, _) =>
        {
            if (header.VisualParent is not null)
            {
                return;
            }

            throw expected;
        };
        var replacement = new Border();
        var failure = Capture(() => control.Template = new() { Factory = _ => replacement });
        var applied = control.ApplyTemplate();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(applied).IsTrue();
        await Assert.That(control.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(items.VisualParent).IsNull();
        await Assert.That(replacement.VisualParent).IsSameReferenceAs(control);
    }

    /// <summary>A real binding subscription callback invalidates a later condition after validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PartialConditionConstructionReleasesEarlierBinding()
    {
        var source = new CountingSource();
        var second = new Condition { Binding = new Binding("Flag") { Source = new CountingSource() }, Value = true };
        source.Added = () =>
        {
            source.Added = null;
            second.Binding = null;
        };
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new() { Binding = new Binding("Flag") { Source = source }, Value = true });
        trigger.Conditions.Add(second);
        var control = new Control();
        var template = new ControlTemplate { Factory = static _ => new Border() };
        template.Triggers.Add(trigger);
        control.Template = template;
        var original = Capture(() => control.ApplyTemplate());
        var remaining = source.Subscribers;
        control.Template = null;
        var later = Capture(source.Raise);
        await Assert.That(original).IsTypeOf<InvalidOperationException>();
        await Assert.That(remaining).IsEqualTo(0);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(later).IsNull();
    }

    /// <summary>A failure while restoring one property does not skip another mandatory release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingRestorationStillClearsEveryContribution()
    {
        var control = new CallbackControl { Template = CreateTemplate(new SolidColorBrush(Colors.Red), OriginalOpacity, new Border()) };
        _ = control.ApplyTemplate();
        var expected = new InvalidOperationException("original trigger restoration callback");
        control.Changed = property =>
        {
            if (property != UIElement.OpacityProperty && property != Control.BackgroundProperty)
            {
                return;
            }

            control.Changed = null;
            throw expected;
        };
        var failure = Capture(() => control.Template = null);
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(control.Opacity).IsEqualTo(1);
        await Assert.That(control.Background).IsNull();
    }

    /// <summary>Old cleanup preserves contributions installed by a nested actual replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RestorationKeepsNewEvaluatorContributions()
    {
        var blue = new SolidColorBrush(Colors.Blue);
        var control = new CallbackControl { Template = CreateTemplate(new SolidColorBrush(Colors.Red), OriginalOpacity, new Border()) };
        var root = new Border();
        var replacement = CreateTemplate(blue, ReplacementOpacity, root);
        _ = control.ApplyTemplate();
        control.Changed = property =>
        {
            if (property != UIElement.OpacityProperty)
            {
                return;
            }

            control.Changed = null;
            control.Template = replacement;
            _ = control.ApplyTemplate();
        };
        var failure = Capture(() => control.Template = null);
        await Assert.That(failure).IsNull();
        await Assert.That(control.Template).IsSameReferenceAs(replacement);
        await Assert.That(root.VisualParent).IsSameReferenceAs(control);
        await Assert.That(control.Opacity).IsEqualTo(ReplacementOpacity);
        await Assert.That(control.Background).IsSameReferenceAs(blue);
    }

    /// <summary>The same element/property retains independent owner and parent-template contributions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentAndOwnerTriggerLayersRetireIndependently()
    {
        var child = new Control { Name = PartName, Template = CreateTemplate(new SolidColorBrush(Colors.Blue), ReplacementOpacity, new Border()) };
        var parent = new Control();
        var template = new ControlTemplate { Factory = _ => child };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, OriginalOpacity) { TargetName = PartName });
        template.Triggers.Add(trigger);
        parent.Template = template;
        _ = parent.ApplyTemplate();
        _ = child.ApplyTemplate();
        var initial = child.Opacity;
        parent.Template = null;
        var retained = child.Opacity;
        child.Template = null;
        await Assert.That(initial).IsEqualTo(OriginalOpacity);
        await Assert.That(retained).IsEqualTo(ReplacementOpacity);
        await Assert.That(child.Opacity).IsEqualTo(1);
    }

    /// <summary>A genuine producer can deliver a notification already captured before the evaluator detached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapturedLateNotificationCannotReviveRetiredEvaluator()
    {
        var source = new CountingSource();
        var control = new Control();
        var template = new ControlTemplate { Factory = static _ => new Border() };
        var trigger = new DataTrigger { Binding = new Binding("Flag") { Source = source }, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, OriginalOpacity));
        template.Triggers.Add(trigger);
        control.Template = template;
        _ = control.ApplyTemplate();
        var blue = new SolidColorBrush(Colors.Blue);
        var root = new Border();
        var replacement = CreateTemplate(blue, ReplacementOpacity, root);
        source.BeforeCapturedDelivery = () =>
        {
            source.BeforeCapturedDelivery = null;
            control.Template = replacement;
            _ = control.ApplyTemplate();
        };
        var failure = Capture(source.Raise);
        await Assert.That(failure).IsNull();
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(root.VisualParent).IsSameReferenceAs(control);
        await Assert.That(control.Opacity).IsEqualTo(ReplacementOpacity);
        await Assert.That(control.Background).IsSameReferenceAs(blue);
    }

    /// <summary>Creates supported actual owner trigger values in insertion order.</summary>
    /// <param name="brush">The background contribution.</param>
    /// <param name="opacity">The opacity contribution.</param>
    /// <param name="root">The actual factory root.</param>
    /// <returns>The concrete control template.</returns>
    private static ControlTemplate CreateTemplate(Brush brush, double opacity, FrameworkElement root)
    {
        var template = new ControlTemplate { Factory = _ => root };
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, opacity));
        trigger.Setters.Add(new Setter(Control.BackgroundProperty, brush));
        template.Triggers.Add(trigger);
        return template;
    }

    /// <summary>Captures only actual public property, callback or template failures.</summary>
    /// <param name="action">The real operation.</param>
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

    /// <summary>Transfers ownership from one genuine font property callback.</summary>
    private sealed class TransferPresenter : ContentPresenter
    {
        /// <summary>Gets or sets the one-shot transfer callback.</summary>
        public Action? FontCallback { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != Control.FontSizeProperty || FontCallback is not { } callback)
            {
                return;
            }

            FontCallback = null;
            callback();
        }
    }

    /// <summary>Runs actual owner callbacks while trigger contributions are restored.</summary>
    private sealed class CallbackControl : Control
    {
        /// <summary>Gets or sets the real property callback.</summary>
        public Action<DependencyProperty>? Changed { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            Changed?.Invoke(e.Property);
        }
    }

    /// <summary>Counts real CLR event subscriptions and can deliver a captured notification.</summary>
    private sealed class CountingSource : INotifyPropertyChanged
    {
        /// <summary>Stores actual subscribed handlers.</summary>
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
            }
        }

        /// <summary>Gets or sets the callback during a real event subscription.</summary>
        public Action? Added { get; set; }

        /// <summary>Gets or sets the callback after capturing the actual producer notification.</summary>
        public Action? BeforeCapturedDelivery { get; set; }

        /// <summary>Gets the number of actual attached event handlers.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets the real data condition value.</summary>
        public bool Flag { get; } = true;

        /// <summary>Delivers the event list genuinely captured before a callback retires its observer.</summary>
        public void Raise()
        {
            var handlers = _handlers;
            BeforeCapturedDelivery?.Invoke();
            handlers?.Invoke(this, new(nameof(Flag)));
        }
    }
}
