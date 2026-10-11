// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Microsoft.Windows.Themes;

/// <summary>The style of the Aero2 theme dictionary for <see cref="Frame"/>: the content alone, or the content under the navigation bar.</summary>
internal static class FrameStyles
{
    /// <summary>The name of the content presenter of the template.</summary>
    internal const string ContentPresenterName = "PART_FrameCP";

    /// <summary>The key of the template that has the navigation bar (U+0138).</summary>
    internal const string NavigationTemplateKey = "ĸ";

    /// <summary>The height of the navigation bar.</summary>
    private const double BarHeight = 22;

    /// <summary>The width of the third column of the bar.</summary>
    private const double GapWidth = 16;

    /// <summary>Adds the template and the style to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        var navigation = CreateNavigationTemplate(dictionary);
        dictionary.Add(NavigationTemplateKey, navigation);
        dictionary.Add(typeof(Frame), CreateStyle(navigation));
    }

    /// <summary>Creates the border around the content presenter of the frame, with the padding as the space around the content.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateBorder()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        ThemeParts.TemplateBind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        ThemeParts.TemplateBind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        ThemeParts.TemplateBind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        ThemeParts.TemplateBind(border, Border.PaddingProperty, Control.PaddingProperty);
        return border;
    }

    /// <summary>Creates the template of a frame that shows its navigation bar: the bar above the content, with the menu of the bar disabled without a journal.</summary>
    /// <param name="dictionary">The theme dictionary, which holds the brushes and styles of the bar.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateNavigationTemplate(ResourceDictionary dictionary)
    {
        var dock = new FrameworkElementFactory(typeof(DockPanel));
        dock.AppendChild(NavigationStyles.CreateNavigationBar(
            dictionary,
            null,
            BarHeight,
            [GridLength.Auto, GridLength.Auto, new(GapWidth), new(1, GridUnitType.Star)],
            true));
        dock.AppendChild(new(typeof(ContentPresenter), ContentPresenterName));
        var border = CreateBorder();
        border.AppendChild(dock);
        var template = new ControlTemplate(typeof(Frame)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Frame.CanGoForwardProperty, false), new(Frame.CanGoBackProperty, false)],
            new Setter(UIElement.IsEnabledProperty, false, NavigationStyles.NavMenuName)));
        return template;
    }

    /// <summary>Creates the style of the frame: the content in a border, and the navigation template while the bar shows.</summary>
    /// <param name="navigation">The template that has the navigation bar.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(ControlTemplate navigation)
    {
        var style = new Style(typeof(Frame));
        var border = CreateBorder();
        border.AppendChild(new(typeof(ContentPresenter), ContentPresenterName));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Frame)) { VisualTree = border }));
        style.Triggers.Add(ThemeParts.CreateTrigger(Frame.NavigationUIVisibilityProperty, NavigationUIVisibility.Visible, new Setter(Control.TemplateProperty, navigation)));
        style.Triggers.Add(ThemeParts.CreateMultiTrigger(
            [new(Frame.JournalOwnershipProperty, JournalOwnership.OwnsJournal), new(Frame.NavigationUIVisibilityProperty, NavigationUIVisibility.Automatic)],
            new Setter(Control.TemplateProperty, navigation)));
        return style;
    }
}
