// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Windows.Themes;
using static System.Windows.Controls.Ribbon.RibbonApplicationMenuParts;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the item, which WPF reads from its theme dictionary: one template for each level.</content>
public partial class RibbonApplicationMenuItem
{
    /// <summary>The name of the grid that holds the whole item of the second and third level, which sets the foreground of its text.</summary>
    private const string MainGridName = "MainGrid";

    /// <summary>The name of the border around the item.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the arrow that shows the item has a submenu.</summary>
    private const string ArrowName = "Arrow";

    /// <summary>The index of the column of the arrow of an item of the first and the second level.</summary>
    private const int ArrowColumn = 2;

    /// <summary>The index of the column of the arrow of an item of the third level, which is past the last column, so the arrow is in the last.</summary>
    private const int SubArrowColumn = 5;

    /// <summary>The index of the column of the header of an item of the third level.</summary>
    private const int SubHeaderColumn = 2;

    /// <summary>The converter that shows the arrow while the item has items.</summary>
    private static readonly BooleanToVisibilityConverter HasItemsToVisibility = new();

    /// <summary>The padding of the header.</summary>
    private static readonly Thickness ItemPadding = new(3, 2, 3, 2);

    /// <summary>The margin of the arrow of an item of the third level.</summary>
    private static readonly Thickness SubArrowMargin = new(4, 0, 0, 0);

