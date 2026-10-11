// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <content>Exposes inherited input-method hints on nonvisual content.</content>
public partial class FrameworkContentElement
{
    /// <summary>Identifies the inherited input scope.</summary>
    public static readonly DependencyProperty InputScopeProperty = InputMethod.InputScopeProperty.AddOwner(
        typeof(FrameworkContentElement),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Gets or sets the suggested input scope inherited from the logical parent.</summary>
    public InputScope InputScope
    {
        get => (InputScope)GetValue(InputScopeProperty);
        set => SetValue(InputScopeProperty, value);
    }
}
