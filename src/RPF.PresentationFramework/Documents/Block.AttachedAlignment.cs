// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines attached paragraph alignment access.</summary>
public abstract partial class Block
{
    /// <summary>Reads an element's effective paragraph alignment.</summary>
    /// <param name="element">The element whose alignment is read.</param>
    /// <returns>The effective alignment.</returns>
#nullable disable annotations
    public static TextAlignment GetTextAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (TextAlignment)element.GetValue(TextAlignmentProperty);
    }

    /// <summary>Writes an element's paragraph alignment.</summary>
    /// <param name="element">The element whose alignment is set.</param>
    /// <param name="value">The paragraph alignment.</param>
    public static void SetTextAlignment(DependencyObject element, TextAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextAlignmentProperty, value);
    }
#nullable restore annotations
}
