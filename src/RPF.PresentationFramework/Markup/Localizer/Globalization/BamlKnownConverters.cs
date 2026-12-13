// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/KnownTypes.cs
// (GetKnownTypeConverterId, GetKnownTypeConverterIdForProperty and IsStandardLengthProp).
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace MS.Internal.Globalization;

/// <summary>
/// The type converters that WPF's BAML writer knows without reflecting for an attribute: the converter of a known type and the converter of
/// a property of a known type, by the names that the known type table of BAML gives.
/// </summary>
internal static class BamlKnownConverters
{
    /// <summary>The name of the converter that the standard length properties of a known type have.</summary>
    internal const string LengthConverterName = "System.Windows.LengthConverter";

    /// <summary>The name of the converter of the type <see cref="Type"/>.</summary>
    internal const string TypeTypeConverterName = "TypeTypeConverter";

    /// <summary>The number of strings of an entry of <see cref="s_typeConverters"/>: the type and its converter.</summary>
    private const int TypeEntryLength = 2;

    /// <summary>The offset of the converter in an entry of <see cref="s_propertyConverters"/>.</summary>
    private const int ConverterOffset = 2;

    /// <summary>The number of strings of an entry of <see cref="s_propertyConverters"/>: the type, the property and its converter.</summary>
    private const int PropertyEntryLength = 3;

