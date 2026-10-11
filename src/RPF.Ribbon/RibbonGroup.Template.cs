// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the group, which WPF reads from its theme dictionary: the template of a group that shows its controls and the template of a collapsed group.</content>
public partial class RibbonGroup
{
    /// <summary>The name of the border around the group.</summary>
    private const string GroupBorderName = "GroupBorder";

    /// <summary>The name of the grid that holds the parts of the group.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the line that separates the group from the next one.</summary>
    private const string SeparatorBorderName = "SeparatorBorder";

    /// <summary>The name of the line above the header.</summary>
    private const string LabelSeparatorBorderName = "LabelSeparatorBorder";

    /// <summary>The name of the border of the drop down of a collapsed group.</summary>
    private const string PopupBorderName = "PopupBorder";

    /// <summary>The name of the element that draws the shadow of the drop down.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The radius of the corners of the highlight and of the drop down.</summary>
    private const double Corner = 2;

    /// <summary>The height of the line that separates the group from the next one.</summary>
    private const double SeparatorHeight = 75;

    /// <summary>The smallest height of the row of the header.</summary>
    private const double HeaderRowMinHeight = 16;

    /// <summary>The height of the drop down of a group in the quick access toolbar.</summary>
    private const double QuickAccessToolBarPopupHeight = 91;

    /// <summary>The space the shadow takes on the right and below the drop down.</summary>
    private const double ShadowSize = 5;

    /// <summary>The largest height of the header of a group that shows its controls.</summary>
    private const double HeaderMaxHeight = 16;

    /// <summary>The largest height of the header in the drop down of a collapsed group.</summary>
    private const double PopupHeaderMaxHeight = 15;

    /// <summary>The number of rows of the grid of a group that shows its controls.</summary>
    private const int Rows = 3;

    /// <summary>The margin of the border around a group that shows its controls.</summary>
    private static readonly Thickness GroupBorderMargin = new(1, 2, 0, 0);

    /// <summary>The padding of the group, and of the border around its controls.</summary>
    private static readonly Thickness GroupPadding = new(3, 0, 3, 0);

    /// <summary>The margin of the controls of a group.</summary>
    private static readonly Thickness ItemsMargin = new(2, 1, 2, 0);

    /// <summary>The margin of the line above the header.</summary>
    private static readonly Thickness LabelSeparatorMargin = new(5, 1, 5, -1);

    /// <summary>The margin of the grid that holds the header, and of the header.</summary>
    private static readonly Thickness HeaderMargin = new(2, 0, 2, 0);

