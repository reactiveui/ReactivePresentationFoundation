// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroupSizeDefinition.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Describes one size of a ribbon group by the size of each of its controls.</summary>
[ContentProperty(nameof(ControlSizeDefinitions))]
[SuppressMessage("Design", "SST2305", Justification = "WPF declares these collection properties with public setters.")]
public class RibbonGroupSizeDefinition : RibbonGroupSizeDefinitionBase
{
    /// <summary>Identifies the <see cref="ControlSizeDefinitions"/> dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionsProperty = DependencyProperty.Register(
        nameof(ControlSizeDefinitions),
        typeof(RibbonControlSizeDefinitionCollection),
        typeof(RibbonGroupSizeDefinition),
        new FrameworkPropertyMetadata(null));

    /// <summary>Initializes a new instance of the <see cref="RibbonGroupSizeDefinition"/> class with an empty collection of control sizes.</summary>
    public RibbonGroupSizeDefinition() => ControlSizeDefinitions = [];

    /// <summary>Gets or sets the sizes of the controls of the group, one for each control in order.</summary>
    public RibbonControlSizeDefinitionCollection ControlSizeDefinitions
    {
        get => (RibbonControlSizeDefinitionCollection)GetValue(ControlSizeDefinitionsProperty);
        set => SetValue(ControlSizeDefinitionsProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RibbonGroupSizeDefinition();
}
