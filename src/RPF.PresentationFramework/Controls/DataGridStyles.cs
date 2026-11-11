// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Builds the code-defined default styles of the <see cref="DataGrid"/> columns, since RPF has no XAML default themes.</summary>
internal static class DataGridStyles
{
    /// <summary>The horizontal margin of text cells.</summary>
    private const double CellTextMargin = 2.0;

    /// <summary>The top margin that aligns check boxes with text.</summary>
    private const double CheckBoxTopMargin = 1.0;

    /// <summary>Gets the style of a text element.</summary>
    internal static Style TextBlock { get; } = CreateTextBlock();

    /// <summary>Gets the style of a text editing element.</summary>
    internal static Style TextBox { get; } = CreateTextBox();

    /// <summary>Gets the style of a check box element.</summary>
    internal static Style CheckBoxElement { get; } = CreateCheckBox(isEditing: false);

    /// <summary>Gets the style of a check box editing element.</summary>
    internal static Style CheckBoxEditing { get; } = CreateCheckBox(isEditing: true);

    /// <summary>Gets the style of a combo box element.</summary>
    internal static Style ComboBoxElement { get; } = CreateTextBlockFor(typeof(TextBlock));

    /// <summary>Gets the style of a combo box editing element.</summary>
    internal static Style ComboBoxEditing { get; } = CreateComboBox();

    /// <summary>Copies a column property to an element when the column sets it locally.</summary>
    /// <param name="column">The column.</param>
    /// <param name="columnProperty">The column property.</param>
    /// <param name="element">The element.</param>
    /// <param name="elementProperty">The element property.</param>
    internal static void Sync(DataGridColumn column, DependencyProperty columnProperty, DependencyObject element, DependencyProperty elementProperty)
    {
        if (!column.HasLocalValue(columnProperty))
        {
            return;
        }

        element.SetValue(elementProperty, column.GetValue(columnProperty));
    }

    /// <summary>Creates the style of a text block display element.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateTextBlock() => CreateTextBlockFor(typeof(TextBlock));

    /// <summary>Creates the display style of a text element type.</summary>
    /// <param name="target">The target type.</param>
    /// <returns>The sealed style.</returns>
    private static Style CreateTextBlockFor(Type target)
    {
        var style = new Style(target);
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(CellTextMargin, 0, CellTextMargin, 0)));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a text box editing element.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateTextBox()
    {
        var style = new Style(typeof(TextBox));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(0)));
        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a check box element.</summary>
    /// <param name="isEditing">Whether the style is for the editing element.</param>
    /// <returns>The sealed style.</returns>
    private static Style CreateCheckBox(bool isEditing)
    {
        var style = new Style(typeof(CheckBox));
        style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center));
        style.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, CheckBoxTopMargin, 0, 0)));
        if (!isEditing)
        {
            style.Setters.Add(new Setter(UIElement.IsHitTestVisibleProperty, false));
            style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        }

        style.Seal();
        return style;
    }

    /// <summary>Creates the style of a combo box editing element.</summary>
    /// <returns>The sealed style.</returns>
    private static Style CreateComboBox()
    {
        var style = new Style(typeof(ComboBox));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
        style.Seal();
        return style;
    }
}
