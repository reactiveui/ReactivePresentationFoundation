// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the tree of the default template of the ribbon and the trigger of its high contrast colors.</content>
public partial class Ribbon
{
    /// <summary>The number of rows of the grid of the template.</summary>
    private const int TemplateRows = 4;

    /// <summary>The row of the tab headers and the popup.</summary>
    private const int HeadersRow = 1;

    /// <summary>The row of the groups.</summary>
    private const int GroupsRow = 2;

    /// <summary>The row of the quick access toolbar below the ribbon.</summary>
    private const int QatBottomRow = 3;

    /// <summary>The number of columns of the grid of the template.</summary>
    private const int TemplateColumns = 3;

    /// <summary>The column of the tab headers.</summary>
    private const int TabHeadersColumn = 1;

    /// <summary>The column of the help pane and of the right edge.</summary>
    private const int LastColumn = 2;

    /// <summary>The smallest width of the title.</summary>
    private const double TitleMinWidth = 75;

    /// <summary>The width of the lines beside the quick access toolbar.</summary>
    private const double QatBorderWidth = 3;

    /// <summary>The radius of the lower corners of the lines beside the quick access toolbar.</summary>
    private const double QatBorderCorner = 2;

    /// <summary>The space the shadow of the popup takes at the right and the bottom.</summary>
    private const double ShadowSize = 5;

    /// <summary>The horizontal margin of the title.</summary>
    private const double TitleMarginSize = 3;

    /// <summary>The bottom thickness of the lines beside the quick access toolbar.</summary>
    private const double QatBorderBottom = 0.9;

    /// <summary>The radius of the blur of the glow around the title.</summary>
    private const double TitleGlowRadius = 5;

    /// <summary>The margin of the title bar elements: the quick access toolbar.</summary>
    private static readonly Thickness AeroQatMargin = new(0, -3, 0, 0);

    /// <summary>The margin of the line left of the quick access toolbar in Aero.</summary>
    private static readonly Thickness AeroLeftBorderMargin = new(3, 3, 0, 5);

    /// <summary>The margin of the line right of the quick access toolbar in Aero.</summary>
    private static readonly Thickness AeroRightBorderMargin = new(0, 3, 1, 5);

