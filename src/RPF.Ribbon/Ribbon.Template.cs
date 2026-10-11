// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style and the triggers of the default template of the ribbon, which WPF reads from its theme dictionary.</content>
public partial class Ribbon
{
    /// <summary>The path of a binding to a static property.</summary>
    private const string StaticPropertyPath = "(0)";

    /// <summary>The name of the border that draws the background of the ribbon.</summary>
    private const string BackgroundBorderName = "BackgroundBorder";

    /// <summary>The name of the border that draws the background of the title bar.</summary>
    private const string TitleBarBackgroundName = "titleBarBackground";

    /// <summary>The name of the content control that hosts the groups of the selected tab.</summary>
    private const string MainItemsPresenterHostName = "mainItemsPresenterHost";

    /// <summary>The name of the content control that hosts the groups of the selected tab in the popup of a minimized ribbon.</summary>
    private const string PopupItemsPresenterHostName = "popupItemsPresenterHost";

    /// <summary>The name of the border around the groups.</summary>
    private const string GroupsBorderName = "groupsBorder";

    /// <summary>The name of the border around the popup of a minimized ribbon.</summary>
    private const string CollapsedPopupBackgroundBorderName = "CollapsedPopupBackgroundBorder";

    /// <summary>The name of the element that draws the shadow of the popup of a minimized ribbon.</summary>
    private const string ShadowName = "Shdw";

    /// <summary>The name of the border that hosts the quick access toolbar below the ribbon.</summary>
    private const string QatBottomHostName = "QatBottomHost";

    /// <summary>The name of the presenter of the quick access toolbar above the ribbon.</summary>
    private const string QatTopHostContentPresenterName = "QatTopHostContentPresenter";

    /// <summary>The name of the presenter of the quick access toolbar below the ribbon.</summary>
    private const string QatBottomHostContentPresenterName = "QatBottomHostContentPresenter";

    /// <summary>The name of the line left of the quick access toolbar above the ribbon.</summary>
    private const string QatTopHostLeftBorderName = "QatTopHostLeftBorder";

    /// <summary>The name of the line right of the quick access toolbar above the ribbon.</summary>
    private const string QatTopHostRightBorderName = "QatTopHostRightBorder";

    /// <summary>The name of the presenter of the application menu.</summary>
    private const string ApplicationMenuName = "applicationMenu";

    /// <summary>The name of the space that keeps the title away from the icon of the window.</summary>
    private const string WindowIconPaddingName = "windowIconPadding";

    /// <summary>The name of the space that keeps the title away from the buttons of the window.</summary>
    private const string WindowButtonPlaceHolderName = "windowButtonPlaceHolder";

    /// <summary>The value of the theme name that gets the title bar of Aero.</summary>
    private const string AeroThemeName = "Aero";

    /// <summary>The name of the text block that shows a title that is text.</summary>
    private const string TitleTextBlockName = "titleTextBlock";

    /// <summary>The name of a theme that the title is drawn differently for.</summary>
    private const string AeroLiteThemeName = "AeroLite";

    /// <summary>The height of the border around the groups.</summary>
    private const double GroupsHeight = 91;

    /// <summary>The height of the border around the groups in high contrast.</summary>
    private const double HighContrastGroupsHeight = 94;

    /// <summary>The offset of the first change of the gradient of a state.</summary>
    private const double GradientNearTop = 0.1;

    /// <summary>The middle of a gradient, or of an element.</summary>
    private const double Middle = 0.5;

    /// <summary>The margin of the text of the title the theme gives while the title is drawn in glass.</summary>
    private static readonly Thickness TitleTextMargin = new(0, -2, 0, 0);

    /// <summary>The margin of the text of the title in high contrast.</summary>
    private static readonly Thickness HighContrastTitleTextMargin = new(0, 1, 0, 0);

    /// <summary>The margin of the text of the title in AeroLite.</summary>
    private static readonly Thickness AeroLiteTitleTextMargin = new(0, 0, 0, 7);

    /// <summary>The glow around the title in the glass of a ribbon window.</summary>
    private static readonly Effect TitleGlow = CreateTitleGlow();

    /// <summary>The background of the ribbon.</summary>
    private static readonly Brush DefaultBackground = TemplateTree.CreateFrozenBrush(Color.FromRgb(0xDF, 0xE9, 0xF5));

