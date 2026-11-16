// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>The focus visual styles of the Aero2 theme dictionary: dotted rectangles drawn around an element with keyboard focus.</summary>
internal static class FocusVisualStyles
{
    /// <summary>The key of the focus visual of buttons, check boxes and radio buttons without content (FocusVisual in the theme sources).</summary>
    internal const string FocusVisualKey = "Ý";

    /// <summary>The key of the focus visual of check boxes and radio buttons with content (OptionMarkFocusVisual in the theme sources).</summary>
    internal const string OptionMarkFocusVisualKey = "î";

    /// <summary>The dashes of the focus rectangle.</summary>
    private const string FocusDashes = "1 2";

    /// <summary>The margin of the focus rectangle of a button.</summary>
    private const string FocusVisualMargin = "2";

    /// <summary>The margin of the focus rectangle of a check box or radio button, which leaves out the box.</summary>
    private const string OptionMarkFocusVisualMargin = "14,0,0,0";

    /// <summary>Gets the focus visual of buttons, check boxes and radio buttons without content.</summary>
    internal static Style FocusVisual { get; } = CreateFocusVisualStyle(FocusVisualMargin);

    /// <summary>Gets the focus visual of check boxes and radio buttons with content.</summary>
    internal static Style OptionMarkFocusVisual { get; } = CreateFocusVisualStyle(OptionMarkFocusVisualMargin);

    /// <summary>Adds the focus visual styles to the theme dictionary.</summary>
    /// <param name="dictionary">The theme dictionary.</param>
    internal static void AddTo(ResourceDictionary dictionary)
    {
        dictionary.Add(SystemParameters.FocusVisualStyleKey, CreateFocusVisualStyle(null));
        dictionary.Add(FocusVisualKey, FocusVisual);
        dictionary.Add(OptionMarkFocusVisualKey, OptionMarkFocusVisual);
    }

    /// <summary>Creates a focus visual style whose template is a dotted rectangle in the text color of the system.</summary>
    /// <param name="margin">The margin of the rectangle, in XAML notation, or null for none.</param>
    /// <returns>The style.</returns>
    private static Style CreateFocusVisualStyle(string? margin)
    {
        var rectangle = new FrameworkElementFactory(typeof(Rectangle));
        if (margin is not null)
        {
            rectangle.SetValue(FrameworkElement.MarginProperty, ThemeParts.ParseThickness(margin));
        }

        rectangle.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        rectangle.SetValue(Shape.StrokeProperty, ThemeParts.ControlTextBrush);
        rectangle.SetValue(Shape.StrokeThicknessProperty, 1.0);
        var dashes = DoubleCollection.Parse(FocusDashes);
        dashes.Freeze();
        rectangle.SetValue(Shape.StrokeDashArrayProperty, dashes);
        var template = new ControlTemplate { VisualTree = rectangle };
        template.Seal();
        var style = new Style();
        style.Setters.Add(new Setter(Control.TemplateProperty, template));

        // The style is shared by every thread, as one loaded from the theme dictionary is.
        style.Seal();
        return style;
    }
}
