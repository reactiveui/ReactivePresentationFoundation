// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using ShapePath = System.Windows.Shapes.Path;

[assembly: ThemeDictionaryProvider(typeof(Aero2NormalColorDictionary))]

namespace Microsoft.Windows.Themes;

/// <summary>
/// Registers themes/aero2.normalcolor, the theme dictionary WPF compiles from Aero2.NormalColor.xaml into this assembly. PresentationFramework
/// runs the static constructor when it first needs the dictionary of the Aero2 theme.
/// </summary>
internal static class Aero2NormalColorDictionary
{
    /// <summary>The name of this assembly, which holds the dictionary.</summary>
    internal const string AssemblyName = "PresentationFramework.Aero2";

    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/aero2.normalcolor";

    /// <summary>Initializes static members of the <see cref="Aero2NormalColorDictionary"/> class: registers the dictionary and the element types its templates create.</summary>
    static Aero2NormalColorDictionary()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        RegisterBindingPaths();
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Grid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ColumnDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ShapePath));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Rectangle));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Ellipse));

        // The scrolling family: scroll bars, their parts and the thumb.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RowDefinition));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(RepeatButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Track));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Thumb));

        // The content and item families.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(StackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ItemsPresenter));

        // The expander and its header button.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DockPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToggleButton));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Popup));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(SystemDropShadowChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Canvas));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TickBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TabPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBlock));

        // The list view.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ListBoxChrome));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollBar));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollContentPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(GridViewHeaderRowPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(GridViewRowPresenter));

        // The tool bar.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBarPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ToolBarOverflowPanel));

        // The calendar and the date picker.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Button));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ContentControl));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(CalendarItem));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DatePickerTextBox));

        // The data grid.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(SelectiveScrollingGrid));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridColumnHeadersPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridColumnHeader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridCellsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridDetailsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridRowHeader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DataGridHeaderBorder));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Polygon));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Control));

        // The window and the pages.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(AdornerDecorator));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ResizeGrip));

        // The document viewer and the frame.
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(FrameworkElement));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(DocumentViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(FlowDocumentReader));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Menu));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Viewbox));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(MenuItem));
        SystemResources.RegisterThemeDictionary(AssemblyName, ResourceName, Create);
    }

    /// <summary>
    /// Builds the dictionary from the styles of the control families ported so far. As when BAML loads a theme dictionary, the entries are
    /// added in one initialization phase, so resource consumers are notified once rather than once per entry.
    /// </summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create()
    {
        var dictionary = new ResourceDictionary();
        dictionary.BeginInit();
        FocusVisualStyles.AddTo(dictionary);
        ButtonStyles.AddTo(dictionary);
        CheckBoxStyles.AddTo(dictionary);
        RadioButtonStyles.AddTo(dictionary);
        ContentStyles.AddTo(dictionary);
        ItemsStyles.AddTo(dictionary);
        ScrollBarStyles.AddTo(dictionary);
        SliderStyles.AddTo(dictionary);
        ToolTipStyles.AddTo(dictionary);
        GroupBoxStyles.AddTo(dictionary);
        ExpanderStyles.AddTo(dictionary);
        SeparatorStyles.AddTo(dictionary);
        StatusBarStyles.AddTo(dictionary);
        ListBoxStyles.AddTo(dictionary);
        TreeViewStyles.AddTo(dictionary);
        ComboBoxStyles.AddTo(dictionary);
        GridSplitterStyles.AddTo(dictionary);
        ProgressBarStyles.AddTo(dictionary);
        TextBoxStyles.AddTo(dictionary);
        TabStyles.AddTo(dictionary);
        MenuStyles.AddTo(dictionary);
        MenuItemStyles.AddTo(dictionary);
        HyperlinkStyles.AddTo(dictionary);
        RichTextBoxStyles.AddTo(dictionary);
        ToolBarStyles.AddTo(dictionary);
        ListViewStyles.AddTo(dictionary);
        CalendarStyles.AddTo(dictionary);
        DatePickerStyles.AddTo(dictionary);
        DataGridStyles.AddTo(dictionary);
        TextElementStyles.AddTo(dictionary);
        WindowStyles.AddTo(dictionary);
        DocumentViewerStyles.AddTo(dictionary);
        NavigationStyles.AddTo(dictionary);
        FrameStyles.AddTo(dictionary);
        NavigationWindowStyles.AddTo(dictionary);
        NavigationChromeStyles.AddTo(dictionary);
        dictionary.EndInit();
        return dictionary;
    }

    /// <summary>
    /// Registers the types whose properties the string paths of the bindings of this dictionary read, and whose dependency property owners the path lookup asks. The scroll viewer of a grid view reads
    /// TemplatedParent.View.Columns: the templated parent of the scroll viewer is the list view, whose view is the grid view.
    /// </summary>
    private static void RegisterBindingPaths()
    {
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ScrollViewer));
        RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(ScrollViewer));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ListView));
        RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(ListView));
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(GridView));
        RPF.RuntimeTypeRegistry.RegisterInitializer(typeof(GridView));
    }
}
