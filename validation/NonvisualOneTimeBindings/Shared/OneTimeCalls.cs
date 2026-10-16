// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;

namespace ExplicitSourceBindingFixture;

/// <summary>Exercises actual local-expression ownership and explicit one-time refresh.</summary>
public static class OneTimeCalls
{
    /// <summary>The successful observer marker.</summary>
    private const int Success = 31;

    /// <summary>The local assignment used by both nonvisual owners.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "OneTimeAdmissionValue", typeof(int), typeof(DependencyObject), new PropertyMetadata(0));

    /// <summary>Exercises the ordinary nonvisual target.</summary>
    /// <returns>The successful marker after all public checks.</returns>
    public static int Ordinary() => Exercise(new DependencyObject()) ? Success : 0;

    /// <summary>Exercises the nonvisual content target.</summary>
    /// <returns>The successful marker after all public checks.</returns>
    public static int Content() => Exercise(new FrameworkContentElement()) ? Success : 0;

    /// <summary>Uses an actual expression, source notification, explicit refresh and canonical raw-local APIs.</summary>
    /// <param name="target">The receiving nonvisual object.</param>
    /// <returns>Whether all independent observations pass.</returns>
    private static bool Exercise(DependencyObject target)
    {
        var source = new Source();
        var binding = new Binding(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneTime };
        var expression = BindingOperations.SetBinding(target, ValueProperty, binding);
        var initial = Equals(target.GetValue(ValueProperty), 7) &&
            ReferenceEquals(expression.Target, target) && ReferenceEquals(expression.TargetProperty, ValueProperty) &&
            ReferenceEquals(expression, target.ReadLocalValue(ValueProperty)) &&
            ReferenceEquals(expression, BindingOperations.GetBindingExpressionBase(target, ValueProperty)) &&
            ReferenceEquals(binding, BindingOperations.GetBindingBase(target, ValueProperty));
        var local = target.GetLocalValueEnumerator();
        var entries = 0;
        while (local.MoveNext())
        {
            if (ReferenceEquals(local.Current.Property, ValueProperty) && ReferenceEquals(local.Current.Value, expression))
            {
                entries++;
            }
        }

        source.Value = 19;
        var ignored = Equals(target.GetValue(ValueProperty), 7);
        expression.UpdateTarget();
        var refreshed = Equals(target.GetValue(ValueProperty), 19) && ReferenceEquals(target.ReadLocalValue(ValueProperty), expression);
        target.SetCurrentValue(ValueProperty, 29);
        var overlay = Equals(target.GetValue(ValueProperty), 29) && ReferenceEquals(target.ReadLocalValue(ValueProperty), expression);
        BindingOperations.ClearBinding(target, ValueProperty);
        return initial && entries == 1 && ignored && refreshed && overlay &&
            BindingOperations.GetBindingExpressionBase(target, ValueProperty) is null &&
            ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue) && Equals(target.GetValue(ValueProperty), 0);
    }

    /// <summary>Emits real source notifications which OneTime must not automatically transfer.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the real observed integer.</summary>
        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = 7;
    }
}
