// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace DependencyObjectNonvirtualFixture;

/// <summary>Calls the canonical dependency-property surface through the declared base type.</summary>
public class Caller : DependencyObject
{
    /// <summary>Reads through the named canonical parameter.</summary>
    /// <param name="target">The actual target instance.</param>
    /// <param name="property">The property identity.</param>
    /// <returns>The effective value.</returns>
    public static object? Read(DependencyObject target, DependencyProperty property) => target.GetValue(dp: property);

    /// <summary>Writes through both existing property and authorized-key surfaces.</summary>
    /// <param name="target">The actual target instance.</param>
    /// <param name="property">The writable property identity.</param>
    /// <param name="key">The read-only authorization key.</param>
    /// <param name="value">The requested value.</param>
    public static void Write(DependencyObject target, DependencyProperty property, DependencyPropertyKey key, object? value)
    {
        target.SetValue(dp: property, value: value);
        target.SetValue(key: key, value: value);
        target.SetCurrentValue(dp: property, value: value);
        target.ClearValue(dp: property);
        target.ClearValue(key: key);
    }

    /// <summary>Calls the inherited implementation from an ordinary WPF subclass.</summary>
    /// <param name="property">The actual property identity.</param>
    /// <returns>The effective value from the base implementation.</returns>
    public object? ReadInherited(DependencyProperty property) => GetValue(dp: property);
}
