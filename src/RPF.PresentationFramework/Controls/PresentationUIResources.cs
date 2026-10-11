// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationUI/Themes/Generic.xaml.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace System.Windows.Controls;

/// <summary>
/// The generic dictionary of the PresentationUI assembly that holds the styles of the flow document viewers: the resources WPF compiles from
/// Generic.xaml of PresentationUI. PresentationFramework builds them in code and registers them under the assembly name PresentationUI, so a
/// <see cref="ComponentResourceKey"/> whose type is in that assembly finds them.
/// </summary>
internal static partial class PresentationUIResources
{
    /// <summary>The identifier of the style of the flow document page viewer.</summary>
    internal const string PageViewerStyleId = "PUIFlowDocumentPageViewer";

    /// <summary>The identifier of the style of the flow document reader.</summary>
    internal const string ReaderStyleId = "PUIFlowDocumentReader";

    /// <summary>The identifier of the style of the page viewer that the reader shows in page mode.</summary>
    internal const string PageViewStyleId = "PUIPageViewStyleKey";

    /// <summary>The identifier of the style of the page viewer that the reader shows in two page mode.</summary>
    internal const string TwoPageViewStyleId = "PUITwoPageViewStyleKey";

    /// <summary>The identifier of the context menu of the viewers.</summary>
    internal const string ContextMenuId = "PUIFlowViewers_ContextMenu";

    /// <summary>The name of the host of the find tool bar.</summary>
    internal const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>The name of the host of the viewer of the reader.</summary>
    internal const string ContentHostName = "PART_ContentHost";

    /// <summary>The key of the style of the find tool bar.</summary>
    internal static readonly ComponentResourceKey FindToolBarKey = Key(FindToolBarStyleId);

    /// <summary>The identifier of the style of the find tool bar.</summary>
    private const string FindToolBarStyleId = "PUIFlowViewers_FindToolBar";

    /// <summary>The scale of the zoom buttons.</summary>
    private const double ZoomButtonScale = 2.2;

    /// <summary>The tab index of the content of the viewers.</summary>
    private const int ContentTabIndex = 1;

    /// <summary>The second column or row.</summary>
    private const int Second = 1;

    /// <summary>The third column or row.</summary>
    private const int Third = 2;

    /// <summary>The fourth column.</summary>
    private const int Fourth = 3;

    /// <summary>The language of the toolbars.</summary>
    private const string ToolBarLanguage = "en-US";

    /// <summary>The radius of the zoom button circle.</summary>
    private const double CircleRadius = 16;

    /// <summary>The size of the canvas of the zoom buttons.</summary>
    private const double CircleSize = 32;

    /// <summary>The tab index of the items of the find tool bar.</summary>
    private const int FindToolBarTabIndex = 100;

    /// <summary>The corner radius of the find tool bar.</summary>
    private const double FindToolBarCorner = 3;

    /// <summary>The margin to the right of the find tool bar.</summary>
    private const double FindToolBarMargin = 11;

    /// <summary>Converts the thicknesses the XAML writes as text.</summary>
    private static readonly ThicknessConverter Thicknesses = new();

    /// <summary>The factories of the resources that are not shared: each lookup creates a new one, as x:Shared="False" does.</summary>
    private static readonly Dictionary<object, Func<object>> NonShared = new()
    {
        [Key(ContextMenuId)] = CreateContextMenu,
        [Key(DocumentViewerContextMenuId)] = CreateDocumentViewerContextMenu,
    };