    /// <summary>The background of the lines beside the quick access toolbar in Aero.</summary>
    private static readonly Brush AeroBorderBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x81, 0x44, 0x44, 0x44));

    /// <summary>The border brush of the lines beside the quick access toolbar in Aero.</summary>
    private static readonly Brush AeroBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x69, 0xEE, 0xEE, 0xEE));

    /// <summary>The background of the lines beside the quick access toolbar.</summary>
    private static readonly Brush QatBorderBackground = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x77, 0x22, 0x22, 0x22));

    /// <summary>The border brush of the lines beside the quick access toolbar.</summary>
    private static readonly Brush QatBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x66, 0xCC, 0xCC, 0xCC));

    /// <summary>The margin of the line left of the quick access toolbar.</summary>
    private static readonly Thickness QatLeftBorderMargin = new(8, 2, 0, 2);

    /// <summary>The margin of the line right of the quick access toolbar.</summary>
    private static readonly Thickness QatRightBorderMargin = new(0, 2, 1, 2);

    /// <summary>The thickness of the lines beside the quick access toolbar.</summary>
    private static readonly Thickness QatBorderThickness = new(1, 0, 1, QatBorderBottom);

    /// <summary>The corners of the lines beside the quick access toolbar.</summary>
    private static readonly CornerRadius QatBorderCorners = new(0, 0, QatBorderCorner, QatBorderCorner);

    /// <summary>The margin of the title.</summary>
    private static readonly Thickness TitleMargin = new(TitleMarginSize, 0, TitleMarginSize, 0);

    /// <summary>The thickness of the border around the groups.</summary>
    private static readonly Thickness GroupsBorderThickness = new(1, 0, 1, 1);

    /// <summary>The margin of the line of light below the groups.</summary>
    private static readonly Thickness LightLineMargin = new(0, 0, 0, 1);

    /// <summary>The margin of the popup of a minimized ribbon around its content.</summary>
    private static readonly Thickness PopupContentMargin = new(0, 1, 0, 0);

    /// <summary>The margin of the shadow of the popup.</summary>
    private static readonly Thickness ShadowMargin = new(0, 0, ShadowSize, ShadowSize);

    /// <summary>The margin of the space that keeps the title away from the buttons of the window.</summary>
    private static readonly Thickness WindowButtonMargin = new(3, 0, 0, 0);

    /// <summary>The margin of the space that keeps the title away from the icon of the window.</summary>
    private static readonly Thickness WindowIconMargin = new(0, 0, 3, 0);

    /// <summary>The margin of the tab headers.</summary>
    private static readonly Thickness TabHeadersMargin = new(1, 1, 1, 0);

    /// <summary>The margin of the line left of the quick access toolbar in high contrast.</summary>
    private static readonly Thickness HighContrastLeftBorderMargin = new(10, 1, 2, 2);

    /// <summary>The margin of the line right of the quick access toolbar in high contrast.</summary>
    private static readonly Thickness HighContrastRightBorderMargin = new(0, 1, 2, 2);

    /// <summary>Creates the trigger that draws the ribbon with the colors of the system while the desktop uses high contrast.</summary>
    /// <returns>The trigger.</returns>
    private static DataTrigger CreateHighContrastTrigger() =>
        TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), BackgroundBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), BackgroundBorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, GroupsBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), GroupsBorderName),
            new Setter(HeightProperty, HighContrastGroupsHeight, GroupsBorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), QatBottomHostName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, TitleBarBackgroundName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), TitleBarBackgroundName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), CollapsedPopupBackgroundBorderName),
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, ItemsPresenterPopupTemplateName),
            new Setter(MarginProperty, HighContrastLeftBorderMargin, QatTopHostLeftBorderName),
            new Setter(WidthProperty, 1.0, QatTopHostLeftBorderName),
            new Setter(Border.BorderThicknessProperty, default(Thickness), QatTopHostLeftBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), QatTopHostLeftBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), QatTopHostLeftBorderName),
            new Setter(MarginProperty, HighContrastRightBorderMargin, QatTopHostRightBorderName),
            new Setter(WidthProperty, 1.0, QatTopHostRightBorderName),
            new Setter(Border.BorderThicknessProperty, default(Thickness), QatTopHostRightBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), QatTopHostRightBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), QatTopHostRightBorderName));

    /// <summary>Builds the tree of the default template: the background, the popup of a minimized ribbon, the groups, the title bar, the tab headers and the help pane.</summary>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var root = new Grid { SnapsToDevicePixels = true };
        var names = TemplateTree.CreateNames(root);
        for (var column = 0; column < TemplateColumns; column++)
        {
            root.ColumnDefinitions.Add(new() { Width = column == TabHeadersColumn ? new(1, GridUnitType.Star) : GridLength.Auto });
        }

        for (var row = 0; row < TemplateRows; row++)
        {
            root.RowDefinitions.Add(new() { Height = GridLength.Auto });
        }

        _ = root.Children.Add(CreateBackgroundBorder(names, owner));
        _ = root.Children.Add(CreatePopupHost(names, owner));
        _ = root.Children.Add(CreateGroupsHost(names, owner));
        _ = root.Children.Add(CreateQatBottomHost(names, owner));
        _ = root.Children.Add(CreateTitleBarBackground(names, owner));
        _ = root.Children.Add(CreateTitleBar(names, owner));
        _ = root.Children.Add(CreateApplicationMenuHost(names, owner));
        _ = root.Children.Add(CreateTabHeaders(names));
        _ = root.Children.Add(CreateHelpPane(names, owner));
        return root;
    }

    /// <summary>Builds the border that draws the background of the ribbon below the tab headers.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The border.</returns>
    private static Border CreateBackgroundBorder(NameScope names, Control owner)
    {
        var border = TemplateTree.Named(names, BackgroundBorderName, new Border());
        border.SetTemplateValue(Grid.RowProperty, HeadersRow);
        border.SetTemplateValue(Grid.RowSpanProperty, TemplateRows - 1);
        Grid.SetColumnSpan(border, TemplateColumns);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        return border;
    }

    /// <summary>Builds the border that holds the popup that shows the groups while the ribbon is minimized.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The border.</returns>
    private static Border CreatePopupHost(NameScope names, Control owner)
    {
        var host = new Border();
        Grid.SetRow(host, HeadersRow);
        Grid.SetColumnSpan(host, TemplateColumns);
        var popup = TemplateTree.Named(names, ItemsPresenterPopupTemplateName, new Popup { AllowsTransparency = true, PlacementTarget = host });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, new Binding { Source = owner, Path = new(IsDropDownOpenProperty), Mode = BindingMode.TwoWay });
        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome { Focusable = true, FocusVisualStyle = null, Margin = ShadowMargin });
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        var border = TemplateTree.Named(names, CollapsedPopupBackgroundBorderName, new Border());
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        var content = TemplateTree.Named(names, PopupItemsPresenterHostName, new ContentControl { Margin = PopupContentMargin, Focusable = false });
        KeyboardNavigation.SetTabNavigation(content, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(content, KeyboardNavigationMode.Cycle);
        border.Child = content;
        shadow.Child = border;
        popup.Child = shadow;
        host.Child = popup;
        return host;
    }

    /// <summary>Builds the content control that hosts the groups below the tab headers, with the groups in a border.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The content control.</returns>
    private static ContentControl CreateGroupsHost(NameScope names, Control owner)
    {
        var host = TemplateTree.Named(names, MainItemsPresenterHostName, new ContentControl { Focusable = false });
        Grid.SetRow(host, GroupsRow);
        Grid.SetColumnSpan(host, TemplateColumns);
        var groupsBorder = TemplateTree.Named(names, GroupsBorderName, new Border { BorderThickness = GroupsBorderThickness, SnapsToDevicePixels = true });
        groupsBorder.SetTemplateValue(Border.BackgroundProperty, LightGradient);
        groupsBorder.SetTemplateValue(HeightProperty, GroupsHeight);
        TemplateTree.Bind(groupsBorder, Border.BorderBrushProperty, owner, BorderBrushProperty);
        var itemsPresenter = TemplateTree.Named(names, ItemsPresenterTemplateName, new ItemsPresenter());
        groupsBorder.Child = new Border { BorderThickness = BottomLine, Margin = LightLineMargin, BorderBrush = LightLine, SnapsToDevicePixels = true, Child = itemsPresenter };
        host.SetTemplateValue(ContentControl.ContentProperty, groupsBorder);
        return host;
    }

    /// <summary>Builds the border that hosts the quick access toolbar below the ribbon.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The border.</returns>
    private static Border CreateQatBottomHost(NameScope names, Control owner)
    {
        var border = TemplateTree.Named(names, QatBottomHostName, new Border());
        Grid.SetRow(border, QatBottomRow);
        Grid.SetColumnSpan(border, TemplateColumns);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        border.Child = TemplateTree.Named(
            names,
            QatBottomHostContentPresenterName,
            new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = true });
        return border;
    }

    /// <summary>Builds the border that draws the background of the title bar, which shows while the ribbon is not hosted in a ribbon window.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The border.</returns>
    private static Border CreateTitleBarBackground(NameScope names, Control owner)
    {
        var border = TemplateTree.Named(names, TitleBarBackgroundName, new Border { BorderThickness = BottomLine });
        Grid.SetColumnSpan(border, TemplateColumns);
        border.SetTemplateValue(Border.BackgroundProperty, LightGradient);
        border.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        return border;
    }

    /// <summary>Builds the title bar: spaces for the buttons and the icon of the window, and the panel with the quick access toolbar, the title and the contextual tab groups.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The dock panel.</returns>
    private static DockPanel CreateTitleBar(NameScope names, Control owner)
    {
        var dock = new DockPanel { LastChildFill = true };
        Grid.SetColumnSpan(dock, TemplateColumns);
        _ = dock.SetTemplateBinding(HeightProperty, CreateStaticBinding(nameof(SystemParameters.WindowCaptionHeight)));
        var buttons = TemplateTree.Named(names, WindowButtonPlaceHolderName, new ContentControl { IsHitTestVisible = false, Focusable = false, Margin = WindowButtonMargin });
        DockPanel.SetDock(buttons, Dock.Right);
        _ = buttons.SetTemplateBinding(WidthProperty, CreateStaticBinding(nameof(SystemParameters.WindowCaptionButtonWidth)));
        _ = buttons.SetTemplateBinding(VisibilityProperty, new Binding { Source = owner, Path = new(IsHostedInRibbonWindowProperty), Converter = HostedToVisibility, Mode = BindingMode.OneWay });
        _ = dock.Children.Add(buttons);
        var icon = TemplateTree.Named(names, WindowIconPaddingName, new ContentControl { IsHitTestVisible = false, Focusable = false, Margin = WindowIconMargin });
        DockPanel.SetDock(icon, Dock.Left);
        _ = icon.SetTemplateBinding(WidthProperty, CreateStaticBinding(nameof(SystemParameters.SmallIconWidth)));
        _ = dock.Children.Add(icon);
        _ = dock.Children.Add(CreateTitlePanel(names, owner));
        return dock;
    }

    /// <summary>Builds the panel of the title bar that lays out the quick access toolbar, the title and the headers of the contextual tab groups.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The panel.</returns>
    private static RibbonTitlePanel CreateTitlePanel(NameScope names, Control owner)
    {
        var panel = TemplateTree.Named(names, TitlePanelTemplateName, new RibbonTitlePanel());
        _ = panel.Children.Add(CreateQatTopHost(names, owner));
        _ = panel.Children.Add(CreateTitleHost(names, owner));
        var groups = TemplateTree.Named(
            names,
            ContextualTabGroupItemsControlTemplateName,
            new RibbonContextualTabGroupItemsControl { IsHitTestVisible = true, HorizontalAlignment = HorizontalAlignment.Center });
        WindowChrome.SetIsHitTestVisibleInChrome(groups, true);
        _ = panel.Children.Add(groups);
        return panel;
    }

    /// <summary>Builds the grid that hosts the quick access toolbar in the title bar, with a line on each side.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateQatTopHost(NameScope names, Control owner)
    {
        var host = TemplateTree.Named(names, QatHostTemplateName, new Grid());
        host.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        host.ColumnDefinitions.Add(new());
        host.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        var left = TemplateTree.Named(names, QatTopHostLeftBorderName, CreateQatBorder(QatLeftBorderMargin));
        _ = host.Children.Add(left);
        var content = TemplateTree.Named(names, QatTopHostContentPresenterName, new ContentPresenter { IsHitTestVisible = true });
        Grid.SetColumn(content, 1);
        _ = content.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(QuickAccessToolBarProperty), Mode = BindingMode.OneWay });
        _ = host.Children.Add(content);
        var right = TemplateTree.Named(names, QatTopHostRightBorderName, CreateQatBorder(QatRightBorderMargin));
        Grid.SetColumn(right, LastColumn);
        _ = host.Children.Add(right);
        return host;
    }

    /// <summary>Builds a line beside the quick access toolbar in the title bar.</summary>
    /// <param name="margin">The margin of the line.</param>
    /// <returns>The border.</returns>
    private static Border CreateQatBorder(Thickness margin)
    {
        // The triggers of the template replace these values, which is why they are not local values.
        var border = new Border();
        border.SetTemplateValue(WidthProperty, QatBorderWidth);
        border.SetTemplateValue(MarginProperty, margin);
        border.SetTemplateValue(Border.BackgroundProperty, QatBorderBackground);
        border.SetTemplateValue(Border.BorderBrushProperty, QatBorderBrush);
        border.SetTemplateValue(Border.BorderThicknessProperty, QatBorderThickness);
        border.SetTemplateValue(Border.CornerRadiusProperty, QatBorderCorners);
        return border;
    }

    /// <summary>Builds the presenter of the title, which shows a title that is text in the font of the caption of a window.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter CreateTitleHost(NameScope names, Control owner)
    {
        var host = TemplateTree.Named(names, TitleHostTemplateName, new ContentPresenter { Margin = TitleMargin, IsHitTestVisible = false });
        host.SetTemplateValue(MinWidthProperty, TitleMinWidth);
        host.Resources.Add(new DataTemplateKey(typeof(string)), CreateTitleTextTemplate());
        TemplateTree.Bind(host, ContentPresenter.ContentProperty, owner, TitleProperty);
        TemplateTree.Bind(host, ContentPresenter.ContentTemplateProperty, owner, TitleTemplateProperty);
        TemplateTree.Bind(host, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        _ = host.SetTemplateBinding(MinHeightProperty, CreateStaticBinding(nameof(SystemParameters.WindowCaptionHeight)));
        host.SetTemplateResourceReference(TextBlock.FontSizeProperty, SystemFonts.CaptionFontSizeKey);
        host.SetTemplateResourceReference(TextBlock.FontFamilyProperty, SystemFonts.CaptionFontFamilyKey);
        host.SetTemplateResourceReference(TextBlock.FontWeightProperty, SystemFonts.CaptionFontWeightKey);
        host.SetTemplateResourceReference(TextElement.ForegroundProperty, SystemColors.ActiveCaptionTextBrushKey);
        return host;
    }

    /// <summary>Builds the border that hosts the application menu.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter CreateApplicationMenuHost(NameScope names, Control owner)
    {
        var presenter = TemplateTree.Named(names, ApplicationMenuName, new ContentPresenter { VerticalAlignment = VerticalAlignment.Top });
        Grid.SetRow(presenter, HeadersRow);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, ApplicationMenuProperty);
        return presenter;
    }

    /// <summary>Builds the items control that shows the headers of the tabs.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The items control.</returns>
    private static RibbonTabHeaderItemsControl CreateTabHeaders(NameScope names)
    {
        var headers = TemplateTree.Named(names, TabHeaderItemsControlTemplateName, new RibbonTabHeaderItemsControl
        {
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = TabHeadersMargin,
        });
        Grid.SetRow(headers, HeadersRow);
        Grid.SetColumn(headers, TabHeadersColumn);
        return headers;
    }

    /// <summary>Builds the presenter of the help pane, which appears to the right of the tab headers.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="owner">The ribbon.</param>
    /// <returns>The presenter.</returns>
    private static ContentPresenter CreateHelpPane(NameScope names, Control owner)
    {
        var presenter = TemplateTree.Named(
            names,
            HelpPaneTemplateName,
            new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top });
        Grid.SetRow(presenter, HeadersRow);
        Grid.SetColumn(presenter, LastColumn);
        TemplateTree.Bind(presenter, ContentPresenter.ContentProperty, owner, HelpPaneContentProperty);
        TemplateTree.Bind(presenter, ContentPresenter.ContentTemplateProperty, owner, HelpPaneContentTemplateProperty);
        return presenter;
    }

    /// <summary>
    /// Creates the template that shows a title that is text: a text block with an ellipsis, with the glow, margin and alignment of the theme. The glow
    /// shows in the glass of a ribbon window, the margin and alignment follow the theme and high contrast.
    /// </summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateTitleTextTemplate()
    {
        var template = new DataTemplate
        {
            DataType = typeof(string),
            Factory = static owner =>
            {
                // The triggers below are not evaluated for a data template yet, so the template has the values the theme gives a title without glass.
                var text = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
                var names = TemplateTree.CreateNames(text);
                _ = TemplateTree.Named(names, TitleTextBlockName, text);
                text.SetTemplateValue(MarginProperty, default(Thickness));
                text.SetTemplateValue(VerticalAlignmentProperty, VerticalAlignment.Center);
                _ = text.SetBinding(TextBlock.TextProperty, new Binding());
                return text;
            },
        };
        template.Triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [(CreateStaticBinding(nameof(SystemParameters.IsGlassEnabled)), true), (CreateRibbonBinding(IsHostedInRibbonWindowProperty), true)],
            new Setter(UIElement.EffectProperty, TitleGlow, TitleTextBlockName)));
        template.Triggers.Add(TemplateTree.CreateDataTrigger(
            CreateStaticBinding(nameof(SystemParameters.IsGlassEnabled)),
            false,
            new Setter(MarginProperty, default(Thickness), TitleTextBlockName),
            new Setter(VerticalAlignmentProperty, VerticalAlignment.Center, TitleTextBlockName)));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(new Setter(MarginProperty, HighContrastTitleTextMargin, TitleTextBlockName)));
        template.Triggers.Add(TemplateTree.CreateMultiDataTrigger(
            [
                (CreateStaticBinding(nameof(SystemParameters.UxThemeName)), AeroLiteThemeName),
                (CreateStaticBinding(nameof(SystemParameters.IsGlassEnabled)), false),
                (CreateRibbonBinding(IsHostedInRibbonWindowProperty), true),
                (CreateRibbonWindowBinding(Window.WindowStateProperty), WindowState.Normal),
            ],
            new Setter(MarginProperty, AeroLiteTitleTextMargin, TitleTextBlockName)));
        return template;
    }

    /// <summary>Creates the binding to a property of the ribbon an element is in.</summary>
    /// <param name="property">The property of the ribbon.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateRibbonBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Ribbon) }, Path = new(property) };
}
