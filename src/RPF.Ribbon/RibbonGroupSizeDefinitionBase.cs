// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon group size definition base.</summary>
[SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract without abstract members.")]
public abstract class RibbonGroupSizeDefinitionBase : Freezable
{
    /// <summary>Identifies the is collapsed dependency property.</summary>
    public static readonly DependencyProperty IsCollapsedProperty = DependencyProperty.Register(nameof(IsCollapsed), typeof(bool), typeof(RibbonGroupSizeDefinitionBase));

    /// <summary>Gets or sets a value indicating whether is collapsed applies.</summary>
    public bool IsCollapsed
    {
        get => (bool)GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }
}
