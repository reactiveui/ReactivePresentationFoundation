// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon control service.</summary>
public static class RibbonControlService
{
    /// <summary>Identifies the can add to quick access tool bar directly dependency property.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty =
        DependencyProperty.RegisterAttached("CanAddToQuickAccessToolBarDirectly", typeof(bool), typeof(RibbonControlService));

    /// <summary>Identifies the checked background dependency property.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.RegisterAttached("CheckedBackground", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the checked border brush dependency property.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.RegisterAttached("CheckedBorderBrush", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the control size definition dependency property.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty =
        DependencyProperty.RegisterAttached("ControlSizeDefinition", typeof(RibbonControlSizeDefinition), typeof(RibbonControlService));

    /// <summary>Identifies the corner radius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(nameof(CornerRadius), typeof(CornerRadius), typeof(RibbonControlService));

    /// <summary>Identifies the default control size definition dependency property.</summary>
    public static readonly DependencyProperty DefaultControlSizeDefinitionProperty =
        DependencyProperty.RegisterAttached("DefaultControlSizeDefinition", typeof(RibbonControlSizeDefinition), typeof(RibbonControlService));

    /// <summary>Identifies the dismiss popup routed event.</summary>
    public static readonly RoutedEvent DismissPopupEvent =
        EventManager.RegisterRoutedEvent("DismissPopup", RoutingStrategy.Bubble, typeof(RibbonDismissPopupEventHandler), typeof(RibbonControlService));

    /// <summary>Identifies the focused background dependency property.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.RegisterAttached("FocusedBackground", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the focused border brush dependency property.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.RegisterAttached("FocusedBorderBrush", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the is in control group dependency property.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty = DependencyProperty.RegisterAttached("IsInControlGroup", typeof(bool), typeof(RibbonControlService));

    /// <summary>Identifies the is in quick access tool bar dependency property.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty =
        DependencyProperty.RegisterAttached("IsInQuickAccessToolBar", typeof(bool), typeof(RibbonControlService));

    /// <summary>Identifies the label dependency property.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.RegisterAttached(nameof(Label), typeof(string), typeof(RibbonControlService));

    /// <summary>Identifies the large image source dependency property.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = DependencyProperty.RegisterAttached("LargeImageSource", typeof(ImageSource), typeof(RibbonControlService));

