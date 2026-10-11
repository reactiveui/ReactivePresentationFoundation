// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/themes/Aero.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

[assembly: ThemeDictionaryProvider(typeof(Microsoft.Windows.Themes.AeroNormalColorDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>The theme dictionary themes/aero.normalcolor of PresentationFramework.Aero, built in code from Aero.NormalColor.xaml.</summary>
internal sealed partial class AeroNormalColorDictionary
{
    /// <summary>The name of the assembly that holds the dictionary.</summary>
    internal const string AssemblyName = "PresentationFramework.Aero";

    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/aero.normalcolor";

    /// <summary>The dictionary that is being built.</summary>
    private readonly ResourceDictionary _resources = new();

    /// <summary>Initializes static members of the <see cref="AeroNormalColorDictionary"/> class: registers the dictionary and the element types its templates create.</summary>
    static AeroNormalColorDictionary()
    {
        RegisterElementTypes1();
        RegisterElementTypes2();
        RegisterElementTypes3();
        SystemResources.RegisterThemeDictionary(AssemblyName, ResourceName, Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Aero;component/themes/Aero.NormalColor.xaml", UriKind.RelativeOrAbsolute), Create);
        ResourceDictionary.RegisterSource(new("/PresentationFramework.Aero;component/themes/aero.normalcolor.xaml", UriKind.RelativeOrAbsolute), Create);
    }

    /// <summary>Builds the dictionary in one initialization phase, as BAML does, so that consumers hear of it once.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => new AeroNormalColorDictionary().Build();

    /// <summary>Registers the element types that the templates create, part 1.</summary>
    private static void RegisterElementTypes1()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(BulletChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ButtonChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridHeaderBorder));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ListBoxChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(SystemDropShadowChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Canvas));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ColumnDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentControl));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Control));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Decorator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DockPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DocumentViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(FlowDocumentReader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Grid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(GridViewHeaderRowPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(GridViewRowPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ItemsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Menu));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(MenuItem));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(BulletDecorator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(CalendarItem));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridCellsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridColumnHeader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridColumnHeadersPresenter));
    }

    /// <summary>Registers the element types that the templates create, part 2.</summary>
    private static void RegisterElementTypes2()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridDetailsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridRowHeader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DatePickerTextBox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Popup));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RepeatButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ResizeGrip));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(SelectiveScrollingGrid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TabPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Thumb));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TickBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToggleButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBarOverflowPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBarPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Track));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RowDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBlock));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Viewbox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(AdornerDecorator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(FrameworkElement));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Ellipse));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ShapePath));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Polygon));
    }

    /// <summary>Registers the element types that the templates create, part 3.</summary>
    private static void RegisterElementTypes3()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Rectangle));
    }

    /// <summary>Adds every top level resource of the XAML file to the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    private ResourceDictionary Build()
    {
        _resources.BeginInit();
        Build607();
        Build608();
        Build609();
        Build610();
        Build611();
        Build612();
        Build613();
        Build614();
        Build615();
        Build616();
        Build617();
        Build618();
        Build619();
        _resources.EndInit();
        return _resources;
    }
}
