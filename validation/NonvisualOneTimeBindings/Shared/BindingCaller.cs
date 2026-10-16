// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Animation;

namespace ExplicitSourceBindingFixture;

/// <summary>Exercises genuine explicit-source binding calls on four non-FrameworkElement target kinds.</summary>
public static class BindingCaller
{
    /// <summary>The metadata default.</summary>
    private const double DefaultValue = 0;

    /// <summary>The first source value.</summary>
    private const double InitialValue = 11;

    /// <summary>The later source value.</summary>
    private const double LaterValue = 23;

    /// <summary>The writable property inherited by every probe target.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "ExplicitSourceProbeValue",
        typeof(double),
        typeof(DependencyObject),
        new(DefaultValue));

    /// <summary>Exercises an ordinary dependency-object target.</summary>
    /// <returns>Whether expression identity, updates and clearing remain coherent.</returns>
    public static bool Ordinary() => Exercise(new OrdinaryTarget(), BindingMode.OneWay);

    /// <summary>Exercises a nonvisual framework content target.</summary>
    /// <returns>Whether expression identity, updates and clearing remain coherent.</returns>
    public static bool Content() => Exercise(new FrameworkContentElement(), BindingMode.OneWay);

    /// <summary>Exercises an ordinary mutable Freezable target.</summary>
    /// <returns>Whether expression identity, updates and clearing remain coherent.</returns>
    public static bool Freezable() => Exercise(new FreezableTarget(), BindingMode.OneWay);

    /// <summary>Exercises an ordinary mutable Animatable target without an animation.</summary>
    /// <returns>Whether expression identity, updates and clearing remain coherent.</returns>
    public static bool Animatable() => Exercise(new AnimatableTarget(), BindingMode.OneWay);

    /// <summary>Exercises a fixed-source one-time binding.</summary>
    /// <returns>Whether later source notifications leave the initial value intact.</returns>
    public static bool OneTime() => Exercise(new OrdinaryTarget(), BindingMode.OneTime);

    /// <summary>Observes real binding state through canonical WPF APIs.</summary>
    /// <param name="target">The receiving target.</param>
    /// <param name="mode">The supported source transfer mode.</param>
    /// <returns>The actual target coherence.</returns>
    private static bool Exercise(DependencyObject target, BindingMode mode)
    {
        var source = new Source();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(Source.Number))
        {
            Source = source,
            Mode = mode,
        });
        var initial = Equals(target.GetValue(ValueProperty), InitialValue) &&
            ReferenceEquals(target.ReadLocalValue(ValueProperty), expression) &&
            ReferenceEquals(BindingOperations.GetBindingExpressionBase(target, ValueProperty), expression);
        source.Number = LaterValue;
        var updated = Equals(target.GetValue(ValueProperty), mode == BindingMode.OneTime ? InitialValue : LaterValue);
        BindingOperations.ClearBinding(target, ValueProperty);
        return initial && updated && BindingOperations.GetBindingExpressionBase(target, ValueProperty) is null &&
            ReferenceEquals(target.ReadLocalValue(ValueProperty), DependencyProperty.UnsetValue) &&
            Equals(target.GetValue(ValueProperty), DefaultValue);
    }

    /// <summary>A real explicit source with ordinary change notifications.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the observable source value.</summary>
        public double Number
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Number)));
            }
        } = InitialValue;
    }

    /// <summary>A concrete ordinary dependency object.</summary>
    private sealed class OrdinaryTarget : DependencyObject;

    /// <summary>A concrete Freezable preserving the normal clone factory contract.</summary>
    private sealed class FreezableTarget : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezableTarget();
    }

    /// <summary>A concrete Animatable preserving the normal clone factory contract.</summary>
    private sealed class AnimatableTarget : Animatable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new AnimatableTarget();
    }
}
