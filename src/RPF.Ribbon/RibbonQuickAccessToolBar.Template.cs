// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Shell;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the toolbar, which WPF reads from its theme dictionary.</content>
public partial class RibbonQuickAccessToolBar
{
    /// <summary>The name of the grid that holds the overflow button, its arrows and the overflow popup.</summary>
    private const string OverflowButtonHostName = "OverflowButtonHost";

    /// <summary>The name of the presenter of the customize menu next to the controls of the toolbar.</summary>
    private const string MainCustomizeMenuHostName = "MainCustomizeMenuHost";

    /// <summary>The name of the presenter of the customize menu in the overflow popup.</summary>
    private const string OverflowCustomizeMenuHostName = "OverflowCustomizeMenuHost";

    /// <summary>The name of the border of the overflow popup.</summary>
    private const string PopupBorderName = "PopupBorder";

    /// <summary>The name of the element that draws the shadow of the overflow popup.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The key tip of the overflow button.</summary>
    private const string OverflowButtonKeyTip = "00";

    /// <summary>The column of the controls.</summary>
    private const int MainColumn = 0;

    /// <summary>The column of the customize menu and the overflow button.</summary>
    private const int LastColumn = 2;

    /// <summary>The width of the overflow button.</summary>
    private const double OverflowButtonWidth = 12;

    /// <summary>The width of the line between the controls and the customize menu.</summary>
    private const double SeparatorColumnWidth = 1;

    /// <summary>The radius of the blur of the glow of the toolbar.</summary>
    private const double GlowBlurRadius = 15;

    /// <summary>The width of the arrows on the overflow button.</summary>
    private const double ArrowsWidth = 7;

    /// <summary>The height of the arrows on the overflow button.</summary>
    private const double ArrowsHeight = 5;

    /// <summary>The radius of the corners of the overflow popup.</summary>
    private const double PopupCornerRadius = 2;

    /// <summary>The space the shadow takes on the right and below the overflow popup.</summary>
    private const double ShadowSize = 5;

    /// <summary>The margin of the toolbar in the ribbon.</summary>
    private static readonly Thickness DefaultMargin = new(3, -0.5, 3, -1.4);

    /// <summary>The margin of the toolbar in the ribbon while the desktop uses high contrast.</summary>
    private static readonly Thickness HighContrastMargin = new(4, 0, 6, 0);

    /// <summary>The margin of the controls while the toolbar is below the ribbon.</summary>
    private static readonly Thickness BottomMainPanelMargin = new(2, 0, 2, 0);

    /// <summary>The margin of the arrows on the overflow button.</summary>
    private static readonly Thickness ArrowsMargin = new(1, 0, 0, 0);

    /// <summary>The margin of the shadow of the overflow popup.</summary>
    private static readonly Thickness ShadowMargin = new(0, 0, ShadowSize, ShadowSize);

    /// <summary>The padding of the border of the overflow popup.</summary>
    private static readonly Thickness PopupPadding = new(2);

    /// <summary>The color of the shadow of the overflow popup.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The geometry of the two arrows on the overflow button.</summary>
    private static readonly Geometry ArrowsGeometry = CreateArrowsGeometry();