    /// <summary>The known types, each followed by its converter, as <c>KnownTypes.GetKnownTypeConverterId</c> gives them.</summary>
    private static readonly string[] s_typeConverters =
    [
        "System.Windows.ComponentResourceKey", "System.Windows.Markup.ComponentResourceKeyConverter",
        "System.Windows.CornerRadius", "System.Windows.CornerRadiusConverter",
        "System.Windows.Data.BindingExpressionBase", "System.Windows.ExpressionConverter",
        "System.Windows.Data.BindingExpression", "System.Windows.ExpressionConverter",
        "System.Windows.Data.MultiBindingExpression", "System.Windows.ExpressionConverter",
        "System.Windows.Data.PriorityBindingExpression", "System.Windows.ExpressionConverter",
        "System.Windows.TemplateKey", "System.Windows.Markup.TemplateKeyConverter",
        "System.Windows.DataTemplateKey", "System.Windows.Markup.TemplateKeyConverter",
        "System.Windows.DynamicResourceExtension", "System.Windows.DynamicResourceExtensionConverter",
        "System.Windows.FigureLength", "System.Windows.FigureLengthConverter",
        "System.Windows.GridLength", "System.Windows.GridLengthConverter",
        "System.Windows.PropertyPath", "System.Windows.PropertyPathConverter",
        "System.Windows.TemplateBindingExpression", "System.Windows.TemplateBindingExpressionConverter",
        "System.Windows.TemplateBindingExtension", "System.Windows.TemplateBindingExtensionConverter",
        "System.Windows.Thickness", "System.Windows.ThicknessConverter",
        "System.Windows.Duration", "System.Windows.DurationConverter",
        "System.Windows.FontStyle", "System.Windows.FontStyleConverter",
        "System.Windows.FontStretch", "System.Windows.FontStretchConverter",
        "System.Windows.FontWeight", "System.Windows.FontWeightConverter",
        "System.Windows.RoutedEvent", "System.Windows.Markup.RoutedEventConverter",
        "System.Windows.TextDecorationCollection", "System.Windows.TextDecorationCollectionConverter",
        "System.Windows.Ink.StrokeCollection", "System.Windows.StrokeCollectionConverter",
        "System.Windows.Input.ICommand", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.KeyGesture", "System.Windows.Input.KeyGestureConverter",
        "System.Windows.Input.MouseGesture", "System.Windows.Input.MouseGestureConverter",
        "System.Windows.Input.RoutedCommand", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.RoutedUICommand", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.Cursor", "System.Windows.Input.CursorConverter",
        "System.Windows.Input.InputScope", "System.Windows.Input.InputScopeConverter",
        "System.Windows.Input.InputScopeName", "System.Windows.Input.InputScopeNameConverter",
        "System.Windows.Media.Animation.KeySpline", "System.Windows.KeySplineConverter",
        "System.Windows.Media.Animation.KeyTime", "System.Windows.KeyTimeConverter",
        "System.Windows.Media.Animation.RepeatBehavior", "System.Windows.Media.Animation.RepeatBehaviorConverter",
        "System.Windows.Media.Brush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.Color", "System.Windows.Media.ColorConverter",
        "System.Windows.Media.Geometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.CombinedGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.TileBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.DrawingBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.ImageSource", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.DrawingImage", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.EllipseGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.FontFamily", "System.Windows.Media.FontFamilyConverter",
        "System.Windows.Media.DoubleCollection", "System.Windows.Media.DoubleCollectionConverter",
        "System.Windows.Media.GeometryGroup", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.GradientBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.ImageBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.Int32Collection", "System.Windows.Media.Int32CollectionConverter",
        "System.Windows.Media.LinearGradientBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.LineGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.Transform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.MatrixTransform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.PathFigureCollection", "System.Windows.Media.PathFigureCollectionConverter",
        "System.Windows.Media.PathGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.PointCollection", "System.Windows.Media.PointCollectionConverter",
        "System.Windows.Media.RadialGradientBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.RectangleGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.RotateTransform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.ScaleTransform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.SkewTransform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.SolidColorBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.StreamGeometry", "System.Windows.Media.GeometryConverter",
        "System.Windows.Media.TransformGroup", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.TranslateTransform", "System.Windows.Media.TransformConverter",
        "System.Windows.Media.VectorCollection", "System.Windows.Media.VectorCollectionConverter",
        "System.Windows.Media.VisualBrush", "System.Windows.Media.BrushConverter",
        "System.Windows.Media.Imaging.BitmapSource", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.BitmapFrame", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.BitmapImage", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.CachedBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.ColorConvertedBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.CroppedBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.FormatConvertedBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.RenderTargetBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.TransformedBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.Imaging.WriteableBitmap", "System.Windows.Media.ImageSourceConverter",
        "System.Windows.Media.PixelFormat", "System.Windows.Media.PixelFormatConverter",
        "System.Windows.Media.Media3D.Matrix3D", "System.Windows.Media.Media3D.Matrix3DConverter",
        "System.Windows.Media.Media3D.Point3D", "System.Windows.Media.Media3D.Point3DConverter",
        "System.Windows.Media.Media3D.Point3DCollection", "System.Windows.Media.Media3D.Point3DCollectionConverter",
        "System.Windows.Media.Media3D.Vector3DCollection", "System.Windows.Media.Media3D.Vector3DCollectionConverter",
        "System.Windows.Media.Media3D.Point4D", "System.Windows.Media.Media3D.Point4DConverter",
        "System.Windows.Media.Media3D.Quaternion", "System.Windows.Media.Media3D.QuaternionConverter",
        "System.Windows.Media.Media3D.Rect3D", "System.Windows.Media.Media3D.Rect3DConverter",
        "System.Windows.Media.Media3D.Size3D", "System.Windows.Media.Media3D.Size3DConverter",
        "System.Windows.Media.Media3D.Vector3D", "System.Windows.Media.Media3D.Vector3DConverter",
        "System.Windows.Markup.XmlLanguage", "System.Windows.Markup.XmlLanguageConverter",
        "System.Windows.Point", "System.Windows.PointConverter",
        "System.Windows.Size", "System.Windows.SizeConverter",
        "System.Windows.Vector", "System.Windows.VectorConverter",
        "System.Windows.Rect", "System.Windows.RectConverter",
        "System.Windows.Media.Matrix", "System.Windows.Media.MatrixConverter",
        "System.Windows.DependencyProperty", "System.Windows.Markup.DependencyPropertyConverter",
        "System.Windows.Expression", "System.Windows.ExpressionConverter",
        "System.Windows.Int32Rect", "System.Windows.Int32RectConverter",
        "Boolean", "BooleanConverter",
        "Int16", "Int16Converter",
        "Int32", "Int32Converter",
        "Int64", "Int64Converter",
        "UInt16", "UInt16Converter",
        "UInt32", "UInt32Converter",
        "UInt64", "UInt64Converter",
        "Single", "SingleConverter",
        "Double", "DoubleConverter",
        "Object", "StringConverter",
        "String", "StringConverter",
        "Byte", "ByteConverter",
        "SByte", "SByteConverter",
        "Char", "CharConverter",
        "Decimal", "DecimalConverter",
        "TimeSpan", "TimeSpanConverter",
        "Guid", "GuidConverter",
        "DateTime", "DateTimeConverter2",
        "Uri", "UriTypeConverter",
        "CultureInfo", "CultureInfoConverter",
    ];

