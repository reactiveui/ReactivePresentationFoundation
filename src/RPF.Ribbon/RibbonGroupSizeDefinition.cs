// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon group size definition.</summary>
[SuppressMessage("Design", "SST2305", Justification = "WPF declares these collection properties with public setters.")]
public class RibbonGroupSizeDefinition : RibbonGroupSizeDefinitionBase
{
    /// <summary>Identifies the control size definitions dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionsProperty =
        DependencyProperty.Register(nameof(ControlSizeDefinitions), typeof(RibbonControlSizeDefinitionCollection), typeof(RibbonGroupSizeDefinition));

    /// <summary>Gets or sets the control size definitions.</summary>
    public RibbonControlSizeDefinitionCollection ControlSizeDefinitions
    {
        get => (RibbonControlSizeDefinitionCollection)GetValue(ControlSizeDefinitionsProperty);
        set => SetValue(ControlSizeDefinitionsProperty, value);
    }

    /// <summary>Performs the create instance core operation.</summary>
    /// <returns>The freezable.</returns>
    protected override Freezable CreateInstanceCore() => throw new NotSupportedException("RibbonGroupSizeDefinition.CreateInstanceCore is not implemented by RPF yet.");
}
