// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Sdk.Tests;

/// <summary>Provides a real application-owned ToolTip property independent of the framework attached property.</summary>
public sealed class BindingToolTipOwner : Button
{
    /// <summary>Identifies this application-owned property.</summary>
    public static new readonly DependencyProperty ToolTipProperty = DependencyProperty.Register(
        nameof(ToolTip),
        typeof(object),
        typeof(BindingToolTipOwner),
        new(defaultValue: null));

    /// <summary>Gets or sets the application-owned explanatory content.</summary>
    public new object? ToolTip
    {
        get => GetValue(ToolTipProperty);
        set => SetValue(ToolTipProperty, value);
    }
}
