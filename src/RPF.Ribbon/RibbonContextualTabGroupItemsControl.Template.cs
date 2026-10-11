// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the contextual tab group items control, which WPF reads from its theme dictionary.</content>
public partial class RibbonContextualTabGroupItemsControl
{
    /// <summary>Creates the default style: a control whose template shows the group headers in a border with the background of the control.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var template = new ControlTemplate(typeof(RibbonContextualTabGroupItemsControl)) { Factory = CreateTemplateTree };
        var style = new Style(typeof(RibbonContextualTabGroupItemsControl));
        style.Setters.Add(new Setter(TemplateProperty, template));
        return style;
    }

    /// <summary>Builds the tree of the default template: the group headers in a border.</summary>
    /// <param name="owner">The control.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var border = new Border { Child = new ItemsPresenter() };
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        return border;
    }
}
