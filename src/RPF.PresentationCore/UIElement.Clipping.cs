// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides bounds clipping for presentation elements.</summary>
public partial class UIElement
{
    /// <summary>Identifies whether content is clipped to the element's render size.</summary>
    public static readonly DependencyProperty ClipToBoundsProperty = DependencyProperty.Register(
        nameof(ClipToBounds),
        typeof(bool),
        typeof(UIElement),
        new(false, static (owner, _) => ((UIElement)owner).InvalidateArrange()));

    /// <summary>Gets or sets whether content is clipped to the element's render size.</summary>
    public bool ClipToBounds
    {
        get => (bool)GetValue(ClipToBoundsProperty)!;
        set => SetValue(ClipToBoundsProperty, value);
    }
}
