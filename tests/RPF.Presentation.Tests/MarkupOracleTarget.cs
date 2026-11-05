// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A markup target that counts property coercion.</summary>
public sealed class MarkupOracleTarget : FrameworkElement
{
    /// <summary>The target property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(MarkupOracleTarget), new(null, null, Coerce));

    /// <summary>Gets or sets the number of coercion callbacks.</summary>
    public static int Coercions { get; set; }

    /// <summary>Gets or sets whether the CLR wrapper rejects assignments.</summary>
    public static bool ThrowInSetter { get; set; }

    /// <summary>Gets or sets the target value.</summary>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set
        {
            if (ThrowInSetter)
            {
                throw new InvalidOperationException("wrapper failure");
            }

            SetValue(ValueProperty, value);
        }
    }

    /// <summary>Counts coercion and preserves the supplied value.</summary>
    /// <param name="owner">The target.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>The supplied value.</returns>
    private static object Coerce(DependencyObject owner, object value)
    {
        Coercions++;
        return value;
    }
}
