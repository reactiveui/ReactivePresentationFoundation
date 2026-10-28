// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines inherited automatic hyphenation preferences for flow content.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the automatic hyphenation preference.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsHyphenationEnabledProperty = DependencyProperty.RegisterAttached(
        nameof(IsHyphenationEnabled),
        typeof(bool),
        typeof(Block),
        new FrameworkPropertyMetadata(
            false,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));
#nullable restore annotations

    /// <summary>Gets or sets whether automatic hyphenation is enabled.</summary>
    public bool IsHyphenationEnabled { get => (bool)GetValue(IsHyphenationEnabledProperty)!; set => SetValue(IsHyphenationEnabledProperty, value); }

    /// <summary>Reads an element's automatic hyphenation preference.</summary>
    /// <param name="element">The element whose preference is read.</param>
    /// <returns>Whether automatic hyphenation is enabled.</returns>
#nullable disable annotations
    public static bool GetIsHyphenationEnabled(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsHyphenationEnabledProperty);
    }

    /// <summary>Writes an element's automatic hyphenation preference.</summary>
    /// <param name="element">The element whose preference is set.</param>
    /// <param name="value">Whether automatic hyphenation is enabled.</param>
    public static void SetIsHyphenationEnabled(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsHyphenationEnabledProperty, value);
    }
#nullable restore annotations
}
