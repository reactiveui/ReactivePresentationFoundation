// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// The styles of the Aero2 theme dictionary for the plain content controls: <see cref="ContentControl"/>, <see cref="HeaderedContentControl"/>,
/// <see cref="Label"/> and <see cref="UserControl"/>.
/// </summary>
internal static class ContentStyles
{
    /// <summary>The padding of a label.</summary>
    private const double LabelPadding = 5;

    /// <summary>Adds the styles to the theme dictionary, with the keys of the dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(typeof(ContentControl), CreateContentControlStyle());
        dictionary.Add(typeof(HeaderedContentControl), CreateHeaderedContentControlStyle());
        dictionary.Add(typeof(Label), CreateLabelStyle());
        dictionary.Add(typeof(UserControl), CreateUserControlStyle());
    }

    /// <summary>Creates the style of a content control: a content presenter alone.</summary>
    /// <returns>The style.</returns>
    private static Style CreateContentControlStyle()
    {
        var style = new Style(typeof(ContentControl));
        var template = new ControlTemplate(typeof(ContentControl)) { VisualTree = new(typeof(ContentPresenter)) };
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the style of a headered content control: the header above the content, in a stack panel.</summary>
    /// <returns>The style.</returns>
    private static Style CreateHeaderedContentControlStyle()
    {
        var header = new FrameworkElementFactory(typeof(ContentPresenter));
        header.SetValue(ContentPresenter.ContentSourceProperty, nameof(HeaderedContentControl.Header));
        var panel = new FrameworkElementFactory(typeof(StackPanel));
        panel.AppendChild(header);
        panel.AppendChild(new(typeof(ContentPresenter)));
        var style = new Style(typeof(HeaderedContentControl));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(HeaderedContentControl)) { VisualTree = panel }));
        return style;
    }

    /// <summary>Creates the style of a label: its text in the text color of the system, in a transparent border with padding.</summary>
    /// <returns>The style.</returns>
    private static Style CreateLabelStyle()
    {
        var style = new Style(typeof(Label));
        style.Setters.Add(new Setter(Control.ForegroundProperty, ThemeParts.ControlTextBrush));
        style.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(LabelPadding)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        var border = ThemeParts.CreateContentBorder();
        var presenter = ThemeParts.CreateAlignedPresenter();
        presenter.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        border.AppendChild(presenter);
        var template = new ControlTemplate(typeof(Label)) { VisualTree = border };
        template.Triggers.Add(ThemeParts.CreateTrigger(
            UIElement.IsEnabledProperty,
            false,
            new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey))));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Creates the style of a user control: its content in a border with padding.</summary>
    /// <returns>The style.</returns>
    private static Style CreateUserControlStyle()
    {
        var border = ThemeParts.CreateContentBorder();
        border.AppendChild(ThemeParts.CreateAlignedPresenter());
        var style = new Style(typeof(UserControl));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(UserControl)) { VisualTree = border }));
        return style;
    }
}
