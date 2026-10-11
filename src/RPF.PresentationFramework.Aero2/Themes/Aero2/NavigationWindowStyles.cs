// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="NavigationWindow"/>: the navigation bar above the content, and a resize grip.</summary>
internal static class NavigationWindowStyles
{
    /// <summary>The name of the content presenter of the template.</summary>
    internal const string ContentPresenterName = "PART_NavWinCP";

    /// <summary>The name of the navigation bar of the template.</summary>
    internal const string NavigationBarName = "NavChrome";

    /// <summary>The key of the template of the navigation window (U+0176).</summary>
    internal const string TemplateKey = "Ŷ";

    /// <summary>The height of the navigation bar.</summary>
    private const double BarHeight = 30;

    /// <summary>The widths of the first three columns of the bar.</summary>
    private static readonly double[] ColumnWidths = [29, 26, 17];

    /// <summary>Adds the template and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var template = CreateTemplate(dictionary);
        dictionary.Add(TemplateKey, template);
        var style = new Style(typeof(NavigationWindow));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.WindowTextBrushKey)));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.WindowBrushKey)));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        dictionary.Add(typeof(NavigationWindow), style);
    }

    /// <summary>
    /// Creates the template of the navigation window: the navigation bar above the content in an adorner decorator, and a resize grip that shows while the window can
    /// be resized with it. The bar goes away with <see cref="NavigationWindow.ShowsNavigationUI"/>, and the menu of the bar is disabled without a journal.
    /// </summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and styles of the bar.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(ResourceDictionary dictionary)
    {
        var columns = new GridLength[ColumnWidths.Length + 1];
        for (var i = 0; i < ColumnWidths.Length; i++)
        {
            columns[i] = new(ColumnWidths[i]);
        }

        columns[^1] = new(1, GridUnitType.Star);
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter), ContentPresenterName);
        presenter.SetValue(UIElement.ClipToBoundsProperty, true);
        var decorator = new FrameworkElementFactory(typeof(AdornerDecorator));
        decorator.AppendChild(presenter);
        var grip = new FrameworkElementFactory(typeof(ResizeGrip), WindowStyles.ResizeGripName);
        grip.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        grip.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        grip.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grip.SetValue(Control.IsTabStopProperty, false);
        var client = new FrameworkElementFactory(typeof(Grid));
        client.AppendChild(decorator);
        client.AppendChild(grip);
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.AppendChild(NavigationStyles.CreateNavigationBar(dictionary, NavigationBarName, BarHeight, columns, false));
        dock.AppendChild(client);
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        border.AppendChild(dock);
        var template = new ControlTemplate(typeof(NavigationWindow)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            NavigationWindow.ShowsNavigationUIProperty,
            false,
            new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, NavigationBarName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Window.ResizeModeProperty, ResizeMode.CanResizeWithGrip), new(Window.WindowStateProperty, WindowState.Normal)],
            new Setter(UIElement.VisibilityProperty, Visibility.Visible, WindowStyles.ResizeGripName)));
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(NavigationWindow.CanGoForwardProperty, false), new(NavigationWindow.CanGoBackProperty, false)],
            new Setter(UIElement.IsEnabledProperty, false, NavigationStyles.NavMenuName)));
        return template;
    }
}
