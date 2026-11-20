// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <content>The templates of the expanded sticky note.</content>
internal static partial class PresentationUIResources
{
    /// <summary>Creates the template of an expanded sticky note: the title thumb, the close button, the edit menu, the text or ink, the author and the resize thumb.</summary>
    /// <param name="ink">Whether the note holds ink instead of text.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateExpandedTemplate(bool ink)
    {
        var title = new FrameworkElementFactory(typeof(Thumb), TitleThumbName);
        title.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(StickyTitleThumbKey));
        title.SetValue(Grid.RowProperty, 0);
        var close = new FrameworkElementFactory(typeof(Button), CloseButtonName);
        close.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(StickyCloseButtonKey));
        close.SetValue(KeyboardNavigation.TabIndexProperty, Third);
        var content = ink ? CreateInkContent() : CreateTextContent();
        content.SetValue(Grid.RowProperty, Third);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(RowDefinition), GridLength.Auto));
        grid.AppendChild(title);
        grid.AppendChild(close);
        grid.AppendChild(CreateMenuBorder(ink));
        grid.AppendChild(content);
        grid.AppendChild(CreateAuthorBorder());

        var note = new FrameworkElementFactory(typeof(Border), NoteBorderName);
        Bind(note, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        Bind(note, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        Bind(note, Border.BackgroundProperty, Control.BackgroundProperty);
        note.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        note.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
        note.SetValue(Border.CornerRadiusProperty, new CornerRadius(NoteCorner));
        var frame = new FrameworkElementFactory(typeof(Border));
        Bind(frame, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        Bind(frame, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        Bind(frame, Border.BackgroundProperty, Control.BackgroundProperty);
        Bind(frame, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        Bind(frame, Border.BorderBrushProperty, Control.BorderBrushProperty);
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(NoteCorner));
        frame.SetValue(FrameworkElement.LanguageProperty, XmlLanguage.GetLanguage(ToolBarLanguage));
        frame.AppendChild(grid);
        var canvas = new FrameworkElementFactory(typeof(Canvas));
        Bind(canvas, FrameworkElement.WidthProperty, FrameworkElement.WidthProperty);
        Bind(canvas, FrameworkElement.HeightProperty, FrameworkElement.HeightProperty);
        canvas.AppendChild(note);
        canvas.AppendChild(frame);

        var template = new ControlTemplate(typeof(StickyNoteControl)) { VisualTree = canvas };
        var inactive = CreateTrigger(
            StickyNoteControl.IsActiveProperty,
            false,
            new Setter(UIElement.VisibilityProperty, Visibility.Hidden, MenuBorderName),
            new Setter(Control.BorderThicknessProperty, new Thickness(1), NoteBorderName),
            new Setter(Border.BorderBrushProperty, Brushes.Transparent, TitleBorderName));
        if (ink)
        {
            inactive.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden, InkScrollViewerName));
            inactive.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden, InkScrollViewerName));
            template.Triggers.Add(CreateTrigger(StickyNoteControl.IsActiveProperty, true, new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto, NoteContentName)));
        }

        template.Triggers.Add(inactive);
        return Seal(template);
    }

    /// <summary>Creates the text of an expanded note: a rich text box that scrolls down only.</summary>
    /// <returns>The factory of the rich text box.</returns>
    private static FrameworkElementFactory CreateTextContent()
    {
        var text = new FrameworkElementFactory(typeof(RichTextBox), NoteContentName);
        text.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        text.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        text.SetValue(Control.BackgroundProperty, Brushes.Transparent);
        text.SetValue(Control.BorderThicknessProperty, new Thickness(0));
        text.SetValue(Primitives.TextBoxBase.AcceptsReturnProperty, true);
        text.SetValue(Primitives.TextBoxBase.IsReadOnlyProperty, false);
        text.SetValue(KeyboardNavigation.TabIndexProperty, 0);
        text.SetValue(Control.IsTabStopProperty, true);
        text.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Once);
        text.SetValue(Control.PaddingProperty, new Thickness(0));
        text.SetValue(FrameworkElement.MarginProperty, new Thickness(0));
        return text;
    }

    /// <summary>Creates the ink of an expanded note: an ink canvas in a scroll viewer, left to right whatever the flow direction of the note.</summary>
    /// <returns>The factory of the scroll viewer that holds the ink canvas.</returns>
    private static FrameworkElementFactory CreateInkContent()
    {
        var canvas = new FrameworkElementFactory(typeof(InkCanvas), NoteContentName);
        canvas.SetValue(FrameworkElement.FlowDirectionProperty, FlowDirection.LeftToRight);
        canvas.SetValue(FrameworkElement.MinWidthProperty, 0.0);
        canvas.SetValue(FrameworkElement.MinHeightProperty, 0.0);
        canvas.SetValue(KeyboardNavigation.TabIndexProperty, 0);
        canvas.SetValue(Control.IsTabStopProperty, true);
        var scroll = new FrameworkElementFactory(typeof(ScrollViewer), InkScrollViewerName);
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroll.SetValue(FrameworkElement.MarginProperty, Margin(InkMargin));
        scroll.AppendChild(canvas);
        return scroll;
    }

    /// <summary>Creates the border and the menu with the Edit item of a note.</summary>
    /// <param name="ink">Whether the note holds ink, which adds the ink modes to the menu.</param>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateMenuBorder(bool ink)
    {
        var edit = new FrameworkElementFactory(typeof(MenuItem), "EditMenuItem");
        edit.SetValue(Control.PaddingProperty, Margin(EditMenuPadding));
        edit.SetValue(HeaderedItemsControl.HeaderProperty, "Edit");
        edit.SetValue(KeyboardNavigation.TabIndexProperty, Second);
        edit.AppendChild(CreateMenuItem(CopyMenuItemName, "_Copy", ApplicationCommands.Copy, null, true));
        edit.AppendChild(CreateMenuItem(PasteMenuItemName, "_Paste", ApplicationCommands.Paste, null, true));
        edit.AppendChild(new(typeof(Separator), ClipboardSeparatorName));
        edit.AppendChild(CreateMenuItem(DeleteMenuItemName, "_Delete Note", StickyNoteControl.DeleteNoteCommand, null, false));
        if (ink)
        {
            edit.AppendChild(new(typeof(Separator), InkSeparatorName));
            edit.AppendChild(CreateMenuItem(InkMenuItemName, "_Ink", StickyNoteControl.InkCommand, InkCanvasEditingMode.Ink, false));
            edit.AppendChild(CreateMenuItem(SelectMenuItemName, "_Select", StickyNoteControl.InkCommand, InkCanvasEditingMode.Select, false));
            edit.AppendChild(CreateMenuItem(EraseMenuItemName, "_Erase", StickyNoteControl.InkCommand, InkCanvasEditingMode.EraseByStroke, false));
        }

        var menu = new FrameworkElementFactory(typeof(Menu), nameof(Menu));
        menu.SetValue(Control.PaddingProperty, new Thickness(0));
        Bind(menu, Control.FontFamilyProperty, StickyNoteControl.CaptionFontFamilyProperty);
        Bind(menu, Control.FontSizeProperty, StickyNoteControl.CaptionFontSizeProperty);
        Bind(menu, Control.FontStyleProperty, StickyNoteControl.CaptionFontStyleProperty);
        Bind(menu, Control.FontWeightProperty, StickyNoteControl.CaptionFontWeightProperty);
        Bind(menu, Control.FontStretchProperty, StickyNoteControl.CaptionFontStretchProperty);
        menu.SetValue(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey));
        menu.SetValue(Control.BackgroundProperty, Brushes.Transparent);
        menu.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Continue);
        menu.AppendChild(edit);
        var border = new FrameworkElementFactory(typeof(Border), MenuBorderName);
        border.SetValue(Border.BackgroundProperty, new SolidColorBrush(GreenColor("#FFDFF7DF")));
        border.SetValue(Border.BorderThicknessProperty, Margin("0,1,0,1"));
        border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(GreenColor(NoteLine)));
        border.SetValue(Grid.RowProperty, Second);
        border.AppendChild(menu);
        return border;
    }

    /// <summary>Creates an item of the edit menu.</summary>
    /// <param name="name">The name of the item.</param>
    /// <param name="header">The header.</param>
    /// <param name="command">The command.</param>
    /// <param name="parameter">The command parameter, or null.</param>
    /// <param name="onContent">Whether the command acts on the text or ink of the note, rather than on the note.</param>
    /// <returns>The factory of the item.</returns>
    private static FrameworkElementFactory CreateMenuItem(string name, string header, RoutedCommand command, object? parameter, bool onContent)
    {
        var item = new FrameworkElementFactory(typeof(MenuItem), name);
        item.SetValue(HeaderedItemsControl.HeaderProperty, header);
        item.SetValue(MenuItem.CommandProperty, command);
        if (parameter is not null)
        {
            item.SetValue(MenuItem.CommandParameterProperty, parameter);
        }

        item.SetValue(
            MenuItem.CommandTargetProperty,
            onContent ? new Binding { ElementName = NoteContentName } : new Binding { RelativeSource = RelativeSource.TemplatedParent });
        return item;
    }

    /// <summary>Creates the border with the author of the note and the thumb that resizes the note.</summary>
    /// <returns>The factory of the border.</returns>
    private static FrameworkElementFactory CreateAuthorBorder()
    {
        var author = new FrameworkElementFactory(typeof(TextBlock), "AuthorTextBlock");
        author.SetValue(Grid.ColumnProperty, 0);
        author.SetValue(FrameworkElement.MarginProperty, Margin(AuthorMargin));
        author.SetValue(UIElement.OpacityProperty, AuthorOpacity);
        Bind(author, TextBlock.FontFamilyProperty, StickyNoteControl.CaptionFontFamilyProperty);
        Bind(author, TextBlock.FontSizeProperty, StickyNoteControl.CaptionFontSizeProperty);
        Bind(author, TextBlock.FontStyleProperty, StickyNoteControl.CaptionFontStyleProperty);
        Bind(author, TextBlock.FontWeightProperty, StickyNoteControl.CaptionFontWeightProperty);
        Bind(author, TextBlock.FontStretchProperty, StickyNoteControl.CaptionFontStretchProperty);
        author.SetValue(TextBlock.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey));
        author.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Left);
        author.SetValue(TextBlock.TextWrappingProperty, TextWrapping.NoWrap);
        Bind(author, TextBlock.TextProperty, StickyNoteControl.AuthorProperty);
        author.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        author.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        var resize = new FrameworkElementFactory(typeof(Thumb), ResizeThumbName);
        resize.SetValue(FrameworkElement.StyleProperty, new DynamicResourceExtension(StickyResizeThumbKey));
        resize.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resize.SetValue(Grid.ColumnProperty, Second);
        var grid = new FrameworkElementFactory(typeof(Grid));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), new(1, GridUnitType.Star)));
        grid.AppendChild(CreateDefinition(typeof(ColumnDefinition), GridLength.Auto));
        grid.AppendChild(author);
        grid.AppendChild(resize);
        var border = new FrameworkElementFactory(typeof(Border), TitleBorderName);
        border.SetValue(Grid.RowProperty, Fourth);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(0, 0, NoteCorner, NoteCorner));
        border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        border.SetValue(Border.BorderThicknessProperty, Margin("0,1,0,0"));
        border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(GreenColor(NoteLine)));
        border.AppendChild(grid);
        return border;
    }
}