    /// <summary>The foreground of the header, and of a group that is disabled.</summary>
    private static readonly Brush DisabledForeground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0xFF, 0x9E, 0x9E, 0x9E));

    /// <summary>The color of the shadow of the drop down.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The background of the group while the mouse is over it: light in the middle, transparent at the sides.</summary>
    private static readonly Brush HotBackground = CreateHotBackground();

    /// <summary>Creates the default style: a transparent group with a separator on its right that takes its border brush from the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonGroup));
        style.Resources.Add(CollapsedToggleButtonStyleKey, CreateCollapsedToggleButtonStyle());
        style.Resources.Add(QuickAccessToolBarToggleButtonStyleKey, CreateQuickAccessToolBarToggleButtonStyle());
        style.Setters.Add(new Setter(MarginProperty, new Thickness(1)));
        style.Setters.Add(new Setter(PaddingProperty, GroupPadding));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.SelfBinding(RibbonProperty, BorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, HotBackground));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, Brushes.Transparent));
        TemplateTree.AddToolTipTiming(style);
        style.Triggers.Add(TemplateTree.CreateTrigger(IsCollapsedProperty, true, new Setter(TemplateProperty, CreateCollapsedTemplate())));
        return style;
    }

    /// <summary>Creates the brush of the highlight.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateHotBackground()
    {
        const double Middle = 0.5;
        var brush = new LinearGradientBrush { StartPoint = new(0, Middle), EndPoint = new(1, Middle) };
        brush.GradientStops.Add(new(Color.FromArgb(0x01, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), Middle));
        brush.GradientStops.Add(new(Color.FromArgb(0x01, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the template of a group that shows its controls, with the triggers for the disabled state and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonGroup)) { Factory = CreateTemplateTree };
        template.Triggers.Add(TemplateTree.CreateTrigger(IsEnabledProperty, false, new Setter(TextElement.ForegroundProperty, DisabledForeground, MainGridName)));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), MainGridName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, HotBackgroundBorderTemplatePartName),
            new Setter(VisibilityProperty, Visibility.Collapsed, SeparatorBorderName),
            new Setter(Border.BorderThicknessProperty, new Thickness(1), GroupBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, GroupBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), GroupBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), LabelSeparatorBorderName)));
        template.Triggers.Add(CreateDisabledHighContrastTrigger());
        return template;
    }

    /// <summary>Creates the trigger that shows the text of a disabled group in the gray text color in high contrast.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateDisabledHighContrastTrigger() =>
        TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (SystemParametersProxy.CreateHighContrastBinding(), true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), MainGridName));

    /// <summary>Builds the tree of the template of a group that shows its controls.</summary>
    /// <param name="owner">The group.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTemplateTree(Control owner)
    {
        var groupBorder = new Border { Margin = GroupBorderMargin };
        var names = TemplateTree.CreateNames(groupBorder);
        _ = TemplateTree.Named(names, GroupBorderName, groupBorder);
        TemplateTree.Bind(groupBorder, Border.BackgroundProperty, owner, BackgroundProperty);

        var mainGrid = TemplateTree.Named(names, MainGridName, new Grid());
        mainGrid.RowDefinitions.Add(new());
        mainGrid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        mainGrid.RowDefinitions.Add(new() { Height = GridLength.Auto, MinHeight = HeaderRowMinHeight });
        mainGrid.ColumnDefinitions.Add(new());
        mainGrid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        groupBorder.Child = mainGrid;

        var hot = TemplateTree.Named(names, HotBackgroundBorderTemplatePartName, new Border
        {
            Opacity = 0,
            CornerRadius = new(Corner),
            BorderThickness = new(1),
            SnapsToDevicePixels = true,
        });
        TemplateTree.Bind(hot, Border.BackgroundProperty, owner, MouseOverBackgroundProperty);
        TemplateTree.Bind(hot, Border.BorderBrushProperty, owner, MouseOverBorderBrushProperty);
        Grid.SetRowSpan(hot, Rows);
        _ = mainGrid.Children.Add(hot);

        var separator = TemplateTree.Named(names, SeparatorBorderName, new Border
        {
            Height = SeparatorHeight,
            Width = 1,
            VerticalAlignment = VerticalAlignment.Center,
            SnapsToDevicePixels = true,
        });
        TemplateTree.Bind(separator, Border.BackgroundProperty, owner, BorderBrushProperty);
        Grid.SetColumn(separator, 1);
        Grid.SetRowSpan(separator, Rows);
        _ = mainGrid.Children.Add(separator);

        _ = mainGrid.Children.Add(CreateItemsHost(names, ItemsMargin));
        var labelSeparator = TemplateTree.Named(names, LabelSeparatorBorderName, new Border { Height = 1, Margin = LabelSeparatorMargin });
        Grid.SetRow(labelSeparator, 1);
        _ = mainGrid.Children.Add(labelSeparator);
        _ = mainGrid.Children.Add(CreateHeaderHost(names, HeaderMaxHeight, Rows - 1, HeaderMargin));
        return groupBorder;
    }

    /// <summary>Builds the border that holds the items presenter and the presenter of the content of a template size definition.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="margin">The margin of the border.</param>
    /// <returns>The border.</returns>
    private static Border CreateItemsHost(NameScope names, Thickness margin)
    {
        var host = new Border { Margin = margin, Padding = GroupPadding };
        host.Child = CreateItemsAndTemplateContent(names);
        return host;
    }

    /// <summary>Builds the grid with the items presenter and the content control of a template size definition.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateItemsAndTemplateContent(NameScope names)
    {
        var grid = new Grid();
        _ = grid.Children.Add(TemplateTree.Named(names, ItemsPresenterTemplatePartName, new ItemsPresenter()));
        var templateContent = TemplateTree.Named(names, TemplateContentControlTemplatePartName, new ContentControl { Focusable = false });
        templateContent.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        _ = grid.Children.Add(templateContent);
        return grid;
    }

    /// <summary>Builds the grid with the presenter of the header.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="maxHeight">The largest height of the header.</param>
    /// <param name="row">The row of the grid of the group the header is in.</param>
    /// <param name="gridMargin">The margin of the grid that holds the header.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateHeaderHost(NameScope names, double maxHeight, int row, Thickness gridMargin)
    {
        var grid = new Grid { Margin = gridMargin };
        Grid.SetRow(grid, row);
        var presenter = TemplateTree.Named(names, HeaderContentPresenterTemplatePartName, new ContentPresenter
        {
            Margin = HeaderMargin,
            MaxHeight = maxHeight,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        });
        presenter.SetTemplateValue(TextElement.ForegroundProperty, DisabledForeground);
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, TemplateTree.TemplatedParentBinding(HeaderProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentTemplateProperty, TemplateTree.TemplatedParentBinding(HeaderTemplateProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentTemplateSelectorProperty, TemplateTree.TemplatedParentBinding(HeaderTemplateSelectorProperty));
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentStringFormatProperty, TemplateTree.TemplatedParentBinding(HeaderStringFormatProperty));
        _ = grid.Children.Add(presenter);
        return grid;
    }
}