    /// <summary>The known types whose width, minimum width, maximum width, height, minimum height and maximum height have the length converter.</summary>
    private static readonly string[] s_lengthOwners =
    [
        "System.Windows.FrameworkElement",
        "System.Windows.Documents.Adorner",
        "System.Windows.Shapes.Shape",
        "System.Windows.Controls.Panel",
        "System.Windows.Controls.Canvas",
        "System.Windows.Controls.Control",
        "System.Windows.Controls.ContentControl",
        "System.Windows.Window",
        "System.Windows.Navigation.NavigationWindow",
        "System.Windows.Controls.StickyNoteControl",
        "System.Windows.Controls.ItemsControl",
        "System.Windows.Controls.Primitives.MenuBase",
        "System.Windows.Controls.ContextMenu",
        "System.Windows.Controls.HeaderedItemsControl",
        "System.Windows.Controls.MenuItem",
        "System.Windows.Controls.FlowDocumentScrollViewer",
        "System.Windows.Controls.Primitives.DocumentViewerBase",
        "System.Windows.Controls.FlowDocumentPageViewer",
        "System.Windows.Controls.AccessText",
        "System.Windows.Controls.AdornedElementPlaceholder",
        "System.Windows.Controls.Decorator",
        "System.Windows.Controls.Border",
        "System.Windows.Controls.Primitives.ButtonBase",
        "System.Windows.Controls.Button",
        "System.Windows.Controls.Primitives.ToggleButton",
        "System.Windows.Controls.CheckBox",
        "System.Windows.Controls.Primitives.Selector",
        "System.Windows.Controls.ComboBox",
        "System.Windows.Controls.ListBoxItem",
        "System.Windows.Controls.ComboBoxItem",
        "System.Windows.Controls.ContentPresenter",
        "System.Windows.Controls.DockPanel",
        "System.Windows.Controls.DocumentViewer",
        "System.Windows.Controls.HeaderedContentControl",
        "System.Windows.Controls.Expander",
        "System.Windows.Controls.FlowDocumentReader",
        "System.Windows.Controls.Frame",
        "System.Windows.Controls.Grid",
        "System.Windows.Controls.GridViewColumnHeader",
        "System.Windows.Controls.Primitives.GridViewRowPresenterBase",
        "System.Windows.Controls.GridViewHeaderRowPresenter",
        "System.Windows.Controls.GridViewRowPresenter",
        "System.Windows.Controls.Primitives.Thumb",
        "System.Windows.Controls.GridSplitter",
        "System.Windows.Controls.GroupBox",
        "System.Windows.Controls.GroupItem",
        "System.Windows.Controls.Image",
        "System.Windows.Controls.InkCanvas",
        "System.Windows.Controls.InkPresenter",
        "System.Windows.Controls.ItemsPresenter",
        "System.Windows.Controls.Label",
        "System.Windows.Controls.ListBox",
        "System.Windows.Controls.ListView",
        "System.Windows.Controls.ListViewItem",
        "System.Windows.Controls.MediaElement",
        "System.Windows.Controls.Menu",
        "System.Windows.Controls.Page",
        "System.Windows.Controls.PasswordBox",
        "System.Windows.Controls.Primitives.BulletDecorator",
        "System.Windows.Controls.Primitives.DocumentPageView",
        "System.Windows.Controls.Primitives.Popup",
        "System.Windows.Controls.Primitives.RangeBase",
        "System.Windows.Controls.Primitives.RepeatButton",
        "System.Windows.Controls.Primitives.ResizeGrip",
        "System.Windows.Controls.Primitives.ScrollBar",
        "System.Windows.Controls.ScrollContentPresenter",
        "System.Windows.Controls.Primitives.StatusBar",
        "System.Windows.Controls.Primitives.StatusBarItem",
        "System.Windows.Controls.Primitives.TabPanel",
        "System.Windows.Controls.Primitives.TextBoxBase",
        "System.Windows.Controls.Primitives.TickBar",
        "System.Windows.Controls.Primitives.ToolBarOverflowPanel",
        "System.Windows.Controls.StackPanel",
        "System.Windows.Controls.Primitives.ToolBarPanel",
        "System.Windows.Controls.Primitives.Track",
        "System.Windows.Controls.Primitives.UniformGrid",
        "System.Windows.Controls.ProgressBar",
        "System.Windows.Controls.RadioButton",
        "System.Windows.Controls.RichTextBox",
        "System.Windows.Controls.ScrollViewer",
        "System.Windows.Controls.Separator",
        "System.Windows.Controls.Slider",
        "System.Windows.Controls.TabControl",
        "System.Windows.Controls.TabItem",
        "System.Windows.Controls.TextBlock",
        "System.Windows.Controls.TextBox",
        "System.Windows.Controls.ToolBar",
        "System.Windows.Controls.ToolBarTray",
        "System.Windows.Controls.ToolTip",
        "System.Windows.Controls.TreeView",
        "System.Windows.Controls.TreeViewItem",
        "System.Windows.Controls.UserControl",
        "System.Windows.Controls.Viewbox",
        "System.Windows.Controls.Viewport3D",
        "System.Windows.Controls.VirtualizingPanel",
        "System.Windows.Controls.VirtualizingStackPanel",
        "System.Windows.Controls.WrapPanel",
        "System.Windows.Documents.AdornerDecorator",
        "System.Windows.Documents.AdornerLayer",
        "System.Windows.Documents.DocumentReference",
        "System.Windows.Documents.FixedPage",
        "System.Windows.Documents.Glyphs",
        "System.Windows.Documents.PageContent",
        "System.Windows.Navigation.PageFunctionBase",
        "System.Windows.Shapes.Ellipse",
        "System.Windows.Shapes.Line",
        "System.Windows.Shapes.Path",
        "System.Windows.Shapes.Polygon",
        "System.Windows.Shapes.Polyline",
        "System.Windows.Shapes.Rectangle",
    ];

