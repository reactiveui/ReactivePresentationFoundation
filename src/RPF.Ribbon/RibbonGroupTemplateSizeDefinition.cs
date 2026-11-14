// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonGroupTemplateSizeDefinition.cs.
using System.Windows.Markup;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Describes one size of a ribbon group that lays its content out with a template.</summary>
[ContentProperty(nameof(ContentTemplate))]
public class RibbonGroupTemplateSizeDefinition : RibbonGroupSizeDefinitionBase
{
    /// <summary>Identifies the <see cref="ContentTemplate"/> dependency property.</summary>
    public static readonly DependencyProperty ContentTemplateProperty =
        DependencyProperty.Register(nameof(ContentTemplate), typeof(DataTemplate), typeof(RibbonGroupTemplateSizeDefinition), new FrameworkPropertyMetadata(null));

    /// <summary>Gets or sets the template the group shows its content with at this size.</summary>
    public DataTemplate ContentTemplate
    {
        get => (DataTemplate)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new RibbonGroupTemplateSizeDefinition();
}
