// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the tab header items control, which WPF reads from its theme dictionary.</content>
public partial class RibbonTabHeaderItemsControl
{
    /// <summary>The name of the border around the scroll viewer.</summary>
    private const string MainBorderName = "MainBorder";

    /// <summary>The name of the scroll viewer around the headers.</summary>
    private const string ScrollViewerName = "ScrollViewer";

    /// <summary>The name of the presenter of the headers.</summary>
    private const string ItemsPresenterName = "ItemsPresenter";

    /// <summary>Creates the default style: a transparent control whose template scrolls the headers.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var template = new ControlTemplate(typeof(RibbonTabHeaderItemsControl)) { Factory = CreateTemplateTree };
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(new Setter(Border.BackgroundProperty, Brushes.Transparent, MainBorderName)));
        var style = new Style(typeof(RibbonTabHeaderItemsControl));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(TemplateProperty, template));
        return style;
    }

    /// <summary>Builds the tree of the default template: the headers in a scroll viewer inside a border.</summary>
    /// <param name="owner">The control.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var mainBorder = new Border();
        var names = TemplateTree.CreateNames(mainBorder);
        _ = TemplateTree.Named(names, MainBorderName, mainBorder);
        TemplateTree.Bind(mainBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        var scrollViewer = TemplateTree.Named(names, ScrollViewerName, new ScrollViewer());
        scrollViewer.SetTemplateValue(StyleProperty, RibbonScrollViewerStyle.Style);
        scrollViewer.Content = TemplateTree.Named(names, ItemsPresenterName, new ItemsPresenter());
        mainBorder.Child = scrollViewer;
        return mainBorder;
    }
}