    /// <summary>The border brush of the ribbon.</summary>
    private static readonly Brush DefaultBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromRgb(0xB9, 0xC9, 0xDA));

    /// <summary>The border brush of a ribbon control while the mouse is over it or it has the focus.</summary>
    private static readonly Brush HotBorderBrush = TemplateTree.CreateFrozenBrush(Color.FromRgb(0xFF, 0xB7, 0x00));

    /// <summary>The border brush of a ribbon control while it is pressed or checked.</summary>
    private static readonly Brush PressedBorderBrushDefault = TemplateTree.CreateFrozenBrush(Color.FromRgb(0xC2, 0x9B, 0x29));

    /// <summary>The background of a ribbon control while the mouse is over it or it has the focus.</summary>
    private static readonly Brush HotBackground = CreateStateBrush(
        (0xFE, 0xFB, 0xF4, 0),
        (0xFD, 0xE7, 0xCE, 0.19),
        (0xFD, 0xDE, 0xB8, 0.39),
        (0xFF, 0xCE, 0x6B, 0.39),
        (0xFF, 0xDE, 0x9A, 0.79),
        (0xFF, 0xEB, 0xAA, 1));

    /// <summary>The background of a ribbon control while it is pressed.</summary>
    private static readonly Brush PressedBackgroundDefault = CreateStateBrush(
        (0xE3, 0xC0, 0x85, 0),
        (0xF4, 0xCC, 0x89, 0.19),
        (0xF5, 0xC7, 0x77, 0.36),
        (0xF5, 0xBB, 0x56, 0.36),
        (0xF4, 0xCE, 0x9A, 0.79),
        (0xF3, 0xE2, 0x8D, 1));

    /// <summary>The background of a ribbon control while it is checked.</summary>
    private static readonly Brush CheckedBackgroundDefault = CreateStateBrush(
        (0xFF, 0xDC, 0xA0, 0),
        (0xFF, 0xD6, 0x92, 0.18),
        (0xFF, 0xC4, 0x5D, 0.39),
        (0xFF, 0xD1, 0x78, 1));

    /// <summary>The light that shines on the groups and the title bar: it fades from the top.</summary>
    private static readonly Brush LightGradient = CreateLightGradient();

    /// <summary>The line of light below the groups.</summary>
    private static readonly Brush LightLine = TemplateTree.CreateFrozenBrush(Color.FromArgb(0x60, 0xFF, 0xFF, 0xFF));

    /// <summary>The color of the shadow of the popup of a minimized ribbon.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The thickness of the border around the ribbon below its tabs, while the groups are not shown below the tabs.</summary>
    private static readonly Thickness BottomLine = new(0, 0, 0, 1);

    /// <summary>The thickness of the line above the quick access toolbar below the ribbon.</summary>
    private static readonly Thickness TopLine = new(0, 1, 0, 0);

    /// <summary>The converter that shows an element while the ribbon is hosted in a ribbon window.</summary>
    private static readonly BooleanToVisibilityConverter HostedToVisibility = new();

    /// <summary>Creates the default style: the colors of the ribbon and its states, the menu font and the template.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(Ribbon));
        style.Resources.Add(SystemParameters.MenuPopupAnimationKey, PopupAnimation.Fade);
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        style.Setters.Add(new Setter(BackgroundProperty, DefaultBackground));
        style.Setters.Add(new Setter(BorderBrushProperty, DefaultBorderBrush));
        style.Setters.Add(new Setter(MouseOverBorderBrushProperty, HotBorderBrush));
        style.Setters.Add(new Setter(MouseOverBackgroundProperty, HotBackground));
        style.Setters.Add(new Setter(PressedBorderBrushProperty, PressedBorderBrushDefault));
        style.Setters.Add(new Setter(PressedBackgroundProperty, PressedBackgroundDefault));
        style.Setters.Add(new Setter(CheckedBorderBrushProperty, PressedBorderBrushDefault));
        style.Setters.Add(new Setter(CheckedBackgroundProperty, CheckedBackgroundDefault));
        style.Setters.Add(new Setter(FocusedBorderBrushProperty, HotBorderBrush));
        style.Setters.Add(new Setter(FocusedBackgroundProperty, HotBackground));
        style.Setters.Add(new Setter(FontSizeProperty, new DynamicResourceExtension(SystemFonts.MenuFontSizeKey)));
        style.Setters.Add(new Setter(FontStyleProperty, new DynamicResourceExtension(SystemFonts.MenuFontStyleKey)));
        style.Setters.Add(new Setter(FontWeightProperty, new DynamicResourceExtension(SystemFonts.MenuFontWeightKey)));
        style.Setters.Add(new Setter(FontFamilyProperty, new DynamicResourceExtension(SystemFonts.MenuFontFamilyKey)));
        style.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with its triggers, in the order WPF has them: collapsed, toolbar position, minimized, window, popup and high contrast.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(Ribbon)) { Factory = CreateTemplateTree };
        template.Triggers.Add(CreateCollapsedTrigger());
        template.Triggers.Add(
            TemplateTree.CreateMultiTrigger([(IsCollapsedProperty, true), (IsHostedInRibbonWindowProperty, false)], new Setter(VisibilityProperty, Visibility.Collapsed)));
        template.Triggers.Add(CreateQatBelowTrigger());
        template.Triggers.Add(CreateEmptyQatTrigger());
        template.Triggers.Add(CreateMinimizedTrigger());
        template.Triggers.Add(TemplateTree.CreateTrigger(
            WindowIconVisibilityProperty,
            Visibility.Collapsed,
            new Setter(VisibilityProperty, Visibility.Collapsed, WindowIconPaddingName),
            new Setter(VisibilityProperty, Visibility.Collapsed, QatTopHostLeftBorderName)));
        template.Triggers.Add(
            TemplateTree.CreateMultiTrigger([(IsMinimizedProperty, true), (ShowQuickAccessToolBarOnTopProperty, false)], new Setter(Border.BorderThicknessProperty, TopLine, QatBottomHostName)));
        template.Triggers.Add(CreateNotHostedTrigger());
        template.Triggers.Add(TemplateTree.CreateTrigger(IsDropDownOpenProperty, true, new Setter(Border.BorderThicknessProperty, default(Thickness), BackgroundBorderName)));
        template.Triggers.Add(new Trigger
        {
            SourceName = ItemsPresenterPopupTemplateName,
            Property = Popup.HasDropShadowProperty,
            Value = true,
            Setters = { new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName) },
        });
        template.Triggers.Add(CreateInactiveTitleTrigger());
        template.Triggers.Add(CreateHighContrastTrigger());
        template.Triggers.Add(CreateAeroTrigger());
        template.Triggers.Add(CreateAeroMaximizedTrigger());
        return template;
    }

    /// <summary>Creates the trigger that hides everything but the title while the ribbon is collapsed.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateCollapsedTrigger() =>
        TemplateTree.CreateTrigger(
            IsCollapsedProperty,
            true,
            new Setter(VisibilityProperty, Visibility.Collapsed, ApplicationMenuName),
            new Setter(VisibilityProperty, Visibility.Collapsed, QatBottomHostName),
            new Setter(VisibilityProperty, Visibility.Collapsed, QatHostTemplateName),
            new Setter(VisibilityProperty, Visibility.Collapsed, MainItemsPresenterHostName),
            new Setter(VisibilityProperty, Visibility.Collapsed, TabHeaderItemsControlTemplateName),
            new Setter(VisibilityProperty, Visibility.Collapsed, HelpPaneTemplateName),
            new Setter(VisibilityProperty, Visibility.Collapsed, ContextualTabGroupItemsControlTemplateName),
            new Setter(MinWidthProperty, 0.0, TitleHostTemplateName));

    /// <summary>Creates the trigger that moves the quick access toolbar from the title bar to below the ribbon.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateQatBelowTrigger() =>
        TemplateTree.CreateTrigger(
            ShowQuickAccessToolBarOnTopProperty,
            false,
            new Setter(ContentPresenter.ContentProperty, null, QatTopHostContentPresenterName),
            new Setter(VisibilityProperty, Visibility.Collapsed, QatHostTemplateName),
            new Setter(ContentPresenter.ContentProperty, TemplateTree.TemplatedParentBinding(QuickAccessToolBarProperty), QatBottomHostContentPresenterName),
            new Setter(Border.BorderThicknessProperty, BottomLine, BackgroundBorderName));

    /// <summary>Creates the trigger that hides the places of the quick access toolbar while it has no items and no customize menu.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateEmptyQatTrigger()
    {
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new() { Binding = TemplateTree.SelfBinding(QuickAccessToolBarProperty, HasItemsProperty), Value = false });
        trigger.Conditions.Add(new() { Binding = TemplateTree.SelfBinding(QuickAccessToolBarProperty, RibbonQuickAccessToolBar.CustomizeMenuButtonProperty), Value = null });
        trigger.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, QatHostTemplateName));
        trigger.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, QatBottomHostName));
        return trigger;
    }

    /// <summary>Creates the trigger that collapses the place of the groups in the ribbon while the ribbon is minimized.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateMinimizedTrigger() =>
        TemplateTree.CreateTrigger(
            IsMinimizedProperty,
            true,
            new Setter(ContentControl.ContentProperty, null, MainItemsPresenterHostName),
            new Setter(VisibilityProperty, Visibility.Collapsed, MainItemsPresenterHostName),
            new Setter(ContentControl.ContentProperty, new Binding { ElementName = GroupsBorderName }, PopupItemsPresenterHostName),
            new Setter(Border.BorderThicknessProperty, BottomLine, BackgroundBorderName));

    /// <summary>Creates the trigger that draws the title bar of the ribbon itself while it is not hosted in a ribbon window.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger CreateNotHostedTrigger() =>
        TemplateTree.CreateTrigger(
            IsHostedInRibbonWindowProperty,
            false,
            new Setter(Grid.RowProperty, 0, BackgroundBorderName),
            new Setter(Grid.RowSpanProperty, TemplateRows, BackgroundBorderName),
            new Setter(VisibilityProperty, Visibility.Visible, TitleBarBackgroundName),
            new Setter(VisibilityProperty, Visibility.Collapsed, WindowIconPaddingName),
            new Setter(VisibilityProperty, Visibility.Collapsed, QatTopHostLeftBorderName));

    /// <summary>Creates the trigger that gives the title the color of an inactive caption while the ribbon window is not active.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateInactiveTitleTrigger() =>
        TemplateTree.CreateMultiDataTrigger(
            [
                (CreateRibbonWindowBinding(Window.IsActiveProperty), false),
                (CreateStaticBinding(nameof(SystemParameters.IsGlassEnabled)), false),
                (TemplateTree.SelfBinding(IsHostedInRibbonWindowProperty), true),
            ],
            new Setter(TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.InactiveCaptionTextBrushKey), TitleHostTemplateName));

    /// <summary>
    /// Creates the trigger of the quick access toolbar in Aero, which draws the lines beside the toolbar differently. RPF reports the theme name Aero on every desktop, also while
    /// the desktop uses high contrast, which is no Aero theme in WPF, so the trigger is not active under high contrast.
    /// </summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateAeroTrigger() =>
        TemplateTree.CreateMultiDataTrigger(
            [(CreateStaticBinding(nameof(SystemParameters.UxThemeName)), AeroThemeName), (SystemParametersProxy.CreateHighContrastBinding(), false)],
            new Setter(MarginProperty, AeroQatMargin, QatHostTemplateName),
            new Setter(MarginProperty, AeroLeftBorderMargin, QatTopHostLeftBorderName),
            new Setter(Border.BackgroundProperty, AeroBorderBackground, QatTopHostLeftBorderName),
            new Setter(Border.BorderBrushProperty, AeroBorderBrush, QatTopHostLeftBorderName),
            new Setter(MarginProperty, AeroRightBorderMargin, QatTopHostRightBorderName),
            new Setter(Border.BackgroundProperty, AeroBorderBackground, QatTopHostRightBorderName),
            new Setter(Border.BorderBrushProperty, AeroBorderBrush, QatTopHostRightBorderName));

    /// <summary>Creates the trigger that removes the margin of the quick access toolbar in Aero while the ribbon window is maximized.</summary>
    /// <returns>The trigger.</returns>
    private static MultiDataTrigger CreateAeroMaximizedTrigger() =>
        TemplateTree.CreateMultiDataTrigger(
            [
                (CreateStaticBinding(nameof(SystemParameters.UxThemeName)), AeroThemeName),
                (SystemParametersProxy.CreateHighContrastBinding(), false),
                (CreateRibbonWindowBinding(Window.WindowStateProperty), WindowState.Maximized),
            ],
            new Setter(MarginProperty, default(Thickness), QatHostTemplateName));

    /// <summary>Creates the brush of a state of a ribbon control: a gradient that runs from the top to the bottom.</summary>
    /// <param name="stops">The red, green and blue values of the colors, with their offsets.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateStateBrush(params (byte Red, byte Green, byte Blue, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(0, 1) };
        foreach (var (red, green, blue, offset) in stops)
        {
            brush.GradientStops.Add(new(Color.FromRgb(red, green, blue), offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the light that shines on the groups and the title bar.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateLightGradient()
    {
        var brush = new LinearGradientBrush { StartPoint = new(Middle, 0), EndPoint = new(Middle, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xEE, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0xBB, 0xFF, 0xFF, 0xFF), GradientNearTop));
        brush.GradientStops.Add(new(Color.FromArgb(0x05, 0xFF, 0xFF, 0xFF), Middle));
        brush.GradientStops.Add(new(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the glow around the title.</summary>
    /// <returns>The frozen effect.</returns>
    private static DropShadowEffect CreateTitleGlow()
    {
        var effect = new DropShadowEffect { Color = Colors.White, BlurRadius = TitleGlowRadius, ShadowDepth = 0 };
        effect.Freeze();
        return effect;
    }

    /// <summary>Creates the binding to a static property of the system parameters.</summary>
    /// <param name="name">The name of the property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateStaticBinding(string name) =>
        new() { Path = new(StaticPropertyPath, typeof(SystemParameters).GetProperty(name)), Mode = BindingMode.OneWay };

    /// <summary>Creates the binding to a property of the ribbon window the ribbon is in.</summary>
    /// <param name="property">The property of the window.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateRibbonWindowBinding(DependencyProperty property) =>
        new() { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(RibbonWindow) }, Path = new(property) };
}
