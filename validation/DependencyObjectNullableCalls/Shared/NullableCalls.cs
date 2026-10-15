// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace DependencyObjectNullableCalls;

/// <summary>Exercises the NullableCalls caller boundary.</summary>
public static class NullableCalls
{
    /// <summary>The shared writable integer property used with valid runtime arguments.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register("NullableCallerValue", typeof(int), typeof(DependencyObject), new(0));

    /// <summary>Checks real value calls using valid property identifiers on each target family.</summary>
    /// <returns>Whether the property values, local values and existing controls remain operational.</returns>
    public static bool Observe()
    {
        const int assigned = 17;
        var owner = new NumberOwner { Number = assigned };
        foreach (var target in (DependencyObject[])[new(), new FrameworkElement(), new FrameworkContentElement(), new SolidColorBrush(), new Button(), new TextBlock(), new Run()])
        {
            target.SetValue(ValueProperty, assigned);
            if (OnObject(target, ValueProperty) != assigned || (int)Local(target, ValueProperty) != assigned ||
                Descriptor(target).SystemType != target.GetType() || Sealed(target) || Locals(target).Count != 1)
            {
                return false;
            }

            target.ClearValue(ValueProperty);
            if (OnObject(target, ValueProperty) != 0 || !ReferenceEquals(Local(target, ValueProperty), DependencyProperty.UnsetValue))
            {
                return false;
            }
        }

        return owner.Number == assigned && owner.Query(NumberOwner.NumberProperty);
    }

    /// <summary>Exercises the Local caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static object Local(DependencyObject target, DependencyProperty? property) => target.ReadLocalValue(property);

    /// <summary>Exercises the OnObject caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnObject(DependencyObject target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnElement caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnElement(FrameworkElement target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnContent caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnContent(FrameworkContentElement target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnFreezable caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnFreezable(Freezable target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnText caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnText(TextElement target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnButton caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnButton(Button target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnTextBlock caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnTextBlock(TextBlock target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the OnRun caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <returns>The underlying API result.</returns>
    public static int OnRun(Run target, DependencyProperty? property) => (int)target.GetValue(property);

    /// <summary>Exercises the Forward caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <param name="key">The authorization key.</param>
    /// <param name="value">The assigned value.</param>
    public static void Forward(DependencyObject target, DependencyProperty? property, DependencyPropertyKey? key, object? value)
    {
        target.SetValue(property, value);
        target.SetValue(key, value);
        target.ClearValue(property);
        target.ClearValue(key);
        target.SetCurrentValue(property, value);
        target.CoerceValue(property);
    }

    /// <summary>Exercises the ForwardElement caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <param name="value">The assigned value.</param>
    public static void ForwardElement(FrameworkElement target, DependencyProperty? property, object? value)
    {
        target.SetValue(property, value);
        target.ClearValue(property);
    }

    /// <summary>Exercises the ForwardContent caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <param name="property">The forwarded property identifier.</param>
    /// <param name="value">The assigned value.</param>
    public static void ForwardContent(FrameworkContentElement target, DependencyProperty? property, object? value)
    {
        target.SetValue(property, value);
        target.ClearValue(property);
    }

    /// <summary>Exercises the LiteralNull caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <returns>The underlying API result.</returns>
    public static object LiteralNull(DependencyObject target) => target.GetValue(null);

    /// <summary>Exercises the Descriptor caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <returns>The underlying API result.</returns>
    public static DependencyObjectType Descriptor(DependencyObject target) => target.DependencyObjectType;

    /// <summary>Exercises the Sealed caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <returns>The underlying API result.</returns>
    public static bool Sealed(DependencyObject target) => target.IsSealed;

    /// <summary>Exercises the Locals caller boundary.</summary>
    /// <param name="target">The target instance.</param>
    /// <returns>The underlying API result.</returns>
    public static LocalValueEnumerator Locals(DependencyObject target) => target.GetLocalValueEnumerator();

    /// <summary>Exercises the NumberOwner caller boundary.</summary>
    public class NumberOwner : DependencyObject
    {
        /// <summary>The ordinary wrapper property identity.</summary>
        public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(nameof(Number), typeof(int), typeof(NumberOwner), new(0));

        /// <summary>Gets or sets the ordinary WPF integer wrapper.</summary>
        public int Number { get => (int)GetValue(NumberProperty); set => SetValue(NumberProperty, value); }

        /// <summary>Forwards the already compatible protected serialization query.</summary>
        /// <param name="property">The caller supplied property identity.</param>
        /// <returns>The underlying query result.</returns>
        public bool Query(DependencyProperty? property) => ShouldSerializeProperty(property);
    }
}