    /// <summary>Initializes static members of the <see cref="PresentationUIResources"/> class: registers the element types the templates create.</summary>
    static PresentationUIResources()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DockPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Grid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RepeatButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToggleButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RadioButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Viewbox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ShapePath));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBlock));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Slider));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Track));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TickBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Rectangle));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Canvas));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DocumentPageView));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(AdornerDecorator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Thumb));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ColumnDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RowDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBarPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Separator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Menu));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(MenuItem));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RichTextBox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(InkCanvas));
    }

    /// <summary>Creates the generic dictionary of the PresentationUI assembly.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary CreateGenericDictionary()
    {
        var dictionary = new ResourceDictionary();
        var buttonBase = CreateButtonBaseStyle();
        var downBrush = CreateZoomBrush("#99000000", "#66FFFFFF");
        var upBrush = CreateZoomBrush("#99FFFFFF", "#66000000");
        var toggle = CreateToggleButtonStyle(buttonBase);
        var radio = CreateRadioButtonStyle(toggle);
        var repeat = CreateGrowShrinkRepeatButtonStyle(buttonBase);
        var zoomOut = CreateZoomButtonStyle(repeat, true, upBrush, downBrush);
        var zoomIn = CreateZoomButtonStyle(repeat, false, upBrush, downBrush);
        var slider = CreateSliderStyle();
        var parts = new ToolBarParts(repeat, zoomOut, zoomIn, slider, toggle, radio);
        dictionary.Add(Key(PageViewerStyleId), CreatePageViewerStyle(parts));
        dictionary.Add(Key(ReaderStyleId), CreateReaderStyle(parts));
        dictionary.Add(Key(ScrollViewerStyleId), CreateScrollViewerStyle(parts));
        dictionary.Add(Key(ScrollViewStyleId), CreateScrollViewStyle());
        dictionary.Add(Key(PageViewStyleId), CreatePageViewStyle());
        dictionary.Add(Key(TwoPageViewStyleId), CreateTwoPageViewStyle());
        dictionary.Add(Key(FindToolBarStyleId), CreateFindToolBarStyle());
        AddDocumentViewerResources(dictionary);
        AddStickyNoteResources(dictionary);
        return dictionary;
    }

    /// <summary>Creates the key of a resource of the PresentationUI assembly.</summary>
    /// <param name="id">The resource identifier.</param>
    /// <returns>The key.</returns>
    internal static ComponentResourceKey Key(string id) => new(typeof(PresentationUIStyleResources), id);

    /// <summary>Finds a resource that is created again for each lookup.</summary>
    /// <param name="resourceKey">The key.</param>
    /// <param name="resource">The new resource.</param>
    /// <returns>Whether the key names such a resource.</returns>
    internal static bool TryCreateNonShared(object resourceKey, [NotNullWhen(true)] out object? resource)
    {
        if (NonShared.TryGetValue(resourceKey, out var create))
        {
            resource = create();
            return true;
        }

        resource = null;
        return false;
    }

    /// <summary>Creates the context menu of the viewers: Copy and Select All.</summary>
    /// <returns>The menu.</returns>
    private static ContextMenu CreateContextMenu()
    {
        var menu = new ContextMenu { Language = XmlLanguage.GetLanguage(ToolBarLanguage) };
        menu.SetValue(TextBlock.LineHeightProperty, double.NaN);
        _ = menu.Items.Add(new MenuItem { Command = ApplicationCommands.Copy, Header = "_Copy", InputGestureText = string.Empty });
        _ = menu.Items.Add(new MenuItem { Command = ApplicationCommands.SelectAll, Header = "Select A_ll", InputGestureText = string.Empty });
        return menu;
    }

    /// <summary>Creates the style of the find tool bar: a rounded border around the panel that holds the items.</summary>
    /// <returns>The style.</returns>
    private static Style CreateFindToolBarStyle()
    {
        var panel = new FrameworkElementFactory(typeof(ToolBarPanel), "PART_ToolBarPanel");
        panel.SetValue(Panel.IsItemsHostProperty, true);
        panel.SetValue(KeyboardNavigation.TabIndexProperty, FindToolBarTabIndex);
        panel.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Local);
        var border = new FrameworkElementFactory(typeof(Border), "MainPanelBorder");
        Bind(border, Border.BackgroundProperty, Control.BackgroundProperty);
        Bind(border, Border.BorderBrushProperty, Control.BorderBrushProperty);
        Bind(border, Border.BorderThicknessProperty, Control.BorderThicknessProperty);
        Bind(border, Border.PaddingProperty, Control.PaddingProperty);
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(FindToolBarCorner));
        border.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, FindToolBarMargin, 0));
        border.AppendChild(panel);
        var style = new Style(typeof(ToolBar));
        style.Setters.Add(new Setter(Control.TemplateProperty, Seal(new ControlTemplate(typeof(ToolBar)) { VisualTree = border })));
        return Seal(style);
    }

    /// <summary>Gives a property of a template part the value of a property of the templated control, as a TemplateBinding does.</summary>
    /// <param name="part">The template part.</param>
    /// <param name="property">The property of the part.</param>
    /// <param name="source">The property of the templated control.</param>
    private static void Bind(FrameworkElementFactory part, DependencyProperty property, DependencyProperty source) =>
        part.SetValue(property, new TemplateBindingExtension(source));

    /// <summary>Creates a binding to a property of the templated parent.</summary>
    /// <param name="property">The property of the templated parent.</param>
    /// <param name="mode">The mode of the binding.</param>
    /// <returns>The binding.</returns>
    private static Binding ParentBinding(DependencyProperty property, BindingMode mode = BindingMode.Default) =>
        new() { RelativeSource = RelativeSource.TemplatedParent, Path = new(property), Mode = mode };

    /// <summary>Creates a property trigger with its setters.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The value that activates the trigger.</param>
    /// <param name="setters">The setters.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateTrigger(DependencyProperty property, object? value, params Setter[] setters)
    {
        var trigger = new Trigger { Property = property, Value = value };
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        return trigger;
    }

    /// <summary>Seals a template and returns it.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The same template.</returns>
    private static ControlTemplate Seal(ControlTemplate template)
    {
        template.Seal();
        return template;
    }

    /// <summary>Seals a style and returns it.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The same style.</returns>
    private static Style Seal(Style style)
    {
        style.Seal();
        return style;
    }

    /// <summary>Converts a thickness from its XAML notation.</summary>
    /// <param name="thickness">The thickness, such as 2,2,0,2.</param>
    /// <returns>The thickness.</returns>
    private static Thickness Margin(string thickness) => (Thickness)Thicknesses.ConvertFromInvariantString(thickness)!;

    /// <summary>Creates a frozen geometry from its path markup.</summary>
    /// <param name="data">The path markup.</param>
    /// <returns>The geometry.</returns>
    private static Geometry CreateGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the vertical gradient of the sheen of a zoom button.</summary>
    /// <param name="start">The color at the top.</param>
    /// <param name="end">The color at the bottom.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateZoomBrush(string start, string end)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(start)!, 0));
        brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(end)!, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the path of a button that is a circle on a canvas.</summary>
    /// <param name="name">The name of the path, or null.</param>
    /// <returns>The factory of the path.</returns>
    private static FrameworkElementFactory CreateCirclePath(string? name)
    {
        var path = new FrameworkElementFactory(typeof(ShapePath), name);
        path.SetValue(FrameworkElement.WidthProperty, CircleSize);
        path.SetValue(FrameworkElement.HeightProperty, CircleSize);
        var group = new GeometryGroup();
        group.Children.Add(new EllipseGeometry(new Point(CircleRadius, CircleRadius), CircleRadius, CircleRadius));
        group.Freeze();
        path.SetValue(ShapePath.DataProperty, group);
        return path;
    }
}
