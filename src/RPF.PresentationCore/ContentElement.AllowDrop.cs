// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides drag-and-drop target configuration for content elements.</summary>
public partial class ContentElement
{
    /// <summary>Identifies whether this element can be a drag-and-drop target.</summary>
#nullable disable annotations
    public static readonly DependencyProperty AllowDropProperty = UIElement.AllowDropProperty.AddOwner(
        typeof(ContentElement),
        new(false));
#nullable restore annotations

    /// <summary>Gets or sets whether this element can be a drag-and-drop target.</summary>
    public bool AllowDrop { get => (bool)GetValue(AllowDropProperty)!; set => SetValue(AllowDropProperty, value); }
}
