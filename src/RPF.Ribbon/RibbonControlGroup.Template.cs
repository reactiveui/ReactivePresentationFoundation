// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the group, which WPF reads from its theme dictionary.</content>
public partial class RibbonControlGroup
{
    /// <summary>The name of the border around the controls.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The radius of the corners of the border.</summary>
    private const double BorderCornerRadius = 2;

    /// <summary>The border of the group: every side but the right one, which the last control of the group draws.</summary>
    private static readonly Thickness MainBorderThickness = new(1, 1, 0, 1);

    /// <summary>Creates the default style: a centered group on the border brush of its ribbon, with the tooltip timing of the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonControlGroup));
        style.Setters.Add(new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        TemplateTree.AddToolTipTiming(style);
        var template = new ControlTemplate(typeof(RibbonControlGroup)) { Factory = CreateTemplateTree };
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey), MainBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), MainBorderName)));
        style.Setters.Add(new Setter(TemplateProperty, template));
        return style;
    }

    /// <summary>Builds the tree of the default template: the items inside a border.</summary>
    /// <param name="owner">The group.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var border = new Border { BorderThickness = MainBorderThickness, SnapsToDevicePixels = true, Child = new ItemsPresenter() };
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(BorderCornerRadius));
        _ = TemplateTree.Named(TemplateTree.CreateNames(border), MainBorderName, border);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        return border;
    }
}