    /// <summary>The properties of known types that have a converter, each as the type, the property and the converter, as <c>KnownTypes.GetKnownTypeConverterIdForProperty</c> gives them.</summary>
    private static readonly string[] s_propertyConverters =
    [
        "System.Windows.Controls.ColumnDefinition", "MinWidth", "System.Windows.LengthConverter",
        "System.Windows.Controls.ColumnDefinition", "MaxWidth", "System.Windows.LengthConverter",
        "System.Windows.Controls.RowDefinition", "MinHeight", "System.Windows.LengthConverter",
        "System.Windows.Controls.RowDefinition", "MaxHeight", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Shape", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Controls.Canvas", "Left", "System.Windows.LengthConverter",
        "System.Windows.Controls.Canvas", "Top", "System.Windows.LengthConverter",
        "System.Windows.Controls.Canvas", "Right", "System.Windows.LengthConverter",
        "System.Windows.Controls.Canvas", "Bottom", "System.Windows.LengthConverter",
        "System.Windows.Controls.Control", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ContentControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Window", "Top", "System.Windows.LengthConverter",
        "System.Windows.Window", "Left", "System.Windows.LengthConverter",
        "System.Windows.Window", "DialogResult", "System.Windows.DialogResultConverter",
        "System.Windows.Window", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Navigation.NavigationWindow", "Top", "System.Windows.LengthConverter",
        "System.Windows.Navigation.NavigationWindow", "Left", "System.Windows.LengthConverter",
        "System.Windows.Navigation.NavigationWindow", "DialogResult", "System.Windows.DialogResultConverter",
        "System.Windows.Navigation.NavigationWindow", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Data.CollectionView", "Culture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Controls.StickyNoteControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ItemsControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.MenuBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ContextMenu", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ContextMenu", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ContextMenu", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.HeaderedItemsControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.MenuItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.FlowDocumentScrollViewer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.DocumentViewerBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.FlowDocumentPageViewer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.AccessText", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.AccessText", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Controls.Primitives.ButtonBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Button", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.ToggleButton", "IsChecked", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.Primitives.ToggleButton", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.CheckBox", "IsChecked", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.CheckBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.Selector", "IsSynchronizedWithCurrentItem", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.Primitives.Selector", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ComboBox", "MaxDropDownHeight", "System.Windows.LengthConverter",
        "System.Windows.Controls.ComboBox", "IsSynchronizedWithCurrentItem", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.ComboBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ListBoxItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ComboBoxItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ContextMenuService", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ContextMenuService", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.DocumentViewer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.HeaderedContentControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Expander", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.FlowDocumentReader", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Frame", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.GridViewColumn", "Width", "System.Windows.LengthConverter",
        "System.Windows.Controls.GridViewColumnHeader", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.Thumb", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.GridSplitter", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.GroupBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.GroupItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.InkCanvas", "Top", "System.Windows.LengthConverter",
        "System.Windows.Controls.InkCanvas", "Bottom", "System.Windows.LengthConverter",
        "System.Windows.Controls.InkCanvas", "Left", "System.Windows.LengthConverter",
        "System.Windows.Controls.InkCanvas", "Right", "System.Windows.LengthConverter",
        "System.Windows.Controls.ItemCollection", "Culture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Controls.Label", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ListBox", "IsSynchronizedWithCurrentItem", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.ListBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ListView", "IsSynchronizedWithCurrentItem", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.ListView", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ListViewItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Menu", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Page", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.PasswordBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.Popup", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.Primitives.Popup", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.Primitives.RangeBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.RepeatButton", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.ResizeGrip", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.ScrollBar", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.StatusBar", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.StatusBarItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Primitives.TextBoxBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ProgressBar", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.RadioButton", "IsChecked", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.RadioButton", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.RichTextBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ScrollViewer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Separator", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.Slider", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.TabControl", "IsSynchronizedWithCurrentItem", "System.Windows.NullableBoolConverter",
        "System.Windows.Controls.TabControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.TabItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.TextBlock", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.TextBlock", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Controls.TextBox", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ToolBar", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ToolTip", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ToolTip", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ToolTip", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.ToolTipService", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.ToolTipService", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Controls.TreeView", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.TreeViewItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.UserControl", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Controls.WrapPanel", "ItemWidth", "System.Windows.LengthConverter",
        "System.Windows.Controls.WrapPanel", "ItemHeight", "System.Windows.LengthConverter",
        "System.Windows.Data.Binding", "ConverterCulture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Data.BindingListCollectionView", "Culture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Data.CollectionViewSource", "Culture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Data.ListCollectionView", "Culture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Data.MultiBinding", "ConverterCulture", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Documents.TextElement", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Inline", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.AnchoredBlock", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.AnchoredBlock", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Block", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Block", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.BlockUIContainer", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.BlockUIContainer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Span", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Bold", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Figure", "HorizontalOffset", "System.Windows.LengthConverter",
        "System.Windows.Documents.Figure", "VerticalOffset", "System.Windows.LengthConverter",
        "System.Windows.Documents.Figure", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Figure", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.FixedPage", "Left", "System.Windows.LengthConverter",
        "System.Windows.Documents.FixedPage", "Top", "System.Windows.LengthConverter",
        "System.Windows.Documents.FixedPage", "Right", "System.Windows.LengthConverter",
        "System.Windows.Documents.FixedPage", "Bottom", "System.Windows.LengthConverter",
        "System.Windows.Documents.Floater", "Width", "System.Windows.LengthConverter",
        "System.Windows.Documents.Floater", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Floater", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.FlowDocument", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.FlowDocument", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "ColumnWidth", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "ColumnGap", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "ColumnRuleWidth", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "PageWidth", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "MinPageWidth", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "MaxPageWidth", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "PageHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "MinPageHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.FlowDocument", "MaxPageHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Glyphs", "FontRenderingEmSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Glyphs", "OriginX", "System.Windows.LengthConverter",
        "System.Windows.Documents.Glyphs", "OriginY", "System.Windows.LengthConverter",
        "System.Windows.Documents.Hyperlink", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.InlineUIContainer", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Italic", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.LineBreak", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.List", "MarkerOffset", "System.Windows.LengthConverter",
        "System.Windows.Documents.List", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.List", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.ListItem", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.ListItem", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Paragraph", "TextIndent", "System.Windows.LengthConverter",
        "System.Windows.Documents.Paragraph", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Paragraph", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Run", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Section", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Section", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Table", "CellSpacing", "System.Windows.LengthConverter",
        "System.Windows.Documents.Table", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.Table", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.TableCell", "LineHeight", "System.Windows.LengthConverter",
        "System.Windows.Documents.TableCell", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.TableRow", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.TableRowGroup", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Documents.Underline", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Navigation.PageFunctionBase", "FontSize", "System.Windows.FontSizeConverter",
        "System.Windows.Shapes.Ellipse", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Line", "X1", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Line", "Y1", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Line", "X2", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Line", "Y2", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Line", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Path", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Polygon", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Polyline", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Rectangle", "RadiusX", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Rectangle", "RadiusY", "System.Windows.LengthConverter",
        "System.Windows.Shapes.Rectangle", "StrokeThickness", "System.Windows.LengthConverter",
        "System.Windows.Input.InputBinding", "Command", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.KeyBinding", "Gesture", "System.Windows.Input.KeyGestureConverter",
        "System.Windows.Input.KeyBinding", "Command", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.MouseBinding", "Gesture", "System.Windows.Input.MouseGestureConverter",
        "System.Windows.Input.MouseBinding", "Command", "System.Windows.Input.CommandConverter",
        "System.Windows.Input.InputLanguageManager", "CurrentInputLanguage", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Input.InputLanguageManager", "InputLanguage", "System.Windows.CultureInfoIetfLanguageTagConverter",
        "System.Windows.Media.GlyphRun", "CaretStops", "System.Windows.Media.Converters.BoolIListConverter",
        "System.Windows.Media.GlyphRun", "ClusterMap", "System.Windows.Media.Converters.UShortIListConverter",
        "System.Windows.Media.GlyphRun", "Characters", "System.Windows.Media.Converters.CharIListConverter",
        "System.Windows.Media.GlyphRun", "GlyphIndices", "System.Windows.Media.Converters.UShortIListConverter",
        "System.Windows.Media.GlyphRun", "AdvanceWidths", "System.Windows.Media.Converters.DoubleIListConverter",
        "System.Windows.Media.GlyphRun", "GlyphOffsets", "System.Windows.Media.Converters.PointIListConverter",
        "System.Windows.Media.NumberSubstitution", "CultureOverride", "System.Windows.CultureInfoIetfLanguageTagConverter",
    ];