    /// <summary>Identifies the mouse over background dependency property.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.RegisterAttached("MouseOverBackground", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the mouse over border brush dependency property.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty =
        DependencyProperty.RegisterAttached("MouseOverBorderBrush", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the pressed background dependency property.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.RegisterAttached("PressedBackground", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the pressed border brush dependency property.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.RegisterAttached("PressedBorderBrush", typeof(Brush), typeof(RibbonControlService));

    /// <summary>Identifies the quick access tool bar control size definition dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty =
        DependencyProperty.RegisterAttached("QuickAccessToolBarControlSizeDefinition", typeof(RibbonControlSizeDefinition), typeof(RibbonControlService));

    /// <summary>Identifies the quick access tool bar id dependency property.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty =
        DependencyProperty.RegisterAttached("QuickAccessToolBarId", typeof(object), typeof(RibbonControlService));

    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty = DependencyProperty.RegisterAttached(nameof(Ribbon), typeof(Ribbon), typeof(RibbonControlService));

    /// <summary>Identifies the show keyboard cues dependency property.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty = DependencyProperty.RegisterAttached("ShowKeyboardCues", typeof(bool), typeof(RibbonControlService));

    /// <summary>Identifies the small image source dependency property.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.RegisterAttached("SmallImageSource", typeof(ImageSource), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip description dependency property.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.RegisterAttached("ToolTipDescription", typeof(string), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip footer description dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty =
        DependencyProperty.RegisterAttached("ToolTipFooterDescription", typeof(string), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip footer image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty =
        DependencyProperty.RegisterAttached("ToolTipFooterImageSource", typeof(ImageSource), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip footer title dependency property.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.RegisterAttached("ToolTipFooterTitle", typeof(string), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip image source dependency property.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty =
        DependencyProperty.RegisterAttached("ToolTipImageSource", typeof(ImageSource), typeof(RibbonControlService));

    /// <summary>Identifies the tool tip title dependency property.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.RegisterAttached("ToolTipTitle", typeof(string), typeof(RibbonControlService));

    /// <summary>Performs the add dismiss popup handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler) => EventTarget(element).AddHandler(DismissPopupEvent, handler);

    /// <summary>Gets the can add to quick access tool bar directly.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetCanAddToQuickAccessToolBarDirectly(DependencyObject element) =>
        (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(CanAddToQuickAccessToolBarDirectlyProperty);

    /// <summary>Gets the checked background.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetCheckedBackground(DependencyObject element) => (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(CheckedBackgroundProperty);

    /// <summary>Gets the checked border brush.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetCheckedBorderBrush(DependencyObject element) =>
        (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(CheckedBorderBrushProperty);

    /// <summary>Gets the control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ribbon control size definition.</returns>
    public static RibbonControlSizeDefinition GetControlSizeDefinition(DependencyObject element) =>
        (RibbonControlSizeDefinition)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ControlSizeDefinitionProperty);

    /// <summary>Gets the corner radius.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The corner radius.</returns>
    public static CornerRadius GetCornerRadius(DependencyObject element) =>
        (CornerRadius)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(CornerRadiusProperty);

    /// <summary>Gets the default control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ribbon control size definition.</returns>
    public static RibbonControlSizeDefinition GetDefaultControlSizeDefinition(DependencyObject element) =>
        (RibbonControlSizeDefinition)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(DefaultControlSizeDefinitionProperty);

    /// <summary>Gets the focused background.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetFocusedBackground(DependencyObject element) => (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(FocusedBackgroundProperty);

    /// <summary>Gets the focused border brush.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetFocusedBorderBrush(DependencyObject element) =>
        (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(FocusedBorderBrushProperty);

    /// <summary>Gets the is in control group.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetIsInControlGroup(DependencyObject element) => (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(IsInControlGroupProperty);

    /// <summary>Gets the is in quick access tool bar.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetIsInQuickAccessToolBar(DependencyObject element) =>
        (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(IsInQuickAccessToolBarProperty);

    /// <summary>Gets the label.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetLabel(DependencyObject element) => (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(LabelProperty);

    /// <summary>Gets the large image source.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The image source.</returns>
    public static ImageSource GetLargeImageSource(DependencyObject element) =>
        (ImageSource)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(LargeImageSourceProperty);

    /// <summary>Gets the mouse over background.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetMouseOverBackground(DependencyObject element) =>
        (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(MouseOverBackgroundProperty);

    /// <summary>Gets the mouse over border brush.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetMouseOverBorderBrush(DependencyObject element) =>
        (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(MouseOverBorderBrushProperty);

    /// <summary>Gets the pressed background.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetPressedBackground(DependencyObject element) => (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(PressedBackgroundProperty);

    /// <summary>Gets the pressed border brush.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brush.</returns>
    public static Brush GetPressedBorderBrush(DependencyObject element) =>
        (Brush)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(PressedBorderBrushProperty);

    /// <summary>Gets the quick access tool bar control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ribbon control size definition.</returns>
    public static RibbonControlSizeDefinition GetQuickAccessToolBarControlSizeDefinition(DependencyObject element) =>
        (RibbonControlSizeDefinition)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(QuickAccessToolBarControlSizeDefinitionProperty);

    /// <summary>Gets the quick access tool bar id.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The object.</returns>
    public static object GetQuickAccessToolBarId(DependencyObject element) => (element ?? throw new ArgumentNullException(nameof(element))).GetValue(QuickAccessToolBarIdProperty);

    /// <summary>Gets the ribbon.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ribbon.</returns>
    public static Ribbon GetRibbon(DependencyObject element) => (Ribbon)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(RibbonProperty);

    /// <summary>Gets the show keyboard cues.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetShowKeyboardCues(DependencyObject element) => (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ShowKeyboardCuesProperty);

    /// <summary>Gets the small image source.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The image source.</returns>
    public static ImageSource GetSmallImageSource(DependencyObject element) =>
        (ImageSource)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(SmallImageSourceProperty);

    /// <summary>Gets the tool tip description.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetToolTipDescription(DependencyObject element) =>
        (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipDescriptionProperty);

    /// <summary>Gets the tool tip footer description.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetToolTipFooterDescription(DependencyObject element) =>
        (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipFooterDescriptionProperty);

    /// <summary>Gets the tool tip footer image source.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The image source.</returns>
    public static ImageSource GetToolTipFooterImageSource(DependencyObject element) =>
        (ImageSource)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipFooterImageSourceProperty);

    /// <summary>Gets the tool tip footer title.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetToolTipFooterTitle(DependencyObject element) =>
        (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipFooterTitleProperty);

    /// <summary>Gets the tool tip image source.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The image source.</returns>
    public static ImageSource GetToolTipImageSource(DependencyObject element) =>
        (ImageSource)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipImageSourceProperty);

    /// <summary>Gets the tool tip title.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetToolTipTitle(DependencyObject element) => (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(ToolTipTitleProperty);

    /// <summary>Performs the remove dismiss popup handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler) =>
        EventTarget(element).RemoveHandler(DismissPopupEvent, handler);

    /// <summary>Sets the can add to quick access tool bar directly.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCanAddToQuickAccessToolBarDirectly(DependencyObject element, bool value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);

    /// <summary>Sets the checked background.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCheckedBackground(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(CheckedBackgroundProperty, value);

    /// <summary>Sets the checked border brush.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCheckedBorderBrush(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(CheckedBorderBrushProperty, value);

    /// <summary>Sets the control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ControlSizeDefinitionProperty, value);

    /// <summary>Sets the corner radius.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetCornerRadius(DependencyObject element, CornerRadius value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(CornerRadiusProperty, value);

    /// <summary>Sets the default control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetDefaultControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(DefaultControlSizeDefinitionProperty, value);

    /// <summary>Sets the focused background.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetFocusedBackground(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(FocusedBackgroundProperty, value);

    /// <summary>Sets the focused border brush.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetFocusedBorderBrush(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(FocusedBorderBrushProperty, value);

    /// <summary>Sets the label.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetLabel(DependencyObject element, string value) => (element ?? throw new ArgumentNullException(nameof(element))).SetValue(LabelProperty, value);

    /// <summary>Sets the large image source.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetLargeImageSource(DependencyObject element, ImageSource value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(LargeImageSourceProperty, value);

    /// <summary>Sets the mouse over background.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetMouseOverBackground(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(MouseOverBackgroundProperty, value);

    /// <summary>Sets the mouse over border brush.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetMouseOverBorderBrush(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(MouseOverBorderBrushProperty, value);

    /// <summary>Sets the pressed background.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetPressedBackground(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(PressedBackgroundProperty, value);

    /// <summary>Sets the pressed border brush.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetPressedBorderBrush(DependencyObject element, Brush value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(PressedBorderBrushProperty, value);

    /// <summary>Sets the quick access tool bar control size definition.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetQuickAccessToolBarControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(QuickAccessToolBarControlSizeDefinitionProperty, value);

    /// <summary>Sets the quick access tool bar id.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetQuickAccessToolBarId(DependencyObject element, object value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(QuickAccessToolBarIdProperty, value);

    /// <summary>Sets the small image source.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetSmallImageSource(DependencyObject element, ImageSource value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(SmallImageSourceProperty, value);

    /// <summary>Sets the tool tip description.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipDescription(DependencyObject element, string value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipDescriptionProperty, value);

    /// <summary>Sets the tool tip footer description.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipFooterDescription(DependencyObject element, string value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipFooterDescriptionProperty, value);

    /// <summary>Sets the tool tip footer image source.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipFooterImageSource(DependencyObject element, ImageSource value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipFooterImageSourceProperty, value);

    /// <summary>Sets the tool tip footer title.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipFooterTitle(DependencyObject element, string value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipFooterTitleProperty, value);

    /// <summary>Sets the tool tip image source.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipImageSource(DependencyObject element, ImageSource value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipImageSourceProperty, value);

    /// <summary>Sets the tool tip title.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetToolTipTitle(DependencyObject element, string value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ToolTipTitleProperty, value);

    /// <summary>Gets the element that owns routed event handlers for an attached event.</summary>
    /// <param name="element">The element to attach to.</param>
    /// <returns>The element as a routed event source.</returns>
    private static UIElement EventTarget(DependencyObject element) =>
        element as UIElement ?? throw new ArgumentException("The element must be a UIElement.", nameof(element));
}
