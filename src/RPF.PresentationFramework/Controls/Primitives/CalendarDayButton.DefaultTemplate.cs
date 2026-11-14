// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Defines compact day visuals independently of the ordinary push-button renderer.</summary>
public sealed partial class CalendarDayButton
{
    /// <summary>The font size used by the portable day theme.</summary>
    private const double DayFontSize = 10;

    /// <summary>The opacity of days outside the displayed month.</summary>
    private const double InactiveOpacity = 0.55;

    /// <summary>The selected and ordinary cell background name.</summary>
    private const string FacePart = "DayFace";

    /// <summary>The generated date content name.</summary>
    private const string ContentPart = "DayContent";

    /// <summary>The generated blackout marker name.</summary>
    private const string BlackoutPart = "BlackoutMark";

    /// <summary>The size of the font-independent blackout cross.</summary>
    private const double BlackoutSize = 8;

    /// <summary>Registers a deferred day template beneath application styles and local values.</summary>
    private static void RegisterDefaultPresentation() => DefaultControlStyle.Register(
        typeof(CalendarDayButton),
        Brushes.Black,
        Brushes.White,
        HorizontalAlignment.Center,
        VerticalAlignment.Center,
        CreateDefaultTemplate(),
        new([new(FontSizeProperty, DayFontSize)], true));

    /// <summary>Builds a border-free day cell with independent selected and blackout visuals.</summary>
    /// <returns>The shared immutable template definition.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        var face = new FrameworkElementFactory(typeof(Border), FacePart);
        face.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        face.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        face.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        root.AppendChild(face);
        var content = new FrameworkElementFactory(typeof(ContentPresenter), ContentPart);
        content.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentProperty));
        content.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentTemplateProperty));
        content.SetValue(HorizontalAlignmentProperty, new TemplateBindingExtension(HorizontalContentAlignmentProperty));
        content.SetValue(VerticalAlignmentProperty, new TemplateBindingExtension(VerticalContentAlignmentProperty));
        root.AppendChild(content);
        var blackout = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path), BlackoutPart);
        var cross = Geometry.Parse("M0,0 L8,8 M0,8 L8,0");
        cross.Freeze();
        blackout.SetValue(System.Windows.Shapes.Path.DataProperty, cross);
        blackout.SetValue(System.Windows.Shapes.Shape.StrokeProperty, Brushes.Gray);
        blackout.SetValue(WidthProperty, BlackoutSize);
        blackout.SetValue(HeightProperty, BlackoutSize);
        blackout.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        blackout.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        blackout.SetValue(IsHitTestVisibleProperty, false);
        root.AppendChild(blackout);
        var template = new ControlTemplate(typeof(CalendarDayButton)) { VisualTree = root };
        AddStateTriggers(template);
        return template;
    }

    /// <summary>Applies day state visuals entirely within the template value layer.</summary>
    /// <param name="template">The template receiving the state triggers.</param>
    private static void AddStateTriggers(ControlTemplate template)
    {
        var selected = new Trigger { Property = IsSelectedProperty, Value = true };
        selected.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.LightBlue, FacePart));
        template.Triggers.Add(selected);
        var inactive = new Trigger { Property = IsInactiveProperty, Value = true };
        inactive.Setters.Add(new Setter(OpacityProperty, InactiveOpacity, ContentPart));
        template.Triggers.Add(inactive);
        var available = new Trigger { Property = IsBlackedOutProperty, Value = false };
        available.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, BlackoutPart));
        template.Triggers.Add(available);
        var unavailable = new Trigger { Property = IsBlackedOutProperty, Value = true };
        unavailable.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible, BlackoutPart));
        unavailable.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.Gray, ContentPart));
        unavailable.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.WhiteSmoke, FacePart));
        template.Triggers.Add(unavailable);
    }
}
