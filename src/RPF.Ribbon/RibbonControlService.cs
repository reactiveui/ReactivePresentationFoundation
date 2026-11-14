// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonControlService.cs.
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Provides the attached properties and the attached event the ribbon controls share: images, label, tooltip, state brushes, sizes and the quick access toolbar.</summary>
public static class RibbonControlService
{
    /// <summary>Identifies the attached property for the large image of a ribbon control.</summary>
    public static readonly DependencyProperty LargeImageSourceProperty = DependencyProperty.RegisterAttached(
        "LargeImageSource",
        typeof(ImageSource),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, OnImageOrLabelChanged));

    /// <summary>Identifies the attached property for the small image of a ribbon control.</summary>
    public static readonly DependencyProperty SmallImageSourceProperty = DependencyProperty.RegisterAttached(
        "SmallImageSource",
        typeof(ImageSource),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, OnImageOrLabelChanged));

    /// <summary>Identifies the attached property for the label of a ribbon control.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.RegisterAttached(
        nameof(Label),
        typeof(string),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, OnImageOrLabelChanged));

    /// <summary>Identifies the attached property for the title of the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipTitleProperty = DependencyProperty.RegisterAttached(
        "ToolTipTitle",
        typeof(string),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the description in the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipDescriptionProperty = DependencyProperty.RegisterAttached(
        "ToolTipDescription",
        typeof(string),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the image in the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipImageSourceProperty = DependencyProperty.RegisterAttached(
        "ToolTipImageSource",
        typeof(ImageSource),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the title of the footer of the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipFooterTitleProperty = DependencyProperty.RegisterAttached(
        "ToolTipFooterTitle",
        typeof(string),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the description in the footer of the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipFooterDescriptionProperty = DependencyProperty.RegisterAttached(
        "ToolTipFooterDescription",
        typeof(string),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the image in the footer of the tooltip of a ribbon control.</summary>
    public static readonly DependencyProperty ToolTipFooterImageSourceProperty = DependencyProperty.RegisterAttached(
        "ToolTipFooterImageSource",
        typeof(ImageSource),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the border of a ribbon control under the mouse.</summary>
    public static readonly DependencyProperty MouseOverBorderBrushProperty = DependencyProperty.RegisterAttached(
        "MouseOverBorderBrush",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the background of a ribbon control under the mouse.</summary>
    public static readonly DependencyProperty MouseOverBackgroundProperty = DependencyProperty.RegisterAttached(
        "MouseOverBackground",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the border of a pressed ribbon control.</summary>
    public static readonly DependencyProperty PressedBorderBrushProperty = DependencyProperty.RegisterAttached(
        "PressedBorderBrush",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the background of a pressed ribbon control.</summary>
    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.RegisterAttached(
        "PressedBackground",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the background of a checked ribbon control.</summary>
    public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.RegisterAttached(
        "CheckedBackground",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the border of a checked ribbon control.</summary>
    public static readonly DependencyProperty CheckedBorderBrushProperty = DependencyProperty.RegisterAttached(
        "CheckedBorderBrush",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the background of a ribbon control with the keyboard focus.</summary>
    public static readonly DependencyProperty FocusedBackgroundProperty = DependencyProperty.RegisterAttached(
        "FocusedBackground",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the brush of the border of a ribbon control with the keyboard focus.</summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty = DependencyProperty.RegisterAttached(
        "FocusedBorderBrush",
        typeof(Brush),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for the radius of the corners of a ribbon control.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(default(CornerRadius)));

    /// <summary>Identifies the attached property for the size of a ribbon control: what was set, else the default size.</summary>
    public static readonly DependencyProperty ControlSizeDefinitionProperty = DependencyProperty.RegisterAttached(
        "ControlSizeDefinition",
        typeof(RibbonControlSizeDefinition),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, OnControlSizeDefinitionChanged, CoerceControlSizeDefinition));

    /// <summary>Identifies the attached property for the size a ribbon control has when none is set: what was set, else a size that shows the images and the label the control has.</summary>
    public static readonly DependencyProperty DefaultControlSizeDefinitionProperty = DependencyProperty.RegisterAttached(
        "DefaultControlSizeDefinition",
        typeof(RibbonControlSizeDefinition),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, OnDefaultControlSizeDefinitionChanged, CoerceDefaultControlSizeDefinition));

    /// <summary>Identifies the attached property for whether the user can add a ribbon control to the quick access toolbar from its context menu.</summary>
    public static readonly DependencyProperty CanAddToQuickAccessToolBarDirectlyProperty = DependencyProperty.RegisterAttached(
        "CanAddToQuickAccessToolBarDirectly",
        typeof(bool),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(false, RibbonHelper.OnCanAddToQuickAccessToolBarDirectlyChanged, RibbonHelper.OnCoerceCanAddToQuickAccessToolBarDirectly));

    /// <summary>Identifies the attached property for the size a ribbon control has in the quick access toolbar.</summary>
    public static readonly DependencyProperty QuickAccessToolBarControlSizeDefinitionProperty = DependencyProperty.RegisterAttached(
        "QuickAccessToolBarControlSizeDefinition",
        typeof(RibbonControlSizeDefinition),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the attached property for what identifies a ribbon control in the quick access toolbar: what was set, else the command of the control.</summary>
    public static readonly DependencyProperty QuickAccessToolBarIdProperty = DependencyProperty.RegisterAttached(
        "QuickAccessToolBarId",
        typeof(object),
        typeof(RibbonControlService),
        new FrameworkPropertyMetadata(null, RibbonHelper.OnCoerceQuickAccessToolBarId));

    /// <summary>Identifies the read-only attached property for the ribbon a control belongs to, which every element below a ribbon inherits.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Identifies the read-only attached property for whether a ribbon control is inside a control group.</summary>
    public static readonly DependencyProperty IsInControlGroupProperty;

    /// <summary>Identifies the read-only attached property for whether a ribbon control is in the quick access toolbar.</summary>
    public static readonly DependencyProperty IsInQuickAccessToolBarProperty;

    /// <summary>Identifies the read-only attached property for whether a ribbon control shows the cues for keyboard use.</summary>
    public static readonly DependencyProperty ShowKeyboardCuesProperty;

    /// <summary>Identifies the attached event that asks the open popups of a ribbon to close.</summary>
    public static readonly RoutedEvent DismissPopupEvent =
        EventManager.RegisterRoutedEvent("DismissPopup", RoutingStrategy.Bubble, typeof(RibbonDismissPopupEventHandler), typeof(RibbonControlService));

    /// <summary>The key that sets the read-only attached property for the ribbon a control belongs to, which every element below a ribbon inherits.</summary>
    internal static readonly DependencyPropertyKey RibbonPropertyKey;

    /// <summary>The key that sets the read-only attached property for whether a ribbon control is inside a control group.</summary>
    internal static readonly DependencyPropertyKey IsInControlGroupPropertyKey;

    /// <summary>The key that sets the read-only attached property for whether a ribbon control is in the quick access toolbar.</summary>
    internal static readonly DependencyPropertyKey IsInQuickAccessToolBarPropertyKey;

    /// <summary>The key that sets the read-only attached property for whether a ribbon control shows the cues for keyboard use.</summary>
    private static readonly DependencyPropertyKey ShowKeyboardCuesPropertyKey;

    /// <summary>Initializes static members of the <see cref="RibbonControlService"/> class: the read-only properties, whose keys come first.</summary>
    static RibbonControlService()
    {
        RibbonPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            nameof(Ribbon),
            typeof(Ribbon),
            typeof(RibbonControlService),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
        IsInControlGroupPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "IsInControlGroup",
            typeof(bool),
            typeof(RibbonControlService),
            new FrameworkPropertyMetadata(false));
        IsInControlGroupProperty = IsInControlGroupPropertyKey.DependencyProperty;
        IsInQuickAccessToolBarPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "IsInQuickAccessToolBar",
            typeof(bool),
            typeof(RibbonControlService),
            new FrameworkPropertyMetadata(false, RibbonHelper.OnIsInQATChanged));
        IsInQuickAccessToolBarProperty = IsInQuickAccessToolBarPropertyKey.DependencyProperty;
        ShowKeyboardCuesPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
            "ShowKeyboardCues",
            typeof(bool),
            typeof(RibbonControlService),
            new FrameworkPropertyMetadata(false));
        ShowKeyboardCuesProperty = ShowKeyboardCuesPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the large image of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ImageSource GetLargeImageSource(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ImageSource)element.GetValue(LargeImageSourceProperty);
    }

    /// <summary>Sets the large image of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetLargeImageSource(DependencyObject element, ImageSource value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LargeImageSourceProperty, value);
    }

    /// <summary>Gets the small image of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ImageSource GetSmallImageSource(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ImageSource)element.GetValue(SmallImageSourceProperty);
    }

    /// <summary>Sets the small image of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetSmallImageSource(DependencyObject element, ImageSource value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(SmallImageSourceProperty, value);
    }

    /// <summary>Gets the label of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static string GetLabel(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(LabelProperty);
    }

    /// <summary>Sets the label of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetLabel(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LabelProperty, value);
    }

    /// <summary>Gets the title of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static string GetToolTipTitle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(ToolTipTitleProperty);
    }

    /// <summary>Sets the title of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipTitle(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipTitleProperty, value);
    }

    /// <summary>Gets the description in the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static string GetToolTipDescription(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(ToolTipDescriptionProperty);
    }

    /// <summary>Sets the description in the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipDescription(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipDescriptionProperty, value);
    }

    /// <summary>Gets the image in the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ImageSource GetToolTipImageSource(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ImageSource)element.GetValue(ToolTipImageSourceProperty);
    }

    /// <summary>Sets the image in the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipImageSource(DependencyObject element, ImageSource value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipImageSourceProperty, value);
    }

    /// <summary>Gets the title of the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static string GetToolTipFooterTitle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(ToolTipFooterTitleProperty);
    }

    /// <summary>Sets the title of the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipFooterTitle(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipFooterTitleProperty, value);
    }

    /// <summary>Gets the description in the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static string GetToolTipFooterDescription(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(ToolTipFooterDescriptionProperty);
    }

    /// <summary>Sets the description in the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipFooterDescription(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipFooterDescriptionProperty, value);
    }

    /// <summary>Gets the image in the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ImageSource GetToolTipFooterImageSource(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ImageSource)element.GetValue(ToolTipFooterImageSourceProperty);
    }

    /// <summary>Sets the image in the footer of the tooltip of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetToolTipFooterImageSource(DependencyObject element, ImageSource value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ToolTipFooterImageSourceProperty, value);
    }

    /// <summary>Gets the brush of the border of a ribbon control under the mouse.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetMouseOverBorderBrush(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(MouseOverBorderBrushProperty);
    }

    /// <summary>Sets the brush of the border of a ribbon control under the mouse.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetMouseOverBorderBrush(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MouseOverBorderBrushProperty, value);
    }

    /// <summary>Gets the brush of the background of a ribbon control under the mouse.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetMouseOverBackground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(MouseOverBackgroundProperty);
    }

    /// <summary>Sets the brush of the background of a ribbon control under the mouse.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetMouseOverBackground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(MouseOverBackgroundProperty, value);
    }

    /// <summary>Gets the brush of the border of a pressed ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetPressedBorderBrush(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(PressedBorderBrushProperty);
    }

    /// <summary>Sets the brush of the border of a pressed ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetPressedBorderBrush(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PressedBorderBrushProperty, value);
    }

    /// <summary>Gets the brush of the background of a pressed ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetPressedBackground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(PressedBackgroundProperty);
    }

    /// <summary>Sets the brush of the background of a pressed ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetPressedBackground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>Gets the brush of the background of a checked ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetCheckedBackground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(CheckedBackgroundProperty);
    }

    /// <summary>Sets the brush of the background of a checked ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetCheckedBackground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CheckedBackgroundProperty, value);
    }

    /// <summary>Gets the brush of the border of a checked ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetCheckedBorderBrush(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(CheckedBorderBrushProperty);
    }

    /// <summary>Sets the brush of the border of a checked ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetCheckedBorderBrush(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CheckedBorderBrushProperty, value);
    }

    /// <summary>Gets the brush of the background of a ribbon control with the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetFocusedBackground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(FocusedBackgroundProperty);
    }

    /// <summary>Sets the brush of the background of a ribbon control with the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetFocusedBackground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FocusedBackgroundProperty, value);
    }

    /// <summary>Gets the brush of the border of a ribbon control with the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Brush GetFocusedBorderBrush(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(FocusedBorderBrushProperty);
    }

    /// <summary>Sets the brush of the border of a ribbon control with the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetFocusedBorderBrush(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Gets the radius of the corners of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static CornerRadius GetCornerRadius(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (CornerRadius)element.GetValue(CornerRadiusProperty);
    }

    /// <summary>Sets the radius of the corners of a ribbon control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetCornerRadius(DependencyObject element, CornerRadius value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets the size of a ribbon control: what was set, else the default size.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static RibbonControlSizeDefinition GetControlSizeDefinition(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (RibbonControlSizeDefinition)element.GetValue(ControlSizeDefinitionProperty);
    }

    /// <summary>Sets the size of a ribbon control: what was set, else the default size.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets the size a ribbon control has when none is set: what was set, else a size that shows the images and the label the control has.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static RibbonControlSizeDefinition GetDefaultControlSizeDefinition(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (RibbonControlSizeDefinition)element.GetValue(DefaultControlSizeDefinitionProperty);
    }

    /// <summary>Sets the size a ribbon control has when none is set: what was set, else a size that shows the images and the label the control has.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetDefaultControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DefaultControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets whether the user can add a ribbon control to the quick access toolbar from its context menu.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static bool GetCanAddToQuickAccessToolBarDirectly(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(CanAddToQuickAccessToolBarDirectlyProperty);
    }

    /// <summary>Sets whether the user can add a ribbon control to the quick access toolbar from its context menu.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetCanAddToQuickAccessToolBarDirectly(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(CanAddToQuickAccessToolBarDirectlyProperty, value);
    }

    /// <summary>Gets the size a ribbon control has in the quick access toolbar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static RibbonControlSizeDefinition GetQuickAccessToolBarControlSizeDefinition(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (RibbonControlSizeDefinition)element.GetValue(QuickAccessToolBarControlSizeDefinitionProperty);
    }

    /// <summary>Sets the size a ribbon control has in the quick access toolbar.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetQuickAccessToolBarControlSizeDefinition(DependencyObject element, RibbonControlSizeDefinition value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(QuickAccessToolBarControlSizeDefinitionProperty, value);
    }

    /// <summary>Gets what identifies a ribbon control in the quick access toolbar: what was set, else the command of the control.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static object GetQuickAccessToolBarId(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetValue(QuickAccessToolBarIdProperty);
    }

    /// <summary>Sets what identifies a ribbon control in the quick access toolbar: what was set, else the command of the control.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetQuickAccessToolBarId(DependencyObject element, object value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(QuickAccessToolBarIdProperty, value);
    }

    /// <summary>Gets the ribbon a control belongs to, which every element below a ribbon inherits.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static Ribbon GetRibbon(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Ribbon)element.GetValue(RibbonProperty);
    }

    /// <summary>Gets whether a ribbon control is inside a control group.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static bool GetIsInControlGroup(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsInControlGroupProperty);
    }

    /// <summary>Gets whether a ribbon control is in the quick access toolbar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static bool GetIsInQuickAccessToolBar(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsInQuickAccessToolBarProperty);
    }

    /// <summary>Gets whether a ribbon control shows the cues for keyboard use.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static bool GetShowKeyboardCues(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(ShowKeyboardCuesProperty);
    }

    /// <summary>Adds a handler for the event that asks the open popups of a ribbon to close.</summary>
    /// <param name="element">The element that listens.</param>
    /// <param name="handler">The handler.</param>
    public static void AddDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler) => RibbonHelper.AddHandler(element, DismissPopupEvent, handler);

    /// <summary>Removes a handler for the event that asks the open popups of a ribbon to close.</summary>
    /// <param name="element">The element that listens.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveDismissPopupHandler(DependencyObject element, RibbonDismissPopupEventHandler handler) =>
        RibbonHelper.RemoveHandler(element, DismissPopupEvent, handler);

    /// <summary>Sets the ribbon a control belongs to, which every element below a ribbon inherits.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    internal static void SetRibbon(DependencyObject element, Ribbon value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RibbonPropertyKey, value);
    }

    /// <summary>Sets whether a ribbon control is inside a control group.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    internal static void SetIsInControlGroup(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsInControlGroupPropertyKey, value);
    }

    /// <summary>Sets whether a ribbon control is in the quick access toolbar.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    internal static void SetIsInQuickAccessToolBar(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsInQuickAccessToolBarPropertyKey, value);
    }

    /// <summary>Sets whether a ribbon control shows the cues for keyboard use.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    internal static void SetShowKeyboardCues(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ShowKeyboardCuesPropertyKey, value);
    }

    /// <summary>Computes the default size of a control again when its images or its label change, and that of the control group it is in.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnImageOrLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(DefaultControlSizeDefinitionProperty);
        if (!GetIsInControlGroup(d))
        {
            return;
        }

        TreeHelper.FindVisualAncestor<RibbonControlGroup>(d)?.CoerceValue(DefaultControlSizeDefinitionProperty);
    }

    /// <summary>Asks the elements between a control and the panel of the ribbon groups to measure again when the size of the control changes.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (TreeHelper.FindVisualAncestor<RibbonGroupsPanel>(d) is not { } panel)
        {
            return;
        }

        TreeHelper.InvalidateMeasureForVisualAncestorPath(d, element => ReferenceEquals(element, panel));
    }

    /// <summary>Gives a control without a size its default size.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The size that was set.</param>
    /// <returns>The size, or the default size of the control when none was set.</returns>
    private static object CoerceControlSizeDefinition(DependencyObject d, object baseValue)
    {
        if (baseValue is not null)
        {
            return baseValue;
        }

        if (GetDefaultControlSizeDefinition(d) is { } known)
        {
            return known;
        }

        d.CoerceValue(DefaultControlSizeDefinitionProperty);
        return GetDefaultControlSizeDefinition(d);
    }

    /// <summary>Lets the ribbon group of a control compute its sizes again when the control used its default size, and coerces the size of the control.</summary>
    /// <param name="d">The control.</param>
    /// <param name="e">The change.</param>
    private static void OnDefaultControlSizeDefinitionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (ReferenceEquals(GetControlSizeDefinition(d), e.OldValue) && TreeHelper.FindVisualAncestor<RibbonGroupItemsPanel>(d) is { } itemsPanel)
        {
            TreeHelper.FindVisualAncestor<RibbonGroup>(itemsPanel)?.QueueGroupSizeDefinitionsUpdate();
        }

        d.CoerceValue(ControlSizeDefinitionProperty);
    }

    /// <summary>Gives a control without a default size one that shows what the control has: its large image, else its small image, and its label.</summary>
    /// <param name="d">The control.</param>
    /// <param name="baseValue">The default size that was set.</param>
    /// <returns>The default size, or a shared frozen size for the images and the label of the control.</returns>
    private static object CoerceDefaultControlSizeDefinition(DependencyObject d, object baseValue)
    {
        if (baseValue is not null)
        {
            return baseValue;
        }

        var imageSize = RibbonImageSize.Collapsed;
        if (GetLargeImageSource(d) is not null)
        {
            imageSize = RibbonImageSize.Large;
        }
        else if (GetSmallImageSource(d) is not null)
        {
            imageSize = RibbonImageSize.Small;
        }

        return RibbonControlSizeDefinition.GetFrozenControlSizeDefinition(imageSize, !string.IsNullOrEmpty(GetLabel(d)));
    }
}