    /// <summary>The names of the six properties that <c>IsStandardLengthProp</c> accepts.</summary>
    private static readonly string[] s_standardLengthProperties = ["Width", "MinWidth", "MaxWidth", "Height", "MinHeight", "MaxHeight"];

    /// <summary>The converters of the known types, by the name of the type.</summary>
    private static readonly Lazy<Dictionary<string, string>> s_byType = new(CreateByType);

    /// <summary>The converters of the properties of the known types, by the name of the type.</summary>
    private static readonly Lazy<Dictionary<string, OwnerConverters>> s_byOwner = new(CreateByOwner);

    /// <summary>Finds the converter that a known type has.</summary>
    /// <param name="typeName">The name of the type in the known type table.</param>
    /// <param name="converterName">Receives the name of the converter in the known type table.</param>
    /// <returns>Whether the type has a known converter.</returns>
    internal static bool TryGetTypeConverter(string typeName, [MaybeNullWhen(false)] out string converterName) =>
        s_byType.Value.TryGetValue(typeName, out converterName);

    /// <summary>Finds the converter that a property of a known type has.</summary>
    /// <param name="ownerName">The name of the type that declares the property in the known type table.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="converterName">Receives the name of the converter in the known type table.</param>
    /// <returns>Whether the property has a known converter.</returns>
    internal static bool TryGetPropertyConverter(string ownerName, string propertyName, [MaybeNullWhen(false)] out string converterName)
    {
        converterName = string.Empty;
        if (!s_byOwner.Value.TryGetValue(ownerName, out var owner))
        {
            return false;
        }

        if (owner.HasLengths && IsStandardLengthProperty(propertyName))
        {
            converterName = LengthConverterName;
            return true;
        }

        for (var index = 0; index < owner.Names.Count; index++)
        {
            if (string.Equals(owner.Names[index], propertyName, StringComparison.Ordinal))
            {
                converterName = owner.Converters[index];
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a name is one of the standard length properties.</summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>Whether the name is Width, MinWidth, MaxWidth, Height, MinHeight or MaxHeight.</returns>
    private static bool IsStandardLengthProperty(string propertyName)
    {
        for (var index = 0; index < s_standardLengthProperties.Length; index++)
        {
            if (string.Equals(s_standardLengthProperties[index], propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates the lookup of the converters of the known types.</summary>
    /// <returns>The converter names by type name.</returns>
    private static Dictionary<string, string> CreateByType()
    {
        Dictionary<string, string> converters = [with(capacity: s_typeConverters.Length / TypeEntryLength)];
        for (var index = 0; index < s_typeConverters.Length; index += TypeEntryLength)
        {
            converters[s_typeConverters[index]] = s_typeConverters[index + 1];
        }

        return converters;
    }

    /// <summary>Creates the lookup of the converters of the properties of the known types.</summary>
    /// <returns>The converters by the name of the type that declares the property.</returns>
    private static Dictionary<string, OwnerConverters> CreateByOwner()
    {
        Dictionary<string, OwnerConverters> owners = [with(capacity: s_lengthOwners.Length + (s_propertyConverters.Length / PropertyEntryLength))];
        for (var index = 0; index < s_lengthOwners.Length; index++)
        {
            GetOwner(owners, s_lengthOwners[index]).HasLengths = true;
        }

        for (var index = 0; index < s_propertyConverters.Length; index += PropertyEntryLength)
        {
            var owner = GetOwner(owners, s_propertyConverters[index]);
            owner.Names.Add(s_propertyConverters[index + 1]);
            owner.Converters.Add(s_propertyConverters[index + ConverterOffset]);
        }

        return owners;
    }

    /// <summary>Gets the entry of a type, creating it when the type has none.</summary>
    /// <param name="owners">The entries.</param>
    /// <param name="name">The name of the type.</param>
    /// <returns>The entry.</returns>
    private static OwnerConverters GetOwner(Dictionary<string, OwnerConverters> owners, string name)
    {
        ref var owner = ref CollectionsMarshal.GetValueRefOrAddDefault(owners, name, out _);
        return owner ??= new();
    }

    /// <summary>The converters of the properties that a known type declares.</summary>
    private sealed class OwnerConverters
    {
        /// <summary>Gets or sets a value indicating whether the standard length properties have the length converter.</summary>
        internal bool HasLengths { get; set; }

        /// <summary>Gets the names of the other properties that have a converter.</summary>
        internal List<string> Names { get; } = [];

        /// <summary>Gets the converters of <see cref="Names"/>.</summary>
        internal List<string> Converters { get; } = [];
    }
}