    /// <summary>Creates the default style: a toolbar as high as the caption of a window that takes its brushes from the ribbon.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonQuickAccessToolBar));
        style.Setters.Add(new Setter(WindowChrome.IsHitTestVisibleInChromeProperty, true));
        style.Setters.Add(new Setter(HeightProperty, new DynamicResourceExtension(SystemParameters.CaptionHeightKey)));
        style.Setters.Add(new Setter(MarginProperty, DefaultMargin));
        style.Setters.Add(new Setter(BackgroundProperty, TemplateTree.RibbonValue(Ribbon.BackgroundProperty)));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(Ribbon.BorderBrushProperty)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        style.Triggers.Add(TemplateTree.CreateHighContrastTrigger(new Setter(MarginProperty, HighContrastMargin)));
        return style;
    }

    /// <summary>Creates the template, with the triggers for the toolbar below the ribbon, for the overflow, and for the popup and the high contrast colors.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonQuickAccessToolBar)) { Factory = CreateTemplateTree };
        var showOnTop = new Binding
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Ribbon) },
            Path = new(Ribbon.ShowQuickAccessToolBarOnTopProperty),
        };
        template.Triggers.Add(TemplateTree.CreateDataTrigger(showOnTop, false, new Setter(MarginProperty, BottomMainPanelMargin, MainPanelTemplatePartName)));
        template.Triggers.Add(TemplateTree.CreateTrigger(
            HasOverflowItemsProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Visible, OverflowButtonHostName),
            new Setter(ContentPresenter.ContentProperty, null, MainCustomizeMenuHostName),
            new Setter(ContentPresenter.ContentProperty, TemplateTree.TemplatedParentBinding(CustomizeMenuButtonProperty), OverflowCustomizeMenuHostName)));
        template.Triggers.Add(new Trigger
        {
            SourceName = OverflowPopupTemplatePartName,
            Property = Popup.IsOpenProperty,
            Value = false,
            Setters = { new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, OverflowPopupTemplatePartName) },
        });
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, OverflowPopupTemplatePartName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey), PopupBorderName),
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey), PopupBorderName),
            new Setter(Border.CornerRadiusProperty, default(CornerRadius), PopupBorderName),
            new Setter(SystemDropShadowChrome.CornerRadiusProperty, default(CornerRadius), ShadowName)));
        template.Triggers.Add(new Trigger
        {
            SourceName = OverflowPopupTemplatePartName,
            Property = Popup.HasDropShadowProperty,
            Value = true,
            Setters =
            {
                new Setter(MarginProperty, ShadowMargin, ShadowName),
                new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName),
            },
        });
        return template;
    }

    /// <summary>Builds the tree of the template: the controls, the customize menu, and the overflow button with its popup.</summary>
    /// <param name="owner">The toolbar.</param>
    /// <returns>The root of the tree.</returns>
    private static Grid CreateTemplateTree(Control owner)
    {
        var root = new Grid { SnapsToDevicePixels = true, Effect = new DropShadowEffect { Color = Colors.White, BlurRadius = GlowBlurRadius, ShadowDepth = 0 } };
        var names = TemplateTree.CreateNames(root);
        TemplateTree.Bind(root, MarginProperty, owner, MarginProperty);
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new() { Width = new(SeparatorColumnWidth) });
        root.ColumnDefinitions.Add(new() { Width = GridLength.Auto });

        // WPF names the panel that hosts the controls. Here the host is created from the ItemsPanel, so the presenter that shows it has the name.
        var mainPanel = TemplateTree.Named(names, MainPanelTemplatePartName, new ItemsPresenter());
        Grid.SetColumn(mainPanel, MainColumn);
        _ = root.Children.Add(mainPanel);

        var mainCustomizeMenuHost = TemplateTree.Named(names, MainCustomizeMenuHostName, new ContentPresenter());
        Grid.SetColumn(mainCustomizeMenuHost, LastColumn);
        _ = mainCustomizeMenuHost.SetTemplateBinding(ContentPresenter.ContentProperty, TemplateTree.TemplatedParentBinding(CustomizeMenuButtonProperty));
        _ = root.Children.Add(mainCustomizeMenuHost);
        _ = root.Children.Add(CreateOverflowButtonHost(owner, names));
        return root;
    }

    /// <summary>Builds the grid that holds the overflow button, the arrows on it and the overflow popup. It is shown while there are controls in the overflow.</summary>
    /// <param name="owner">The toolbar.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateOverflowButtonHost(Control owner, NameScope names)
    {
        var host = TemplateTree.Named(names, OverflowButtonHostName, new Grid());
        Grid.SetColumn(host, LastColumn);
        host.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);

        var button = TemplateTree.Named(names, OverflowButtonTemplatePartName, new RibbonToggleButton { Width = OverflowButtonWidth, ClickMode = ClickMode.Press });
        KeyTipService.SetKeyTip(button, OverflowButtonKeyTip);
        button.ControlSizeDefinition = new() { ImageSize = RibbonImageSize.Collapsed, IsLabelVisible = true };
        _ = button.SetTemplateBinding(ToggleButton.IsCheckedProperty, CreateIsOverflowOpenBinding());
        _ = host.Children.Add(button);

        var arrows = new System.Windows.Shapes.Path
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = ArrowsMargin,
            IsHitTestVisible = false,
            Width = ArrowsWidth,
            Height = ArrowsHeight,
            Stretch = Stretch.Fill,
            Data = ArrowsGeometry,
        };
        TemplateTree.Bind(arrows, Shape.FillProperty, owner, ForegroundProperty);
        TemplateTree.Bind(arrows, Shape.StrokeProperty, owner, ForegroundProperty);
        _ = host.Children.Add(arrows);
        _ = host.Children.Add(CreateOverflowPopup(names, host));
        return host;
    }

    /// <summary>Builds the popup that shows the controls that do not fit.</summary>
    /// <param name="names">The name scope of the tree.</param>
    /// <param name="placementTarget">The element the popup opens below.</param>
    /// <returns>The popup.</returns>
    private static Popup CreateOverflowPopup(NameScope names, FrameworkElement placementTarget)
    {
        var popup = TemplateTree.Named(names, OverflowPopupTemplatePartName, new Popup
        {
            AllowsTransparency = true,
            Placement = PlacementMode.Bottom,
            PlacementTarget = placementTarget,
            Focusable = false,
        });
        popup.SetTemplateResourceReference(Popup.PopupAnimationProperty, SystemParameters.MenuPopupAnimationKey);
        _ = popup.SetTemplateBinding(Popup.IsOpenProperty, CreateIsOverflowOpenBinding());

        var shadow = TemplateTree.Named(names, ShadowName, new SystemDropShadowChrome { Focusable = true, FocusVisualStyle = null });
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);

        var border = TemplateTree.Named(names, PopupBorderName, new Border { BorderThickness = new(1), Padding = PopupPadding });
        border.SetTemplateValue(Border.CornerRadiusProperty, new CornerRadius(PopupCornerRadius));
        _ = border.SetTemplateBinding(Border.BackgroundProperty, TemplateTree.TemplatedParentBinding(BackgroundProperty));
        _ = border.SetTemplateBinding(Border.BorderBrushProperty, TemplateTree.TemplatedParentBinding(BorderBrushProperty));

        var dock = new DockPanel();
        var overflowPanel = TemplateTree.Named(names, OverflowPanelTemplatePartName, new RibbonQuickAccessToolBarOverflowPanel());
        KeyboardNavigation.SetTabNavigation(overflowPanel, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(overflowPanel, KeyboardNavigationMode.Cycle);
        _ = dock.Children.Add(overflowPanel);
        var overflowCustomizeMenuHost = TemplateTree.Named(names, OverflowCustomizeMenuHostName, new ContentPresenter());
        DockPanel.SetDock(overflowCustomizeMenuHost, Dock.Right);
        _ = dock.Children.Add(overflowCustomizeMenuHost);
        border.Child = dock;
        shadow.Child = border;
        popup.Child = shadow;
        return popup;
    }

    /// <summary>Creates the binding of a part of the template to the state of the overflow popup of the toolbar, in both directions.</summary>
    /// <returns>The binding.</returns>
    private static Binding CreateIsOverflowOpenBinding() =>
        new() { RelativeSource = new(RelativeSourceMode.TemplatedParent), Path = new(IsOverflowOpenProperty), Mode = BindingMode.TwoWay };

    /// <summary>Creates the geometry of the two arrows on the overflow button.</summary>
    /// <returns>The frozen geometry.</returns>
    private static Geometry CreateArrowsGeometry()
    {
        var geometry = Geometry.Parse("M0,0 L2,2 0,4 M4,0 L6,2 4,4");
        geometry.Freeze();
        return geometry;
    }
}