    /// <summary>Creates the default style: a transparent item whose templates take the colors of the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonApplicationMenuItem));
        RibbonResizeThumbStyles.AddTo(style.Resources);
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, CreateItemsControlBinding(HorizontalContentAlignmentProperty)));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, CreateItemsControlBinding(VerticalContentAlignmentProperty)));
        style.Setters.Add(new Setter(BackgroundProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderBrushProperty, Brushes.Transparent));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(PaddingProperty, ItemPadding));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBorderBrushProperty)));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, TemplateTree.RibbonValue(Ribbon.MouseOverBackgroundProperty)));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.PressedBorderBrushProperty)));
        style.Setters.Add(new Setter(PressedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.PressedBackgroundProperty)));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.CheckedBorderBrushProperty)));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.CheckedBackgroundProperty)));

        // The focused brushes are used when the control is added to the quick access tool bar.
        style.Setters.Add(new Setter(RibbonControlService.FocusedBorderBrushProperty, TemplateTree.RibbonValue(Ribbon.FocusedBorderBrushProperty)));
        style.Setters.Add(new Setter(RibbonControlService.FocusedBackgroundProperty, TemplateTree.RibbonValue(Ribbon.FocusedBackgroundProperty)));
        TemplateTree.AddToolTipTiming(style);
        style.Setters.Add(new Setter(TemplateProperty, CreateTemplate(RibbonApplicationMenuItemLevel.Top)));
        style.Triggers.Add(TemplateTree.CreateTrigger(LevelProperty, RibbonApplicationMenuItemLevel.Middle, new Setter(TemplateProperty, CreateTemplate(RibbonApplicationMenuItemLevel.Middle))));
        style.Triggers.Add(TemplateTree.CreateTrigger(LevelProperty, RibbonApplicationMenuItemLevel.Sub, new Setter(TemplateProperty, CreateTemplate(RibbonApplicationMenuItemLevel.Sub))));
        return style;
    }

    /// <summary>Creates the template of a level with its triggers for scrolling, galleries, resizing, states and high contrast.</summary>
    /// <param name="level">The level.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(RibbonApplicationMenuItemLevel level)
    {
        var isTop = level == RibbonApplicationMenuItemLevel.Top;
        var template = new ControlTemplate(typeof(RibbonApplicationMenuItem))
        {
            Factory = level switch
            {
                RibbonApplicationMenuItemLevel.Top => CreateTopTemplateTree,
                RibbonApplicationMenuItemLevel.Middle => CreateMiddleTemplateTree,
                _ => CreateSubTemplateTree,
            },
        };

        // The text of the item of the first level has the foreground of its border, the text of the others the foreground of the grid around them.
        var foregroundTarget = isTop ? BorderName : MainGridName;
        AddDropDownTriggers(template.Triggers, !isTop, !isTop);
        AddImageTriggers(template.Triggers);
        AddPopupTriggers(template.Triggers);
        AddStateTriggers(template.Triggers, foregroundTarget);
        AddHighContrastTriggers(template.Triggers, foregroundTarget, !isTop);
        return template;
    }

    /// <summary>Adds the triggers for the image, the arrow and the check mark.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    private static void AddImageTriggers(TriggerCollection triggers)
    {
        triggers.Add(TemplateTree.CreateTrigger(ImageSourceProperty, null, new Setter(VisibilityProperty, Visibility.Collapsed, ImageName)));
        triggers.Add(TemplateTree.CreateTrigger(IsCheckableProperty, true, new Setter(VisibilityProperty, Visibility.Hidden, ArrowName)));
        triggers.Add(TemplateTree.CreateTrigger(
            IsCheckedProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkName),
            new Setter(VisibilityProperty, Visibility.Visible, CheckMarkBorderName),
            new Setter(VisibilityProperty, Visibility.Hidden, ImageName)));
    }

    /// <summary>Adds the triggers for the states of the item.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="foregroundTarget">The name of the element that sets the foreground of the text.</param>
    private static void AddStateTriggers(TriggerCollection triggers, string foregroundTarget)
    {
        triggers.Add(CreateStateTrigger(IsHighlightedProperty, MouseOverBackgroundProperty, MouseOverBorderBrushProperty));
        triggers.Add(CreateStateTrigger(IsPressedProperty, PressedBackgroundProperty, PressedBorderBrushProperty));
        triggers.Add(TemplateTree.CreateTrigger(
            IsEnabledProperty,
            false,
            new Setter(OpacityProperty, DisabledOpacity, ImageName),
            new Setter(OpacityProperty, DisabledOpacity, CheckMarkBorderName),
            new Setter(OpacityProperty, DisabledOpacity, ArrowName),
            new Setter(TextElement.ForegroundProperty, DisabledForeground, foregroundTarget)));
    }

    /// <summary>Adds the triggers for high contrast, which replace the colors of the ribbon with the colors of the system.</summary>
    /// <param name="triggers">The triggers of the template.</param>
    /// <param name="foregroundTarget">The name of the element that sets the foreground of the text.</param>
    /// <param name="hasScrollViewerForeground">True when the high contrast foreground is also given to the scroll viewer of the submenu.</param>
    private static void AddHighContrastTriggers(TriggerCollection triggers, string foregroundTarget, bool hasScrollViewerForeground)
    {
        var setters = new List<Setter>
        {
            new(VisibilityProperty, Visibility.Collapsed, BackgroundCanvasName),
            new(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), foregroundTarget),
            new(Border.CornerRadiusProperty, default(CornerRadius), BorderName),
            new(Border.BackgroundProperty, Brushes.Transparent, BorderName),
            new(Border.BorderBrushProperty, Brushes.Transparent, BorderName),
            new(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), ArrowName),
            new(Shape.FillProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey), CheckMarkName),
            new(Shapes.Path.DataProperty, HighContrastCheckMarkGeometry, CheckMarkName),
            new(Border.CornerRadiusProperty, default(CornerRadius), CheckMarkBorderName),
            new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), CheckMarkBorderName),
            new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.WindowFrameBrushKey), CheckMarkBorderName),
            new(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName),
            new(Popup.PopupAnimationProperty, PopupAnimation.None, PopupTemplatePartName),
            new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), PopupBorderName),
            new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), PopupBorderName),
            new(Border.BackgroundProperty, Brushes.Transparent, PopupOverlayBorderName),
            new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), PopupOverlayBorderName),
        };
        if (hasScrollViewerForeground)
        {
            setters.Add(new(ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), SubMenuScrollViewerTemplatePartName));
        }

        setters.Add(new(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey), ResizeControlName));
        setters.Add(new(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.MenuBrushKey), ResizeControlName));
        triggers.Add(TemplateTree.CreateHighContrastTrigger([.. setters]));
        var highContrast = SystemParametersProxy.CreateHighContrastBinding();
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsHighlightedProperty), true), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), foregroundTarget),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), BorderName),
            new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), ArrowName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsPressedProperty), true), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), foregroundTarget),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey), BorderName)));
        triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(TemplateTree.SelfBinding(IsEnabledProperty), false), (highContrast, true)],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey), foregroundTarget)));
    }

    /// <summary>Creates the trigger that gives the item the colors of a state.</summary>
    /// <param name="state">The property of the state.</param>
    /// <param name="background">The property of the background of the state.</param>
    /// <param name="borderBrush">The property of the border brush of the state.</param>
    /// <returns>The trigger.</returns>
    private static Trigger CreateStateTrigger(DependencyProperty state, DependencyProperty background, DependencyProperty borderBrush) =>
        TemplateTree.CreateTrigger(
            state,
            true,
            new Setter(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(background), BorderName),
            new Setter(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(borderBrush), BorderName));

    /// <summary>Creates a binding to a property of the nearest items control above the item.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateItemsControlBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(ItemsControl), 1), Path = new(property) };

    /// <summary>Builds the tree of the template of the first level: a border around the columns and the popup.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Border CreateTopTemplateTree(Control owner)
    {
        var border = new Border { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(border);
        ConfigureBorder(owner, names, border);
        var grid = CreateColumns(owner, names, RibbonApplicationMenuItemLevel.Top);
        _ = grid.Children.Add(CreatePopup(owner, names, grid, new(true, false, false, true, true)));
        border.Child = grid;
        return border;
    }

    /// <summary>Builds the tree of the template of the second level: a grid with the border around the columns, and the popup.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateMiddleTemplateTree(Control owner) => CreateLowerTemplateTree(owner, RibbonApplicationMenuItemLevel.Middle, true);

    /// <summary>Builds the tree of the template of the third level, which has more columns and a smaller image.</summary>
    /// <param name="owner">The item.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateSubTemplateTree(Control owner) => CreateLowerTemplateTree(owner, RibbonApplicationMenuItemLevel.Sub, false);

    /// <summary>Builds the tree of the template of the second and third level.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="level">The level.</param>
    /// <param name="isHorizontalDisabled">True when the scroll viewer of the submenu has no horizontal scroll bar.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateLowerTemplateTree(Control owner, RibbonApplicationMenuItemLevel level, bool isHorizontalDisabled)
    {
        var mainGrid = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(mainGrid);
        _ = TemplateTree.Named(names, MainGridName, mainGrid);
        var border = new Border();
        ConfigureBorder(owner, names, border);
        border.Child = CreateColumns(owner, names, level);
        _ = mainGrid.Children.Add(border);
        _ = mainGrid.Children.Add(CreatePopup(owner, names, mainGrid, new(false, false, true, true, isHorizontalDisabled)));
        return mainGrid;
    }

    /// <summary>Names the border around the item and gives it the background, the border and the rounded corners of the item.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="border">The border.</param>
    private static void ConfigureBorder(Control owner, NameScope names, Border border)
    {
        _ = TemplateTree.Named(names, BorderName, border);
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(Corner));
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
    }

    /// <summary>Builds the grid with the columns of a level: the image and the check mark, the header and the arrow.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="level">The level.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateColumns(Control owner, NameScope names, RibbonApplicationMenuItemLevel level)
    {
        var isSub = level == RibbonApplicationMenuItemLevel.Sub;
        var grid = new Grid { Margin = new(1) };
        AddLevelColumns(grid, level);
        _ = grid.Children.Add(CreateImage(owner, names, !isSub));
        _ = grid.Children.Add(CreateCheckMarkBorder(owner, names, !isSub));
        _ = grid.Children.Add(CreateHeaderPresenter(owner, isSub ? SubHeaderColumn : 1));
        _ = grid.Children.Add(CreateArrow(owner, names, level));
        return grid;
    }

    /// <summary>Builds the presenter of the header.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="column">The column of the presenter.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter CreateHeaderPresenter(Control owner, int column)
    {
        var presenter = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, RecognizesAccessKey = true };
        Grid.SetColumn(presenter, column);
        TemplateTree.Bind(presenter, MarginProperty, owner, PaddingProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, HeaderProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, HeaderTemplateProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateSelectorProperty, owner, HeaderTemplateSelectorProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentStringFormatProperty, owner, HeaderStringFormatProperty);
        return presenter;
    }

    /// <summary>Builds the arrow that shows the item has a submenu.</summary>
    /// <param name="owner">The item.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="level">The level.</param>
    /// <returns>The arrow.</returns>
    private static Shapes.Path CreateArrow(Control owner, NameScope names, RibbonApplicationMenuItemLevel level)
    {
        var arrow = TemplateTree.Named(names, ArrowName, new Shapes.Path { VerticalAlignment = VerticalAlignment.Center, Data = ArrowGeometry });
        if (level == RibbonApplicationMenuItemLevel.Sub)
        {
            arrow.Margin = SubArrowMargin;
            Grid.SetColumn(arrow, SubArrowColumn);
        }
        else
        {
            arrow.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(arrow, ArrowColumn);
        }

        _ = arrow.SetTemplateBinding(VisibilityProperty, new Binding { Source = owner, Path = new(HasItemsProperty), Converter = HasItemsToVisibility, Mode = BindingMode.OneWay });
        TemplateTree.Bind(arrow, Shape.FillProperty, owner, ForegroundProperty);
        return arrow;
    }
}
