// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the category, which WPF reads from its theme dictionary.</content>
public partial class RibbonGalleryCategory
{
    /// <summary>The name of the grid around the header and the items.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border around the header.</summary>
    private const string HeaderBorderName = "HeaderBorder";

    /// <summary>The radius of the corners of the border of the header.</summary>
    private const double Corner = 2;

    /// <summary>The row of the items.</summary>
    private const int ItemsRow = 1;

    /// <summary>The background of the header.</summary>
    private static readonly Brush HeaderBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x0C, 0x00, 0x00, 0x00));

    /// <summary>The foreground of a disabled category.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>Creates the default style: a header with a light background over items that are laid out by the items panel of the gallery.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonGalleryCategory));
        style.Setters.Add(new Setter(BackgroundProperty, HeaderBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, default(Thickness)));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, CreateItemsControlBinding(HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, CreateItemsControlBinding(VerticalContentAlignmentProperty)));
        var itemsPanel = new ItemsPanelTemplate { StandaloneFactory = static () => new Primitives.RibbonGalleryItemsPanel() };
        itemsPanel.Seal();
        style.Setters.Add(new Setter(ItemsPanelProperty, itemsPanel));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates a binding to a property of the nearest items control above the element the binding is evaluated for.</summary>
    /// <param name="property">The property of the items control.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateItemsControlBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1), Path = new(property) };

    /// <summary>Creates the default template with the triggers for the disabled state and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonGalleryCategory)) { Factory = CreateTemplateTree };
        template.Triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), HeaderBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), HeaderBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), HeaderBorderName)));
        template.Triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName)));
        return template;
    }

    /// <summary>Builds the tree of the default template: the header in a border above the items.</summary>
    /// <param name="owner">The category.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        mainGrid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        mainGrid.RowDefinitions.Add(new());

        var headerBorder = TemplateTree.Named(names, HeaderBorderName, new Border());
        headerBorder.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(headerBorder, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(headerBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        TemplateTree.Bind(headerBorder, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(headerBorder, Border.PaddingProperty, owner, PaddingProperty);
        TemplateTree.Bind(headerBorder, VisibilityProperty, owner, HeaderVisibilityProperty);

        var header = TemplateTree.Named(names, HeaderPresenterName, new ContentPresenter());
        TemplateTree.Bind(header, ContentControl.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(header, ContentControl.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(header, ContentControl.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(header, ContentControl.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        TemplateTree.Bind(header, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        TemplateTree.Bind(header, SnapsToDevicePixelsProperty, owner, SnapsToDevicePixelsProperty);
        headerBorder.Child = header;
        _ = mainGrid.Children.Add(headerBorder);

        var itemsHost = TemplateTree.Named(names, ItemsHostName, new ItemsPresenter());
        Grid.SetRow(itemsHost, ItemsRow);
        _ = mainGrid.Children.Add(itemsHost);
        return mainGrid;
    }
}
