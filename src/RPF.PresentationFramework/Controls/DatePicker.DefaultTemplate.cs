// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Composes the portable editor, calendar button and popup through ordinary template parts.</summary>
public partial class DatePicker
{
    /// <summary>The compact calendar button's theme width.</summary>
    private const double CalendarButtonWidth = 20;

    /// <summary>The theme inset between the picker border and its parts.</summary>
    private const double DefaultPickerPadding = 2;

    /// <summary>Registers a deferred portable template without assigning a local template value.</summary>
    static DatePicker()
    {
        LanguageProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(OnLanguageChanged));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Grid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ColumnDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DatePickerTextBox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBlock));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Popup));
        DefaultControlStyle.Register(
            typeof(DatePicker),
            Brushes.Black,
            Brushes.Transparent,
            template: CreateDefaultTemplate(),
            options: new(
            [
                new(BorderBrushProperty, Brushes.Gray),
                new(BorderThicknessProperty, new Thickness(1)),
                new(PaddingProperty, new Thickness(DefaultPickerPadding)),
                new(SelectedDateFormatProperty, DatePickerFormat.Short),
                new(IsTodayHighlightedProperty, true),
            ],
            DeferValuesUntilInitialized: true));
    }

    /// <summary>Creates a shared definition whose elements and name scope are fresh for each picker.</summary>
    /// <returns>The deferred first-party template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        var root = new FrameworkElementFactory(typeof(Grid), "PART_Root");
        root.SetValue(MarginProperty, new TemplateBindingExtension(PaddingProperty));
        root.AppendChild(new(typeof(ColumnDefinition)));
        var buttonColumn = new FrameworkElementFactory(typeof(ColumnDefinition));
        buttonColumn.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        root.AppendChild(buttonColumn);
        var textBox = new FrameworkElementFactory(typeof(DatePickerTextBox), "PART_TextBox");
        textBox.SetValue(BorderThicknessProperty, default(Thickness));
        textBox.SetValue(PaddingProperty, default(Thickness));
        textBox.SetValue(ForegroundProperty, new TemplateBindingExtension(ForegroundProperty));
        root.AppendChild(textBox);
        root.AppendChild(CreateCalendarButton());
        var popup = new FrameworkElementFactory(typeof(Popup), "PART_Popup");
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetBinding(Popup.PlacementTargetProperty, new Binding { ElementName = "PART_TextBox" });
        root.AppendChild(popup);
        border.AppendChild(root);
        return new(typeof(DatePicker)) { VisualTree = border };
    }

    /// <summary>Creates a compact button with an explicit portable calendar glyph.</summary>
    /// <returns>The named dropdown button definition.</returns>
    private static FrameworkElementFactory CreateCalendarButton()
    {
        var button = new FrameworkElementFactory(typeof(Button), "PART_Button");
        button.SetValue(Grid.ColumnProperty, 1);
        button.SetValue(WidthProperty, CalendarButtonWidth);
        button.SetValue(FocusableProperty, false);
        button.SetValue(ContentControl.ContentProperty, "Show Calendar");
        button.SetValue(ToolTipProperty, "Show Calendar");
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, Brushes.Gray);
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        var glyph = new FrameworkElementFactory(typeof(TextBlock));
        glyph.SetValue(TextBlock.TextProperty, "▦");
        glyph.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        glyph.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(glyph);
        button.SetValue(TemplateProperty, new ControlTemplate(typeof(Button)) { VisualTree = border });
        return button;
    }
}
