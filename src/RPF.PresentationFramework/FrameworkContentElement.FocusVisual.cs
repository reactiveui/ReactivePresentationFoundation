// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Adds the shared WPF focus-visual property to nonvisual framework content.</summary>
[StyleTypedProperty(Property = nameof(FocusVisualStyle), StyleTargetType = typeof(Control))]
public partial class FrameworkContentElement
{
    /// <summary>Identifies the style used by a separate keyboard focus cue.</summary>
    public static readonly DependencyProperty FocusVisualStyleProperty = FrameworkElement.FocusVisualStyleProperty.AddOwner(typeof(FrameworkContentElement));

    /// <summary>Gets or sets the style used by a separate keyboard focus cue.</summary>
    public Style? FocusVisualStyle { get => GetValue(FocusVisualStyleProperty) as Style; set => SetValue(FocusVisualStyleProperty, value); }

    /// <summary>Resolves the explicit cue or the theme-wide system resource requested by the default marker.</summary>
    /// <returns>The style to apply to the cue, or null when cues are explicitly suppressed.</returns>
    internal Style? ResolveFocusVisualStyle()
    {
        var style = FocusVisualStyle;
        return ReferenceEquals(style, FrameworkElement.DefaultFocusVisualStyle)
            ? TryFindResource(SystemParameters.FocusVisualStyleKey) as Style
            : style;
    }
}
