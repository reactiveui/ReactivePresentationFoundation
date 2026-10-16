#nullable disable
using System.Windows;
using System.Windows.Controls;
namespace GridDefinitionValidation.Genuine;
public static partial class Calls
{
    public static RowDefinition Row() => new();
    public static ColumnDefinition Column() => new();
    public static GridLength Height(RowDefinition row) => row.Height;
    public static GridLength Width(ColumnDefinition column) => column.Width;
    public static void SetHeight(RowDefinition row, GridLength height) => row.Height = height;
    public static void SetWidth(ColumnDefinition column, GridLength width) => column.Width = width;
    public static DependencyProperty HeightProperty() => RowDefinition.HeightProperty;
    public static DependencyProperty WidthProperty() => ColumnDefinition.WidthProperty;
    public static void Set(DependencyObject definition, DependencyProperty property, GridLength length) => definition.SetValue(property, length);
    public static void SetCurrent(DependencyObject definition, DependencyProperty property, GridLength length) => definition.SetCurrentValue(property, length);
    public static bool IsValid(DependencyProperty property, object value) => property.IsValidValue(value);
}
