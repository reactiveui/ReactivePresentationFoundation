// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon group template size definition.</summary>
public class RibbonGroupTemplateSizeDefinition : RibbonGroupSizeDefinitionBase
{
    /// <summary>Identifies the content template dependency property.</summary>
    public static readonly DependencyProperty ContentTemplateProperty =
        DependencyProperty.Register(nameof(ContentTemplate), typeof(DataTemplate), typeof(RibbonGroupTemplateSizeDefinition));

    /// <summary>Gets or sets the content template.</summary>
    public DataTemplate ContentTemplate
    {
        get => (DataTemplate)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <summary>Performs the create instance core operation.</summary>
    /// <returns>The freezable.</returns>
    protected override Freezable CreateInstanceCore() => throw new NotSupportedException("RibbonGroupTemplateSizeDefinition.CreateInstanceCore is not implemented by RPF yet.");
}
