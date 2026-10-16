// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace ExplicitSourceOneWayFixture;

/// <summary>Canonical public calls shared physically by genuine WPF and actual SDK projects.</summary>
public static class Probe
{
    private const int Success = 31;
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "OneWayAdmissionValue", typeof(int), typeof(DependencyObject), new PropertyMetadata(0));

    /// <summary>Gets actual source subscription/getter counts for the separate diagnostic.</summary>
    public static CountingSource? LastSource { get; private set; }

    /// <summary>Exercises ordinary nonvisual live binding.</summary>
    public static int Ordinary() => Exercise(new DependencyObject(), BindingMode.OneWay);

    /// <summary>Exercises nonvisual content live binding.</summary>
    public static int Content() => Exercise(new FrameworkContentElement(), BindingMode.OneWay);

    /// <summary>Retains an ordinary explicit OneTime healthy control.</summary>
    public static int OneTimeOrdinary() => Exercise(new DependencyObject(), BindingMode.OneTime);

    /// <summary>Retains a content explicit OneTime healthy control.</summary>
    public static int OneTimeContent() => Exercise(new FrameworkContentElement(), BindingMode.OneTime);

    /// <summary>Retains the existing visual live binding healthy control.</summary>
    public static int VisualOneWay() => Exercise(new FrameworkElement(), BindingMode.OneWay);

    private static int Exercise(DependencyObject target, BindingMode mode)
    {
        var source = new CountingSource();
        LastSource = source;
        var binding = new Binding(nameof(CountingSource.Value)) { Source = source, Mode = mode };
        try
        {
            var expression = BindingOperations.SetBinding(target, ValueProperty, binding);
            Require(Equals(target.GetValue(ValueProperty), 7), "initial transfer");
            Require(ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, ValueProperty), expression), "actual owner query");
            if (target is not FrameworkElement)
            {
                Require(ReferenceEquals(target.ReadLocalValue(ValueProperty), expression), "actual nonvisual raw expression");
            }

            source.Value = 19;
            Require(Equals(target.GetValue(ValueProperty), mode == BindingMode.OneWay ? 19 : 7), "automatic mode semantics");
            expression.UpdateTarget();
            Require(Equals(target.GetValue(ValueProperty), 19), "explicit target refresh");
            target.SetCurrentValue(ValueProperty, 23);
            Require(Equals(target.GetValue(ValueProperty), 23), "current modifier");
            source.Value = 29;
            Require(Equals(target.GetValue(ValueProperty), mode == BindingMode.OneWay ? 29 : 23), "source update after current modifier");
            Require(source.SetterCalls == 2, "OneWay never writes source");
            BindingOperations.ClearBinding(target, ValueProperty);
            source.Value = 37;
            Require(Equals(target.GetValue(ValueProperty), 0), "clear and no late replay");
            Require(BindingOperations.GetBindingExpressionBase(target, ValueProperty) is null, "clear owner");
            return Success;
        }
        finally
        {
            BindingOperations.ClearBinding(target, ValueProperty);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

/// <summary>Real producer instrumentation; no target or binding references are retained by the source.</summary>
public sealed class CountingSource : INotifyPropertyChanged
{
    private PropertyChangedEventHandler? _changed;
    private int _value = 7;

    /// <summary>Gets actual add accessor executions.</summary>
    public int Adds { get; private set; }
    /// <summary>Gets actual remove accessor executions.</summary>
    public int Removes { get; private set; }
    /// <summary>Gets actual event delivery invocations.</summary>
    public int Delivered { get; private set; }
    /// <summary>Gets actual source getter calls.</summary>
    public int GetterCalls { get; private set; }
    /// <summary>Gets actual application setter calls.</summary>
    public int SetterCalls { get; private set; }
    /// <summary>Gets the actual invocation list size.</summary>
    public int Subscribers => _changed?.GetInvocationList().Length ?? 0;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { Adds++; _changed += value; }
        remove { Removes++; _changed -= value; }
    }

    /// <summary>Gets or sets the live source value.</summary>
    public int Value
    {
        get { GetterCalls++; return _value; }
        set
        {
            _value = value;
            SetterCalls++;
            var handlers = _changed;
            Delivered += handlers?.GetInvocationList().Length ?? 0;
            handlers?.Invoke(this, new(nameof(Value)));
        }
    }
}
