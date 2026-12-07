// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows;

/// <summary>Provides WPF-compatible focus-visual style selection.</summary>
[StyleTypedProperty(Property = nameof(FocusVisualStyle), StyleTargetType = typeof(Control))]
public partial class FrameworkElement : RPF.Presentation.IFocusVisualProvider
{
    /// <summary>Identifies the style used by a separate keyboard focus cue.</summary>
#nullable disable annotations
    public static readonly DependencyProperty FocusVisualStyleProperty;
#nullable restore annotations

    /// <summary>The sealed marker that requests lookup through <see cref="SystemParameters.FocusVisualStyleKey"/>.</summary>
    internal static readonly Style DefaultFocusVisualStyle = CreateDefaultFocusVisualStyle();

    /// <summary>Initializes framework metadata and the focus-visual property.</summary>
    static FrameworkElement()
    {
        // Assigned after the field initializers of every part of the class: the tool tip service reaches the popup and the window, whose
        // static constructors override the metadata of properties such as DefaultStyleKeyProperty.
        ToolTipProperty = Controls.ToolTipService.ToolTipProperty.AddOwner(typeof(FrameworkElement));
        InitializeSystemFontMetadata();
        MS.Internal.Text.NumberSubstitutionMetadata.Register(typeof(FrameworkElement), NumberCultureSource.User);
        CursorQuery.Register(typeof(FrameworkElement));
        EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipOpeningEvent, new ToolTipEventHandler(static (sender, e) => ((FrameworkElement)sender).OnToolTipOpening(e)));
        EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipClosingEvent, new ToolTipEventHandler(static (sender, e) => ((FrameworkElement)sender).OnToolTipClosing(e)));
        KeyboardNavigation.RegisterClassHandlers(typeof(FrameworkElement));
        KeyboardNavigation.RegisterClassHandlers(typeof(UIElement3D));
        SnapsToDevicePixelsProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsArrange));
        AllowDropProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));
        StylusPropertyInheritance.AddOwner(typeof(FrameworkElement));
        FocusVisualStyleProperty = DependencyProperty.Register(
            nameof(FocusVisualStyle),
            typeof(Style),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(DefaultFocusVisualStyle, static (owner, _) => KeyboardNavigation.OnFocusVisualStyleChanged(owner)));
    }

    /// <summary>Gets or sets the style used by a separate keyboard focus cue.</summary>
#nullable disable annotations
    public Style FocusVisualStyle
#nullable restore annotations
    { get => GetValue(FocusVisualStyleProperty) as Style; set => SetValue(FocusVisualStyleProperty, value); }

    /// <summary>Resolves the explicit cue or the theme-wide system resource requested by the default marker.</summary>
    /// <returns>The style to apply to the cue, or null when cues are explicitly suppressed.</returns>
    internal Style? ResolveFocusVisualStyle()
    {
        var style = FocusVisualStyle;
        return ReferenceEquals(style, DefaultFocusVisualStyle)
            ? TryFindResource(SystemParameters.FocusVisualStyleKey) as Style
            : style;
    }

    /// <summary>Composes one detached, disabled cue without adding it to hit testing or navigation.</summary>
    /// <returns>The cue visual, or null when the current modality or style suppresses it.</returns>
    Visual? RPF.Presentation.IFocusVisualProvider.CreateFocusVisual()
    {
        // An adorner layer above the element draws the focus visual as an adorner; the renderer draws it only where there is none.
        if (!KeyboardNavigation.IsFocusVisualShown(this) || !IsKeyboardFocused || AdornerLayer.GetAdornerLayer(this) is not null || ResolveFocusVisualStyle() is not { } style)
        {
            return null;
        }

        var cue = new Control
        {
            Focusable = false,
            IsEnabled = false,
            IsTabStop = false,
            Style = style,
        };
        cue.Measure(RenderSize);
        cue.Arrange(new(0, 0, RenderSize.Width, RenderSize.Height));
        return cue;
    }

    /// <summary>Creates the immutable marker used to distinguish a default from an explicit null.</summary>
    /// <returns>The sealed marker style.</returns>
    private static Style CreateDefaultFocusVisualStyle()
    {
        var style = new Style(typeof(Control));
        style.Seal();
        return style;
    }
}
