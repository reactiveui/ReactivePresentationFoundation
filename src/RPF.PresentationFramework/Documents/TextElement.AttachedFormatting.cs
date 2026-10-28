// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes attached formatting accessors for arbitrary dependency objects.</summary>
public abstract partial class TextElement
{
    /// <summary>Gets the attached font weight from the specified element.</summary>
    /// <param name="element">The element whose font weight is read.</param>
    /// <returns>The element's effective attached font weight.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
#nullable disable annotations
    public static FontWeight GetFontWeight(DependencyObject element)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontWeight)element.GetValue(FontWeightProperty)!;
    }

    /// <summary>Sets the attached font weight on the specified element.</summary>
    /// <param name="element">The element whose font weight is assigned.</param>
    /// <param name="value">The attached font weight.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
#nullable disable annotations
    public static void SetFontWeight(DependencyObject element, FontWeight value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontWeightProperty, value);
    }
}
