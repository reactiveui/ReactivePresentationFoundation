// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies range validation, preserved requested values, and routed notifications.</summary>
public sealed class RangeBaseTests
{
    /// <summary>The requested value restored after expansion.</summary>
    private const double RequestedValue = 8;

    /// <summary>The restrictive range maximum.</summary>
    private const double RestrictedMaximum = 5;

    /// <summary>The slider's initial maximum.</summary>
    private const double SliderMaximum = 10;

    /// <summary>The requested upper boundary below a new minimum.</summary>
    private const double RequestedMaximum = 3;

    /// <summary>The minimum that constrains the requested maximum.</summary>
    private const double RaisedMinimum = 6;

    /// <summary>The effective value used by validation tests.</summary>
    private const double InitialValue = 4;

    /// <summary>A requested value outside the initial range.</summary>
    private const double OutsideValue = 20;

    /// <summary>A second requested value outside the initial range.</summary>
    private const double FurtherOutsideValue = 30;

    /// <summary>A later value inside the range.</summary>
    private const double LaterValue = 2;

    /// <summary>The small change a slider takes from RangeBase, which WPF does not override.</summary>
    private const double RangeBaseSmallChange = 0.1;

    /// <summary>The expanded upper range boundary.</summary>
    private const double ExpandedMaximum = 25;

    /// <summary>The local value that hides a template assignment.</summary>
    private const double LocalValue = 7;

    /// <summary>Restores requested values when constraints are relaxed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstraintsPreserveRequestedValues()
    {
        var slider = new Slider { Value = RequestedValue };
        slider.Maximum = RestrictedMaximum;
        var constrainedValue = slider.Value;
        slider.Maximum = SliderMaximum;
        var restoredValue = slider.Value;
        slider.Maximum = RequestedMaximum;
        slider.Minimum = RaisedMinimum;
        var constrainedMaximum = slider.Maximum;
        slider.Minimum = 0;
        var restoredMaximum = slider.Maximum;
        await Assert.That(constrainedValue).IsEqualTo(RestrictedMaximum);
        await Assert.That(restoredValue).IsEqualTo(RequestedValue);
        await Assert.That(constrainedMaximum).IsEqualTo(RaisedMinimum);
        await Assert.That(restoredMaximum).IsEqualTo(RequestedMaximum);
    }

    /// <summary>Rejects invalid requests before the effective value changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidRequestsDoNotChangeValue()
    {
        var slider = new Slider { Value = InitialValue };
        await Assert.That(() => slider.SetValue(RangeBase.ValueProperty, double.NaN)).Throws<ArgumentException>();
        await Assert.That(() => slider.SetCurrentValue(RangeBase.MinimumProperty, double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => slider.SmallChange = -1).Throws<ArgumentException>();
        await Assert.That(slider.Value).IsEqualTo(InitialValue);
        await Assert.That(slider.Minimum).IsEqualTo(0);
        await Assert.That(slider.SmallChange).IsEqualTo(RangeBaseSmallChange);
    }

    /// <summary>Delivers exact typed event arguments for effective changes only.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EffectiveChangesRaiseTypedEventAndBubble()
    {
        var slider = new Slider();
        var root = new Grid();
        _ = root.Children.Add(slider);
        var notifications = new List<string>();
        RoutedPropertyChangedEventHandler<double> callback = (_, args) => notifications.Add($"{args.OldValue}:{args.NewValue}");
        slider.ValueChanged += callback;
        root.AddHandler(RangeBase.ValueChangedEvent, (_, _) => notifications.Add("parent"));
        slider.Value = OutsideValue;
        slider.Value = FurtherOutsideValue;
        slider.ValueChanged -= callback;
        slider.Value = LaterValue;
        await Assert.That(string.Join(",", notifications)).IsEqualTo("0:10,parent,parent");
    }

    /// <summary>Coerces precedence-layer requests without losing their values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateValueRestoresAfterRangeExpands()
    {
        var slider = new Slider();
        slider.SetTemplateValue(RangeBase.ValueProperty, OutsideValue);
        var constrained = slider.Value;
        slider.Maximum = ExpandedMaximum;
        var restored = slider.Value;
        slider.Value = LocalValue;
        slider.ClearValue(RangeBase.ValueProperty);
        var revealed = slider.Value;
        await Assert.That(constrained).IsEqualTo(SliderMaximum);
        await Assert.That(restored).IsEqualTo(OutsideValue);
        await Assert.That(revealed).IsEqualTo(OutsideValue);
    }

    /// <summary>Preserves constrained style requests beneath a local assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StyleValueRestoresAfterLocalValueIsCleared()
    {
        var style = new Style(typeof(Slider));
        style.Setters.Add(new Setter(RangeBase.ValueProperty, OutsideValue));
        var slider = new Slider { Style = style };
        var constrained = slider.Value;
        slider.Maximum = ExpandedMaximum;
        var expanded = slider.Value;
        slider.Value = RequestedMaximum;
        slider.ClearValue(RangeBase.ValueProperty);
        var revealed = slider.Value;
        await Assert.That(constrained).IsEqualTo(SliderMaximum);
        await Assert.That(expanded).IsEqualTo(OutsideValue);
        await Assert.That(revealed).IsEqualTo(OutsideValue);
    }

    /// <summary>A constrained source transfer restores its request when the target range expands.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingTransferPreservesRequestedValue()
    {
        var source = new ProgressBar { Value = OutsideValue };
        var target = new Slider();
        using var expression = target.SetBinding(RangeBase.ValueProperty, new Binding(nameof(ProgressBar.Value)) { Source = source });
        var constrained = target.Value;
        var originalSource = source.Value;
        target.Maximum = ExpandedMaximum;
        var restored = target.Value;
        await Assert.That(constrained).IsEqualTo(SliderMaximum);
        await Assert.That(originalSource).IsEqualTo(OutsideValue);
        await Assert.That(restored).IsEqualTo(OutsideValue);
    }
}
