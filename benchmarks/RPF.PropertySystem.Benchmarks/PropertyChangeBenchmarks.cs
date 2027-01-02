// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using BenchmarkDotNet.Attributes;

namespace RPF.PropertySystem.Benchmarks;

/// <summary>Measures dependency property changes through <see cref="DependencyObject.SetValue(DependencyProperty, object)"/> and its relatives.</summary>
public class PropertyChangeBenchmarks
{
    /// <summary>The number of times setup runs every operation before measuring.</summary>
    private const int WarmUpRounds = 2;

    /// <summary>The first of the two alternating values.</summary>
    private const double FirstValue = 0.25;

    /// <summary>The second of the two alternating values.</summary>
    private const double SecondValue = 0.75;

    /// <summary>The slider maximum, below the second slider value, so that the second value is coerced.</summary>
    private const double SliderMaximum = 10;

    /// <summary>A slider value inside the range.</summary>
    private const double InRangeSliderValue = 5;

    /// <summary>A slider value above the range.</summary>
    private const double AboveRangeSliderValue = 20;

    /// <summary>The pre-boxed first value.</summary>
    private readonly object _first = FirstValue;

    /// <summary>The pre-boxed second value.</summary>
    private readonly object _second = SecondValue;

    /// <summary>The pre-boxed slider value inside the range.</summary>
    private readonly object _inRange = InRangeSliderValue;

    /// <summary>The pre-boxed slider value above the range.</summary>
    private readonly object _aboveRange = AboveRangeSliderValue;

    /// <summary>The border whose opacity changes.</summary>
    private Border _border = null!;

    /// <summary>The parent with an inherited style setter equal to the local assignment.</summary>
    private StackPanel _styledParent = null!;

    /// <summary>The border that carries the callback property.</summary>
    private CallbackBorder _callbackOwner = null!;

    /// <summary>The border that is the source of a binding.</summary>
    private Border _bindingSource = null!;

    /// <summary>The border whose opacity is bound to the source.</summary>
    private Border _bindingTarget = null!;

    /// <summary>The slider whose value is coerced.</summary>
    private Slider _slider = null!;

    /// <summary>Which of the two values the next operation writes.</summary>
    private bool _flip;

    /// <summary>Creates the elements and warms every path up.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var style = new Style(typeof(StackPanel));
        style.Setters.Add(new Setter(FrameworkElement.DataContextProperty, _first));
        _styledParent = new StackPanel { Style = style };
        _ = _styledParent.Children.Add(new Border());
        ReplaceEqualStyleValue();

        _border = new();
        _callbackOwner = new();
        _bindingSource = new();
        _bindingTarget = new();
        _ = _bindingTarget.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity)) { Source = _bindingSource });
        _slider = new() { Maximum = SliderMaximum };
        for (var index = 0; index < WarmUpRounds; index++)
        {
            SetChangingValue();
            SetChangingValueWithCallback();
            SetBindingSource();
            SetAndClearValue();
            SetCurrentChangingValue();
            SetCoercedValue();
            SetUnchangedValue();
        }
    }

    /// <summary>Changes the opacity of a border.</summary>
    [Benchmark]
    public void SetChangingValue() => _border.SetValue(UIElement.OpacityProperty, Next(_first, _second));

    /// <summary>Changes a property whose metadata has a changed callback.</summary>
    [Benchmark]
    public void SetChangingValueWithCallback() => _callbackOwner.SetValue(CallbackBorder.CallbackProperty, Next(_first, _second));

    /// <summary>Changes the opacity of a border that is the source of a one-way binding.</summary>
    [Benchmark]
    public void SetBindingSource() => _bindingSource.SetValue(UIElement.OpacityProperty, Next(_first, _second));

    /// <summary>Sets the opacity of a border and clears it again.</summary>
    [Benchmark]
    public void SetAndClearValue()
    {
        _border.SetValue(UIElement.OpacityProperty, _first);
        _border.ClearValue(UIElement.OpacityProperty);
    }

    /// <summary>Changes the current opacity of a border.</summary>
    [Benchmark]
    public void SetCurrentChangingValue() => _border.SetCurrentValue(UIElement.OpacityProperty, Next(_first, _second));

    /// <summary>Changes a slider value that is coerced into the range every other time.</summary>
    [Benchmark]
    public void SetCoercedValue() => _slider.SetValue(System.Windows.Controls.Primitives.RangeBase.ValueProperty, Next(_inRange, _aboveRange));

    /// <summary>Writes the value the border already has.</summary>
    [Benchmark]
    public void SetUnchangedValue() => _border.SetValue(UIElement.OpacityProperty, _first);

    /// <summary>Replaces an inherited style setter with an equal local value and restores it.</summary>
    [Benchmark]
    public void ReplaceEqualStyleValue()
    {
        _styledParent.SetValue(FrameworkElement.DataContextProperty, _first);
        _styledParent.ClearValue(FrameworkElement.DataContextProperty);
    }

    /// <summary>Returns the two values in turn.</summary>
    /// <param name="first">The first value.</param>
    /// <param name="second">The second value.</param>
    /// <returns>The value of this operation.</returns>
    private object Next(object first, object second)
    {
        _flip = !_flip;
        return _flip ? first : second;
    }

    /// <summary>A border with a property whose metadata has a changed callback.</summary>
    private sealed class CallbackBorder : Border
    {
        /// <summary>The property with a changed callback.</summary>
        public static readonly DependencyProperty CallbackProperty = DependencyProperty.Register(
            "Callback",
            typeof(double),
            typeof(CallbackBorder),
            new(0.0, static (_, _) => CallbackCalls++));

        /// <summary>Gets the number of changed callback invocations.</summary>
        public static int CallbackCalls { get; private set; }
    }
}
