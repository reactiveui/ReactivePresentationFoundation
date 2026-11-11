// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls.Primitives;

namespace System.Windows;

/// <summary>Exposes portable system presentation settings and resource keys.</summary>
/// <remarks>Values are the Windows 96-DPI defaults on every platform because no portable system source exists.</remarks>
public static class SystemParameters
{
    /// <summary>A portable default component value.</summary>
    private const int MouseHoverTimeMilliseconds = 400;

    /// <summary>A portable default component value.</summary>
    private const double WindowCornerRadiusSize = 8;

    /// <summary>A portable default component value.</summary>
    private const double FrameSide = 8;

    /// <summary>A portable default component value.</summary>
    private const double FrameTop = 31;

    /// <summary>A portable default component value.</summary>
    private const double ResizeBorderSize = 4;

    /// <summary>A portable default component value.</summary>
    private const double WorkAreaWidth = 1920;

    /// <summary>A portable default component value.</summary>
    private const double WorkAreaHeight = 1040;

    /// <summary>The portable default for <see cref="Border"/>.</summary>
    private const int BorderDefault = 1;

    /// <summary>The portable default for <see cref="BorderWidth"/>.</summary>
    private const double BorderWidthDefault = 1;

    /// <summary>The portable default for <see cref="CaptionHeight"/>.</summary>
    private const double CaptionHeightDefault = 23;

    /// <summary>The portable default for <see cref="CaptionWidth"/>.</summary>
    private const double CaptionWidthDefault = 138;

    /// <summary>The portable default for <see cref="CaretWidth"/>.</summary>
    private const double CaretWidthDefault = 1;

    /// <summary>The portable default for <see cref="ClientAreaAnimation"/>.</summary>
    private const bool ClientAreaAnimationDefault = true;

    /// <summary>The portable default for <see cref="ComboBoxAnimation"/>.</summary>
    private const bool ComboBoxAnimationDefault = true;

    /// <summary>The portable default for <see cref="CursorHeight"/>.</summary>
    private const double CursorHeightDefault = 32;

    /// <summary>The portable default for <see cref="CursorShadow"/>.</summary>
    private const bool CursorShadowDefault = true;

    /// <summary>The portable default for <see cref="CursorWidth"/>.</summary>
    private const double CursorWidthDefault = 32;

    /// <summary>The portable default for <see cref="DragFullWindows"/>.</summary>
    private const bool DragFullWindowsDefault = true;

    /// <summary>The portable default for <see cref="DropShadow"/>.</summary>
    private const bool DropShadowDefault = true;

    /// <summary>The portable default for <see cref="FixedFrameHorizontalBorderHeight"/>.</summary>
    private const double FixedFrameHorizontalBorderHeightDefault = 3;

    /// <summary>The portable default for <see cref="FixedFrameVerticalBorderWidth"/>.</summary>
    private const double FixedFrameVerticalBorderWidthDefault = 3;

    /// <summary>The portable default for <see cref="FlatMenu"/>.</summary>
    private const bool FlatMenuDefault = true;

    /// <summary>The portable default for <see cref="FocusBorderHeight"/>.</summary>
    private const double FocusBorderHeightDefault = 1;

    /// <summary>The portable default for <see cref="FocusBorderWidth"/>.</summary>
    private const double FocusBorderWidthDefault = 1;

    /// <summary>The portable default for <see cref="FocusHorizontalBorderHeight"/>.</summary>
    private const double FocusHorizontalBorderHeightDefault = 1;

    /// <summary>The portable default for <see cref="FocusVerticalBorderWidth"/>.</summary>
    private const double FocusVerticalBorderWidthDefault = 1;

    /// <summary>The portable default for <see cref="ForegroundFlashCount"/>.</summary>
    private const int ForegroundFlashCountDefault = 3;

    /// <summary>The portable default for <see cref="FullPrimaryScreenHeight"/>.</summary>
    private const double FullPrimaryScreenHeightDefault = 1057;

    /// <summary>The portable default for <see cref="FullPrimaryScreenWidth"/>.</summary>
    private const double FullPrimaryScreenWidthDefault = 1920;

    /// <summary>The portable default for <see cref="GradientCaptions"/>.</summary>
    private const bool GradientCaptionsDefault = true;

    /// <summary>The portable default for <see cref="HighContrast"/>.</summary>
    private const bool HighContrastDefault = false;

    /// <summary>The portable default for <see cref="HorizontalScrollBarButtonWidth"/>.</summary>
    private const double HorizontalScrollBarButtonWidthDefault = 17;

    /// <summary>The portable default for <see cref="HorizontalScrollBarHeight"/>.</summary>
    private const double HorizontalScrollBarHeightDefault = 17;

    /// <summary>The portable default for <see cref="HorizontalScrollBarThumbWidth"/>.</summary>
    private const double HorizontalScrollBarThumbWidthDefault = 17;

    /// <summary>The portable default for <see cref="HotTracking"/>.</summary>
    private const bool HotTrackingDefault = true;

    /// <summary>The portable default for <see cref="IconGridHeight"/>.</summary>
    private const double IconGridHeightDefault = 75;

    /// <summary>The portable default for <see cref="IconGridWidth"/>.</summary>
    private const double IconGridWidthDefault = 75;

    /// <summary>The portable default for <see cref="IconHeight"/>.</summary>
    private const double IconHeightDefault = 32;

    /// <summary>The portable default for <see cref="IconHorizontalSpacing"/>.</summary>
    private const double IconHorizontalSpacingDefault = 75;

    /// <summary>The portable default for <see cref="IconTitleWrap"/>.</summary>
    private const bool IconTitleWrapDefault = true;

    /// <summary>The portable default for <see cref="IconVerticalSpacing"/>.</summary>
    private const double IconVerticalSpacingDefault = 75;

    /// <summary>The portable default for <see cref="IconWidth"/>.</summary>
    private const double IconWidthDefault = 32;

    /// <summary>The portable default for <see cref="IsGlassEnabled"/>.</summary>
    private const bool IsGlassEnabledDefault = false;

    /// <summary>The portable default for <see cref="IsImmEnabled"/>.</summary>
    private const bool IsImmEnabledDefault = false;

    /// <summary>The portable default for <see cref="IsMediaCenter"/>.</summary>
    private const bool IsMediaCenterDefault = false;

    /// <summary>The portable default for <see cref="IsMenuDropRightAligned"/>.</summary>
    private const bool IsMenuDropRightAlignedDefault = false;

    /// <summary>The portable default for <see cref="IsMiddleEastEnabled"/>.</summary>
    private const bool IsMiddleEastEnabledDefault = false;

    /// <summary>The portable default for <see cref="IsMousePresent"/>.</summary>
    private const bool IsMousePresentDefault = true;

    /// <summary>The portable default for <see cref="IsMouseWheelPresent"/>.</summary>
    private const bool IsMouseWheelPresentDefault = true;

    /// <summary>The portable default for <see cref="IsPenWindows"/>.</summary>
    private const bool IsPenWindowsDefault = false;

    /// <summary>The portable default for <see cref="IsRemotelyControlled"/>.</summary>
    private const bool IsRemotelyControlledDefault = false;

    /// <summary>The portable default for <see cref="IsRemoteSession"/>.</summary>
    private const bool IsRemoteSessionDefault = false;

    /// <summary>The portable default for <see cref="IsSlowMachine"/>.</summary>
    private const bool IsSlowMachineDefault = false;

    /// <summary>The portable default for <see cref="IsTabletPC"/>.</summary>
    private const bool IsTabletPCDefault = false;

    /// <summary>The portable default for <see cref="KanjiWindowHeight"/>.</summary>
    private const double KanjiWindowHeightDefault = 0;

    /// <summary>The portable default for <see cref="KeyboardDelay"/>.</summary>
    private const int KeyboardDelayDefault = 1;

    /// <summary>The portable default for <see cref="KeyboardPreference"/>.</summary>
    private const bool KeyboardPreferenceDefault = false;

    /// <summary>The portable default for <see cref="KeyboardSpeed"/>.</summary>
    private const int KeyboardSpeedDefault = 31;

    /// <summary>The portable default for <see cref="ListBoxSmoothScrolling"/>.</summary>
    private const bool ListBoxSmoothScrollingDefault = true;

    /// <summary>The portable default for <see cref="MaximizedPrimaryScreenHeight"/>.</summary>
    private const double MaximizedPrimaryScreenHeightDefault = 1040;

    /// <summary>The portable default for <see cref="MaximizedPrimaryScreenWidth"/>.</summary>
    private const double MaximizedPrimaryScreenWidthDefault = 1912;

    /// <summary>The portable default for <see cref="MaximumWindowTrackHeight"/>.</summary>
    private const double MaximumWindowTrackHeightDefault = 1080;

    /// <summary>The portable default for <see cref="MaximumWindowTrackWidth"/>.</summary>
    private const double MaximumWindowTrackWidthDefault = 1920;

    /// <summary>The portable default for <see cref="MenuAnimation"/>.</summary>
    private const bool MenuAnimationDefault = true;

    /// <summary>The portable default for <see cref="MenuBarHeight"/>.</summary>
    private const double MenuBarHeightDefault = 20;

    /// <summary>The portable default for <see cref="MenuButtonHeight"/>.</summary>
    private const double MenuButtonHeightDefault = 18;

    /// <summary>The portable default for <see cref="MenuButtonWidth"/>.</summary>
    private const double MenuButtonWidthDefault = 18;

    /// <summary>The portable default for <see cref="MenuCheckmarkHeight"/>.</summary>
    private const double MenuCheckmarkHeightDefault = 13;

    /// <summary>The portable default for <see cref="MenuCheckmarkWidth"/>.</summary>
    private const double MenuCheckmarkWidthDefault = 13;

    /// <summary>The portable default for <see cref="MenuDropAlignment"/>.</summary>
    private const bool MenuDropAlignmentDefault = false;

    /// <summary>The portable default for <see cref="MenuFade"/>.</summary>
    private const bool MenuFadeDefault = true;

    /// <summary>The portable default for <see cref="MenuHeight"/>.</summary>
    private const double MenuHeightDefault = 20;

    /// <summary>The portable default for <see cref="MenuShowDelay"/>.</summary>
    private const int MenuShowDelayDefault = 400;

    /// <summary>The portable default for <see cref="MenuWidth"/>.</summary>
    private const double MenuWidthDefault = 1920;

    /// <summary>The portable default for <see cref="MinimizeAnimation"/>.</summary>
    private const bool MinimizeAnimationDefault = true;

    /// <summary>The portable default for <see cref="MinimizedGridHeight"/>.</summary>
    private const double MinimizedGridHeightDefault = 50;

    /// <summary>The portable default for <see cref="MinimizedGridWidth"/>.</summary>
    private const double MinimizedGridWidthDefault = 50;

    /// <summary>The portable default for <see cref="MinimizedWindowHeight"/>.</summary>
    private const double MinimizedWindowHeightDefault = 28;

    /// <summary>The portable default for <see cref="MinimizedWindowWidth"/>.</summary>
    private const double MinimizedWindowWidthDefault = 160;

    /// <summary>The portable default for <see cref="MinimumHorizontalDragDistance"/>.</summary>
    private const double MinimumHorizontalDragDistanceDefault = 4;

    /// <summary>The portable default for <see cref="MinimumVerticalDragDistance"/>.</summary>
    private const double MinimumVerticalDragDistanceDefault = 4;

    /// <summary>The portable default for <see cref="MinimumWindowHeight"/>.</summary>
    private const double MinimumWindowHeightDefault = 28;

    /// <summary>The portable default for <see cref="MinimumWindowTrackHeight"/>.</summary>
    private const double MinimumWindowTrackHeightDefault = 36;

    /// <summary>The portable default for <see cref="MinimumWindowTrackWidth"/>.</summary>
    private const double MinimumWindowTrackWidthDefault = 136;

    /// <summary>The portable default for <see cref="MinimumWindowWidth"/>.</summary>
    private const double MinimumWindowWidthDefault = 136;

    /// <summary>The portable default for <see cref="MouseHoverHeight"/>.</summary>
    private const double MouseHoverHeightDefault = 4;

    /// <summary>The portable default for <see cref="MouseHoverWidth"/>.</summary>
    private const double MouseHoverWidthDefault = 4;

    /// <summary>The portable default for <see cref="PrimaryScreenHeight"/>.</summary>
    private const double PrimaryScreenHeightDefault = 1080;

    /// <summary>The portable default for <see cref="PrimaryScreenWidth"/>.</summary>
    private const double PrimaryScreenWidthDefault = 1920;

    /// <summary>The portable default for <see cref="ResizeFrameHorizontalBorderHeight"/>.</summary>
    private const double ResizeFrameHorizontalBorderHeightDefault = 4;

    /// <summary>The portable default for <see cref="ResizeFrameVerticalBorderWidth"/>.</summary>
    private const double ResizeFrameVerticalBorderWidthDefault = 4;

    /// <summary>The portable default for <see cref="ScrollHeight"/>.</summary>
    private const double ScrollHeightDefault = 17;

    /// <summary>The portable default for <see cref="ScrollWidth"/>.</summary>
    private const double ScrollWidthDefault = 17;

    /// <summary>The portable default for <see cref="SelectionFade"/>.</summary>
    private const bool SelectionFadeDefault = true;

    /// <summary>The portable default for <see cref="ShowSounds"/>.</summary>
    private const bool ShowSoundsDefault = false;

    /// <summary>The portable default for <see cref="SmallCaptionHeight"/>.</summary>
    private const double SmallCaptionHeightDefault = 19;

    /// <summary>The portable default for <see cref="SmallCaptionWidth"/>.</summary>
    private const double SmallCaptionWidthDefault = 138;

    /// <summary>The portable default for <see cref="SmallIconHeight"/>.</summary>
    private const double SmallIconHeightDefault = 16;

    /// <summary>The portable default for <see cref="SmallIconWidth"/>.</summary>
    private const double SmallIconWidthDefault = 16;

    /// <summary>The portable default for <see cref="SmallWindowCaptionButtonHeight"/>.</summary>
    private const double SmallWindowCaptionButtonHeightDefault = 19;

    /// <summary>The portable default for <see cref="SmallWindowCaptionButtonWidth"/>.</summary>
    private const double SmallWindowCaptionButtonWidthDefault = 29;

    /// <summary>The portable default for <see cref="SnapToDefaultButton"/>.</summary>
    private const bool SnapToDefaultButtonDefault = false;

    /// <summary>The portable default for <see cref="StylusHotTracking"/>.</summary>
    private const bool StylusHotTrackingDefault = false;

    /// <summary>The portable default for <see cref="SwapButtons"/>.</summary>
    private const bool SwapButtonsDefault = false;

    /// <summary>The portable default for <see cref="ThickHorizontalBorderHeight"/>.</summary>
    private const double ThickHorizontalBorderHeightDefault = 5;

    /// <summary>The portable default for <see cref="ThickVerticalBorderWidth"/>.</summary>
    private const double ThickVerticalBorderWidthDefault = 5;

    /// <summary>The portable default for <see cref="ThinHorizontalBorderHeight"/>.</summary>
    private const double ThinHorizontalBorderHeightDefault = 1;

    /// <summary>The portable default for <see cref="ThinVerticalBorderWidth"/>.</summary>
    private const double ThinVerticalBorderWidthDefault = 1;

    /// <summary>The portable default for <see cref="ToolTipAnimation"/>.</summary>
    private const bool ToolTipAnimationDefault = true;

    /// <summary>The portable default for <see cref="ToolTipFade"/>.</summary>
    private const bool ToolTipFadeDefault = true;

    /// <summary>The portable default for <see cref="UIEffects"/>.</summary>
    private const bool UIEffectsDefault = true;

    /// <summary>The portable default for <see cref="UxThemeColor"/>.</summary>
    private const string UxThemeColorDefault = "NormalColor";

    /// <summary>The portable default for <see cref="UxThemeName"/>.</summary>
    private const string UxThemeNameDefault = "Aero";

    /// <summary>The portable default for <see cref="VerticalScrollBarButtonHeight"/>.</summary>
    private const double VerticalScrollBarButtonHeightDefault = 17;

    /// <summary>The portable default for <see cref="VerticalScrollBarThumbHeight"/>.</summary>
    private const double VerticalScrollBarThumbHeightDefault = 17;

    /// <summary>The portable default for <see cref="VerticalScrollBarWidth"/>.</summary>
    private const double VerticalScrollBarWidthDefault = 17;

    /// <summary>The portable default for <see cref="VirtualScreenHeight"/>.</summary>
    private const double VirtualScreenHeightDefault = 1080;

    /// <summary>The portable default for <see cref="VirtualScreenLeft"/>.</summary>
    private const double VirtualScreenLeftDefault = 0;

    /// <summary>The portable default for <see cref="VirtualScreenTop"/>.</summary>
    private const double VirtualScreenTopDefault = 0;

    /// <summary>The portable default for <see cref="VirtualScreenWidth"/>.</summary>
    private const double VirtualScreenWidthDefault = 1920;

    /// <summary>The portable default for <see cref="WheelScrollLines"/>.</summary>
    private const int WheelScrollLinesDefault = 3;

    /// <summary>The portable default for <see cref="WindowCaptionButtonHeight"/>.</summary>
    private const double WindowCaptionButtonHeightDefault = 20;

    /// <summary>The portable default for <see cref="WindowCaptionButtonWidth"/>.</summary>
    private const double WindowCaptionButtonWidthDefault = 30;

    /// <summary>The portable default for <see cref="WindowCaptionHeight"/>.</summary>
    private const double WindowCaptionHeightDefault = 23;

    /// <summary>The portable default glass color.</summary>
    private static readonly Color DefaultGlassColor = Color.FromRgb(100, 149, 237);

    /// <summary>Occurs when a static system parameter changes.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1159:Use EventHandler<T>", Justification = "WPF's public event type is PropertyChangedEventHandler.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF's public event type is PropertyChangedEventHandler.")]
    public static event PropertyChangedEventHandler? StaticPropertyChanged
    {
        add { }
        remove { }
    }

    /// <summary>Gets the resource key used for the theme-wide keyboard focus style.</summary>
    public static ResourceKey FocusVisualStyleKey { get; } = new SystemResourceKey(nameof(FocusVisualStyleKey));

    /// <summary>Gets whether focus cues should remain visible independently of the latest input device.</summary>
    /// <remarks>Portable backends default to input-modality behavior because no Windows system setting exists on Linux.</remarks>
    public static bool KeyboardCues => false;

    /// <summary>Gets the portable value of Border.</summary>
    public static int Border => BorderDefault;

    /// <summary>Gets the portable value of BorderWidth.</summary>
    public static double BorderWidth => BorderWidthDefault;

    /// <summary>Gets the portable value of CaptionHeight.</summary>
    public static double CaptionHeight => CaptionHeightDefault;

    /// <summary>Gets the portable value of CaptionWidth.</summary>
    public static double CaptionWidth => CaptionWidthDefault;

    /// <summary>Gets the portable value of CaretWidth.</summary>
    public static double CaretWidth => CaretWidthDefault;

    /// <summary>Gets the portable value of ClientAreaAnimation.</summary>
    public static bool ClientAreaAnimation => ClientAreaAnimationDefault;

    /// <summary>Gets the portable value of ComboBoxAnimation.</summary>
    public static bool ComboBoxAnimation => ComboBoxAnimationDefault;

    /// <summary>Gets the portable value of ComboBoxPopupAnimation.</summary>
    public static PopupAnimation ComboBoxPopupAnimation => PopupAnimation.Slide;

    /// <summary>Gets the portable value of CursorHeight.</summary>
    public static double CursorHeight => CursorHeightDefault;

    /// <summary>Gets the portable value of CursorShadow.</summary>
    public static bool CursorShadow => CursorShadowDefault;

    /// <summary>Gets the portable value of CursorWidth.</summary>
    public static double CursorWidth => CursorWidthDefault;

    /// <summary>Gets the portable value of DragFullWindows.</summary>
    public static bool DragFullWindows => DragFullWindowsDefault;

    /// <summary>Gets the portable value of DropShadow.</summary>
    public static bool DropShadow => DropShadowDefault;

    /// <summary>Gets the portable value of FixedFrameHorizontalBorderHeight.</summary>
    public static double FixedFrameHorizontalBorderHeight => FixedFrameHorizontalBorderHeightDefault;

    /// <summary>Gets the portable value of FixedFrameVerticalBorderWidth.</summary>
    public static double FixedFrameVerticalBorderWidth => FixedFrameVerticalBorderWidthDefault;

    /// <summary>Gets the portable value of FlatMenu.</summary>
    public static bool FlatMenu => FlatMenuDefault;

    /// <summary>Gets the portable value of FocusBorderHeight.</summary>
    public static double FocusBorderHeight => FocusBorderHeightDefault;

    /// <summary>Gets the portable value of FocusBorderWidth.</summary>
    public static double FocusBorderWidth => FocusBorderWidthDefault;

    /// <summary>Gets the portable value of FocusHorizontalBorderHeight.</summary>
    public static double FocusHorizontalBorderHeight => FocusHorizontalBorderHeightDefault;

    /// <summary>Gets the portable value of FocusVerticalBorderWidth.</summary>
    public static double FocusVerticalBorderWidth => FocusVerticalBorderWidthDefault;

    /// <summary>Gets the portable value of ForegroundFlashCount.</summary>
    public static int ForegroundFlashCount => ForegroundFlashCountDefault;

    /// <summary>Gets the portable value of FullPrimaryScreenHeight.</summary>
    public static double FullPrimaryScreenHeight => FullPrimaryScreenHeightDefault;

    /// <summary>Gets the portable value of FullPrimaryScreenWidth.</summary>
    public static double FullPrimaryScreenWidth => FullPrimaryScreenWidthDefault;

    /// <summary>Gets the portable value of GradientCaptions.</summary>
    public static bool GradientCaptions => GradientCaptionsDefault;

    /// <summary>Gets the portable value of HighContrast.</summary>
    public static bool HighContrast => HighContrastDefault;

    /// <summary>Gets the portable value of HorizontalScrollBarButtonWidth.</summary>
    public static double HorizontalScrollBarButtonWidth => HorizontalScrollBarButtonWidthDefault;

    /// <summary>Gets the portable value of HorizontalScrollBarHeight.</summary>
    public static double HorizontalScrollBarHeight => HorizontalScrollBarHeightDefault;

    /// <summary>Gets the portable value of HorizontalScrollBarThumbWidth.</summary>
    public static double HorizontalScrollBarThumbWidth => HorizontalScrollBarThumbWidthDefault;

    /// <summary>Gets the portable value of HotTracking.</summary>
    public static bool HotTracking => HotTrackingDefault;

    /// <summary>Gets the portable value of IconGridHeight.</summary>
    public static double IconGridHeight => IconGridHeightDefault;

    /// <summary>Gets the portable value of IconGridWidth.</summary>
    public static double IconGridWidth => IconGridWidthDefault;

    /// <summary>Gets the portable value of IconHeight.</summary>
    public static double IconHeight => IconHeightDefault;

    /// <summary>Gets the portable value of IconHorizontalSpacing.</summary>
    public static double IconHorizontalSpacing => IconHorizontalSpacingDefault;

    /// <summary>Gets the portable value of IconTitleWrap.</summary>
    public static bool IconTitleWrap => IconTitleWrapDefault;

    /// <summary>Gets the portable value of IconVerticalSpacing.</summary>
    public static double IconVerticalSpacing => IconVerticalSpacingDefault;

    /// <summary>Gets the portable value of IconWidth.</summary>
    public static double IconWidth => IconWidthDefault;

    /// <summary>Gets the portable value of IsGlassEnabled.</summary>
    public static bool IsGlassEnabled => IsGlassEnabledDefault;

    /// <summary>Gets the portable value of IsImmEnabled.</summary>
    public static bool IsImmEnabled => IsImmEnabledDefault;

    /// <summary>Gets the portable value of IsMediaCenter.</summary>
    public static bool IsMediaCenter => IsMediaCenterDefault;

    /// <summary>Gets the portable value of IsMenuDropRightAligned.</summary>
    public static bool IsMenuDropRightAligned => IsMenuDropRightAlignedDefault;

    /// <summary>Gets the portable value of IsMiddleEastEnabled.</summary>
    public static bool IsMiddleEastEnabled => IsMiddleEastEnabledDefault;

    /// <summary>Gets the portable value of IsMousePresent.</summary>
    public static bool IsMousePresent => IsMousePresentDefault;

    /// <summary>Gets the portable value of IsMouseWheelPresent.</summary>
    public static bool IsMouseWheelPresent => IsMouseWheelPresentDefault;

    /// <summary>Gets the portable value of IsPenWindows.</summary>
    public static bool IsPenWindows => IsPenWindowsDefault;

    /// <summary>Gets the portable value of IsRemotelyControlled.</summary>
    public static bool IsRemotelyControlled => IsRemotelyControlledDefault;

    /// <summary>Gets the portable value of IsRemoteSession.</summary>
    public static bool IsRemoteSession => IsRemoteSessionDefault;

    /// <summary>Gets the portable value of IsSlowMachine.</summary>
    public static bool IsSlowMachine => IsSlowMachineDefault;

    /// <summary>Gets the portable value of IsTabletPC.</summary>
    public static bool IsTabletPC => IsTabletPCDefault;

    /// <summary>Gets the portable value of KanjiWindowHeight.</summary>
    public static double KanjiWindowHeight => KanjiWindowHeightDefault;

    /// <summary>Gets the portable value of KeyboardDelay.</summary>
    public static int KeyboardDelay => KeyboardDelayDefault;

    /// <summary>Gets the portable value of KeyboardPreference.</summary>
    public static bool KeyboardPreference => KeyboardPreferenceDefault;

    /// <summary>Gets the portable value of KeyboardSpeed.</summary>
    public static int KeyboardSpeed => KeyboardSpeedDefault;

    /// <summary>Gets the portable value of ListBoxSmoothScrolling.</summary>
    public static bool ListBoxSmoothScrolling => ListBoxSmoothScrollingDefault;

    /// <summary>Gets the portable value of MaximizedPrimaryScreenHeight.</summary>
    public static double MaximizedPrimaryScreenHeight => MaximizedPrimaryScreenHeightDefault;

    /// <summary>Gets the portable value of MaximizedPrimaryScreenWidth.</summary>
    public static double MaximizedPrimaryScreenWidth => MaximizedPrimaryScreenWidthDefault;

    /// <summary>Gets the portable value of MaximumWindowTrackHeight.</summary>
    public static double MaximumWindowTrackHeight => MaximumWindowTrackHeightDefault;

    /// <summary>Gets the portable value of MaximumWindowTrackWidth.</summary>
    public static double MaximumWindowTrackWidth => MaximumWindowTrackWidthDefault;

    /// <summary>Gets the portable value of MenuAnimation.</summary>
    public static bool MenuAnimation => MenuAnimationDefault;

    /// <summary>Gets the portable value of MenuBarHeight.</summary>
    public static double MenuBarHeight => MenuBarHeightDefault;

    /// <summary>Gets the portable value of MenuButtonHeight.</summary>
    public static double MenuButtonHeight => MenuButtonHeightDefault;

    /// <summary>Gets the portable value of MenuButtonWidth.</summary>
    public static double MenuButtonWidth => MenuButtonWidthDefault;

    /// <summary>Gets the portable value of MenuCheckmarkHeight.</summary>
    public static double MenuCheckmarkHeight => MenuCheckmarkHeightDefault;

    /// <summary>Gets the portable value of MenuCheckmarkWidth.</summary>
    public static double MenuCheckmarkWidth => MenuCheckmarkWidthDefault;

    /// <summary>Gets the portable value of MenuDropAlignment.</summary>
    public static bool MenuDropAlignment => MenuDropAlignmentDefault;

    /// <summary>Gets the portable value of MenuFade.</summary>
    public static bool MenuFade => MenuFadeDefault;

    /// <summary>Gets the portable value of MenuHeight.</summary>
    public static double MenuHeight => MenuHeightDefault;

    /// <summary>Gets the portable value of MenuPopupAnimation.</summary>
    public static PopupAnimation MenuPopupAnimation => PopupAnimation.Fade;

    /// <summary>Gets the portable value of MenuShowDelay.</summary>
    public static int MenuShowDelay => MenuShowDelayDefault;

    /// <summary>Gets the portable value of MenuWidth.</summary>
    public static double MenuWidth => MenuWidthDefault;

    /// <summary>Gets the portable value of MinimizeAnimation.</summary>
    public static bool MinimizeAnimation => MinimizeAnimationDefault;

    /// <summary>Gets the portable value of MinimizedGridHeight.</summary>
    public static double MinimizedGridHeight => MinimizedGridHeightDefault;

    /// <summary>Gets the portable value of MinimizedGridWidth.</summary>
    public static double MinimizedGridWidth => MinimizedGridWidthDefault;

    /// <summary>Gets the portable value of MinimizedWindowHeight.</summary>
    public static double MinimizedWindowHeight => MinimizedWindowHeightDefault;

    /// <summary>Gets the portable value of MinimizedWindowWidth.</summary>
    public static double MinimizedWindowWidth => MinimizedWindowWidthDefault;

    /// <summary>Gets the portable value of MinimumHorizontalDragDistance.</summary>
    public static double MinimumHorizontalDragDistance => MinimumHorizontalDragDistanceDefault;

    /// <summary>Gets the portable value of MinimumVerticalDragDistance.</summary>
    public static double MinimumVerticalDragDistance => MinimumVerticalDragDistanceDefault;

    /// <summary>Gets the portable value of MinimumWindowHeight.</summary>
    public static double MinimumWindowHeight => MinimumWindowHeightDefault;

    /// <summary>Gets the portable value of MinimumWindowTrackHeight.</summary>
    public static double MinimumWindowTrackHeight => MinimumWindowTrackHeightDefault;

    /// <summary>Gets the portable value of MinimumWindowTrackWidth.</summary>
    public static double MinimumWindowTrackWidth => MinimumWindowTrackWidthDefault;

    /// <summary>Gets the portable value of MinimumWindowWidth.</summary>
    public static double MinimumWindowWidth => MinimumWindowWidthDefault;

    /// <summary>Gets the portable value of MouseHoverHeight.</summary>
    public static double MouseHoverHeight => MouseHoverHeightDefault;

    /// <summary>Gets the portable value of MouseHoverTime.</summary>
    public static TimeSpan MouseHoverTime { get; } = TimeSpan.FromMilliseconds(MouseHoverTimeMilliseconds);

    /// <summary>Gets the portable value of MouseHoverWidth.</summary>
    public static double MouseHoverWidth => MouseHoverWidthDefault;

    /// <summary>Gets the portable value of PowerLineStatus.</summary>
    public static PowerLineStatus PowerLineStatus => PowerLineStatus.Online;

    /// <summary>Gets the portable value of PrimaryScreenHeight.</summary>
    public static double PrimaryScreenHeight => PrimaryScreenHeightDefault;

    /// <summary>Gets the portable value of PrimaryScreenWidth.</summary>
    public static double PrimaryScreenWidth => PrimaryScreenWidthDefault;

    /// <summary>Gets the portable value of ResizeFrameHorizontalBorderHeight.</summary>
    public static double ResizeFrameHorizontalBorderHeight => ResizeFrameHorizontalBorderHeightDefault;

    /// <summary>Gets the portable value of ResizeFrameVerticalBorderWidth.</summary>
    public static double ResizeFrameVerticalBorderWidth => ResizeFrameVerticalBorderWidthDefault;

    /// <summary>Gets the portable value of ScrollHeight.</summary>
    public static double ScrollHeight => ScrollHeightDefault;

    /// <summary>Gets the portable value of ScrollWidth.</summary>
    public static double ScrollWidth => ScrollWidthDefault;

    /// <summary>Gets the portable value of SelectionFade.</summary>
    public static bool SelectionFade => SelectionFadeDefault;

    /// <summary>Gets the portable value of ShowSounds.</summary>
    public static bool ShowSounds => ShowSoundsDefault;

    /// <summary>Gets the portable value of SmallCaptionHeight.</summary>
    public static double SmallCaptionHeight => SmallCaptionHeightDefault;

    /// <summary>Gets the portable value of SmallCaptionWidth.</summary>
    public static double SmallCaptionWidth => SmallCaptionWidthDefault;

    /// <summary>Gets the portable value of SmallIconHeight.</summary>
    public static double SmallIconHeight => SmallIconHeightDefault;

    /// <summary>Gets the portable value of SmallIconWidth.</summary>
    public static double SmallIconWidth => SmallIconWidthDefault;

    /// <summary>Gets the portable value of SmallWindowCaptionButtonHeight.</summary>
    public static double SmallWindowCaptionButtonHeight => SmallWindowCaptionButtonHeightDefault;

    /// <summary>Gets the portable value of SmallWindowCaptionButtonWidth.</summary>
    public static double SmallWindowCaptionButtonWidth => SmallWindowCaptionButtonWidthDefault;

    /// <summary>Gets the portable value of SnapToDefaultButton.</summary>
    public static bool SnapToDefaultButton => SnapToDefaultButtonDefault;

    /// <summary>Gets the portable value of StylusHotTracking.</summary>
    public static bool StylusHotTracking => StylusHotTrackingDefault;

    /// <summary>Gets the portable value of SwapButtons.</summary>
    public static bool SwapButtons => SwapButtonsDefault;

    /// <summary>Gets the portable value of ThickHorizontalBorderHeight.</summary>
    public static double ThickHorizontalBorderHeight => ThickHorizontalBorderHeightDefault;

    /// <summary>Gets the portable value of ThickVerticalBorderWidth.</summary>
    public static double ThickVerticalBorderWidth => ThickVerticalBorderWidthDefault;

    /// <summary>Gets the portable value of ThinHorizontalBorderHeight.</summary>
    public static double ThinHorizontalBorderHeight => ThinHorizontalBorderHeightDefault;

    /// <summary>Gets the portable value of ThinVerticalBorderWidth.</summary>
    public static double ThinVerticalBorderWidth => ThinVerticalBorderWidthDefault;

    /// <summary>Gets the portable value of ToolTipAnimation.</summary>
    public static bool ToolTipAnimation => ToolTipAnimationDefault;

    /// <summary>Gets the portable value of ToolTipFade.</summary>
    public static bool ToolTipFade => ToolTipFadeDefault;

    /// <summary>Gets the portable value of ToolTipPopupAnimation.</summary>
    public static PopupAnimation ToolTipPopupAnimation => PopupAnimation.Fade;

    /// <summary>Gets the portable value of UIEffects.</summary>
    public static bool UIEffects => UIEffectsDefault;

    /// <summary>Gets the portable value of UxThemeColor.</summary>
    public static string UxThemeColor => UxThemeColorDefault;

    /// <summary>Gets the portable value of UxThemeName.</summary>
    public static string UxThemeName => UxThemeNameDefault;

    /// <summary>Gets the portable value of VerticalScrollBarButtonHeight.</summary>
    public static double VerticalScrollBarButtonHeight => VerticalScrollBarButtonHeightDefault;

    /// <summary>Gets the portable value of VerticalScrollBarThumbHeight.</summary>
    public static double VerticalScrollBarThumbHeight => VerticalScrollBarThumbHeightDefault;

    /// <summary>Gets the portable value of VerticalScrollBarWidth.</summary>
    public static double VerticalScrollBarWidth => VerticalScrollBarWidthDefault;

    /// <summary>Gets the portable value of VirtualScreenHeight.</summary>
    public static double VirtualScreenHeight => VirtualScreenHeightDefault;

    /// <summary>Gets the portable value of VirtualScreenLeft.</summary>
    public static double VirtualScreenLeft => VirtualScreenLeftDefault;

    /// <summary>Gets the portable value of VirtualScreenTop.</summary>
    public static double VirtualScreenTop => VirtualScreenTopDefault;

    /// <summary>Gets the portable value of VirtualScreenWidth.</summary>
    public static double VirtualScreenWidth => VirtualScreenWidthDefault;

    /// <summary>Gets the portable value of WheelScrollLines.</summary>
    public static int WheelScrollLines => WheelScrollLinesDefault;

    /// <summary>Gets the portable value of WindowCaptionButtonHeight.</summary>
    public static double WindowCaptionButtonHeight => WindowCaptionButtonHeightDefault;

    /// <summary>Gets the portable value of WindowCaptionButtonWidth.</summary>
    public static double WindowCaptionButtonWidth => WindowCaptionButtonWidthDefault;

    /// <summary>Gets the portable value of WindowCaptionHeight.</summary>
    public static double WindowCaptionHeight => WindowCaptionHeightDefault;

    /// <summary>Gets the portable value of WindowCornerRadius.</summary>
    public static CornerRadius WindowCornerRadius { get; } = new(WindowCornerRadiusSize);

    /// <summary>Gets the portable value of WindowGlassBrush.</summary>
    public static Brush WindowGlassBrush { get; } = RPF.Presentation.FrozenBrushes.Create(DefaultGlassColor);

    /// <summary>Gets the portable value of WindowGlassColor.</summary>
    public static Color WindowGlassColor => DefaultGlassColor;

    /// <summary>Gets the portable value of WindowNonClientFrameThickness.</summary>
    public static Thickness WindowNonClientFrameThickness { get; } = new(FrameSide, FrameTop, FrameSide, FrameSide);

    /// <summary>Gets the portable value of WindowResizeBorderThickness.</summary>
    public static Thickness WindowResizeBorderThickness { get; } = new(ResizeBorderSize);

    /// <summary>Gets the portable value of WorkArea.</summary>
    public static Rect WorkArea { get; } = new(0, 0, WorkAreaWidth, WorkAreaHeight);

    /// <summary>Gets the resource key for the Border setting.</summary>
    public static ResourceKey BorderKey { get; } = new SystemResourceKey(nameof(BorderKey));

    /// <summary>Gets the resource key for the BorderWidth setting.</summary>
    public static ResourceKey BorderWidthKey { get; } = new SystemResourceKey(nameof(BorderWidthKey));

    /// <summary>Gets the resource key for the CaptionHeight setting.</summary>
    public static ResourceKey CaptionHeightKey { get; } = new SystemResourceKey(nameof(CaptionHeightKey));

    /// <summary>Gets the resource key for the CaptionWidth setting.</summary>
    public static ResourceKey CaptionWidthKey { get; } = new SystemResourceKey(nameof(CaptionWidthKey));

    /// <summary>Gets the resource key for the CaretWidth setting.</summary>
    public static ResourceKey CaretWidthKey { get; } = new SystemResourceKey(nameof(CaretWidthKey));

    /// <summary>Gets the resource key for the ClientAreaAnimation setting.</summary>
    public static ResourceKey ClientAreaAnimationKey { get; } = new SystemResourceKey(nameof(ClientAreaAnimationKey));

    /// <summary>Gets the resource key for the ComboBoxAnimation setting.</summary>
    public static ResourceKey ComboBoxAnimationKey { get; } = new SystemResourceKey(nameof(ComboBoxAnimationKey));

    /// <summary>Gets the resource key for the ComboBoxPopupAnimation setting.</summary>
    public static ResourceKey ComboBoxPopupAnimationKey { get; } = new SystemResourceKey(nameof(ComboBoxPopupAnimationKey));

    /// <summary>Gets the resource key for the CursorHeight setting.</summary>
    public static ResourceKey CursorHeightKey { get; } = new SystemResourceKey(nameof(CursorHeightKey));

    /// <summary>Gets the resource key for the CursorShadow setting.</summary>
    public static ResourceKey CursorShadowKey { get; } = new SystemResourceKey(nameof(CursorShadowKey));

    /// <summary>Gets the resource key for the CursorWidth setting.</summary>
    public static ResourceKey CursorWidthKey { get; } = new SystemResourceKey(nameof(CursorWidthKey));

    /// <summary>Gets the resource key for the DragFullWindows setting.</summary>
    public static ResourceKey DragFullWindowsKey { get; } = new SystemResourceKey(nameof(DragFullWindowsKey));

    /// <summary>Gets the resource key for the DropShadow setting.</summary>
    public static ResourceKey DropShadowKey { get; } = new SystemResourceKey(nameof(DropShadowKey));

    /// <summary>Gets the resource key for the FixedFrameHorizontalBorderHeight setting.</summary>
    public static ResourceKey FixedFrameHorizontalBorderHeightKey { get; } = new SystemResourceKey(nameof(FixedFrameHorizontalBorderHeightKey));

    /// <summary>Gets the resource key for the FixedFrameVerticalBorderWidth setting.</summary>
    public static ResourceKey FixedFrameVerticalBorderWidthKey { get; } = new SystemResourceKey(nameof(FixedFrameVerticalBorderWidthKey));

    /// <summary>Gets the resource key for the FlatMenu setting.</summary>
    public static ResourceKey FlatMenuKey { get; } = new SystemResourceKey(nameof(FlatMenuKey));

    /// <summary>Gets the resource key for the FocusBorderHeight setting.</summary>
    public static ResourceKey FocusBorderHeightKey { get; } = new SystemResourceKey(nameof(FocusBorderHeightKey));

    /// <summary>Gets the resource key for the FocusBorderWidth setting.</summary>
    public static ResourceKey FocusBorderWidthKey { get; } = new SystemResourceKey(nameof(FocusBorderWidthKey));

    /// <summary>Gets the resource key for the FocusHorizontalBorderHeight setting.</summary>
    public static ResourceKey FocusHorizontalBorderHeightKey { get; } = new SystemResourceKey(nameof(FocusHorizontalBorderHeightKey));

    /// <summary>Gets the resource key for the FocusVerticalBorderWidth setting.</summary>
    public static ResourceKey FocusVerticalBorderWidthKey { get; } = new SystemResourceKey(nameof(FocusVerticalBorderWidthKey));

    /// <summary>Gets the resource key for the ForegroundFlashCount setting.</summary>
    public static ResourceKey ForegroundFlashCountKey { get; } = new SystemResourceKey(nameof(ForegroundFlashCountKey));

    /// <summary>Gets the resource key for the FullPrimaryScreenHeight setting.</summary>
    public static ResourceKey FullPrimaryScreenHeightKey { get; } = new SystemResourceKey(nameof(FullPrimaryScreenHeightKey));

    /// <summary>Gets the resource key for the FullPrimaryScreenWidth setting.</summary>
    public static ResourceKey FullPrimaryScreenWidthKey { get; } = new SystemResourceKey(nameof(FullPrimaryScreenWidthKey));

    /// <summary>Gets the resource key for the GradientCaptions setting.</summary>
    public static ResourceKey GradientCaptionsKey { get; } = new SystemResourceKey(nameof(GradientCaptionsKey));

    /// <summary>Gets the resource key for the HighContrast setting.</summary>
    public static ResourceKey HighContrastKey { get; } = new SystemResourceKey(nameof(HighContrastKey));

    /// <summary>Gets the resource key for the HorizontalScrollBarButtonWidth setting.</summary>
    public static ResourceKey HorizontalScrollBarButtonWidthKey { get; } = new SystemResourceKey(nameof(HorizontalScrollBarButtonWidthKey));

    /// <summary>Gets the resource key for the HorizontalScrollBarHeight setting.</summary>
    public static ResourceKey HorizontalScrollBarHeightKey { get; } = new SystemResourceKey(nameof(HorizontalScrollBarHeightKey));

    /// <summary>Gets the resource key for the HorizontalScrollBarThumbWidth setting.</summary>
    public static ResourceKey HorizontalScrollBarThumbWidthKey { get; } = new SystemResourceKey(nameof(HorizontalScrollBarThumbWidthKey));

    /// <summary>Gets the resource key for the HotTracking setting.</summary>
    public static ResourceKey HotTrackingKey { get; } = new SystemResourceKey(nameof(HotTrackingKey));

    /// <summary>Gets the resource key for the IconGridHeight setting.</summary>
    public static ResourceKey IconGridHeightKey { get; } = new SystemResourceKey(nameof(IconGridHeightKey));

    /// <summary>Gets the resource key for the IconGridWidth setting.</summary>
    public static ResourceKey IconGridWidthKey { get; } = new SystemResourceKey(nameof(IconGridWidthKey));

    /// <summary>Gets the resource key for the IconHeight setting.</summary>
    public static ResourceKey IconHeightKey { get; } = new SystemResourceKey(nameof(IconHeightKey));

    /// <summary>Gets the resource key for the IconHorizontalSpacing setting.</summary>
    public static ResourceKey IconHorizontalSpacingKey { get; } = new SystemResourceKey(nameof(IconHorizontalSpacingKey));

    /// <summary>Gets the resource key for the IconTitleWrap setting.</summary>
    public static ResourceKey IconTitleWrapKey { get; } = new SystemResourceKey(nameof(IconTitleWrapKey));

    /// <summary>Gets the resource key for the IconVerticalSpacing setting.</summary>
    public static ResourceKey IconVerticalSpacingKey { get; } = new SystemResourceKey(nameof(IconVerticalSpacingKey));

    /// <summary>Gets the resource key for the IconWidth setting.</summary>
    public static ResourceKey IconWidthKey { get; } = new SystemResourceKey(nameof(IconWidthKey));

    /// <summary>Gets the resource key for the IsImmEnabled setting.</summary>
    public static ResourceKey IsImmEnabledKey { get; } = new SystemResourceKey(nameof(IsImmEnabledKey));

    /// <summary>Gets the resource key for the IsMediaCenter setting.</summary>
    public static ResourceKey IsMediaCenterKey { get; } = new SystemResourceKey(nameof(IsMediaCenterKey));

    /// <summary>Gets the resource key for the IsMenuDropRightAligned setting.</summary>
    public static ResourceKey IsMenuDropRightAlignedKey { get; } = new SystemResourceKey(nameof(IsMenuDropRightAlignedKey));

    /// <summary>Gets the resource key for the IsMiddleEastEnabled setting.</summary>
    public static ResourceKey IsMiddleEastEnabledKey { get; } = new SystemResourceKey(nameof(IsMiddleEastEnabledKey));

    /// <summary>Gets the resource key for the IsMousePresent setting.</summary>
    public static ResourceKey IsMousePresentKey { get; } = new SystemResourceKey(nameof(IsMousePresentKey));

    /// <summary>Gets the resource key for the IsMouseWheelPresent setting.</summary>
    public static ResourceKey IsMouseWheelPresentKey { get; } = new SystemResourceKey(nameof(IsMouseWheelPresentKey));

    /// <summary>Gets the resource key for the IsPenWindows setting.</summary>
    public static ResourceKey IsPenWindowsKey { get; } = new SystemResourceKey(nameof(IsPenWindowsKey));

    /// <summary>Gets the resource key for the IsRemotelyControlled setting.</summary>
    public static ResourceKey IsRemotelyControlledKey { get; } = new SystemResourceKey(nameof(IsRemotelyControlledKey));

    /// <summary>Gets the resource key for the IsRemoteSession setting.</summary>
    public static ResourceKey IsRemoteSessionKey { get; } = new SystemResourceKey(nameof(IsRemoteSessionKey));

    /// <summary>Gets the resource key for the IsSlowMachine setting.</summary>
    public static ResourceKey IsSlowMachineKey { get; } = new SystemResourceKey(nameof(IsSlowMachineKey));

    /// <summary>Gets the resource key for the IsTabletPC setting.</summary>
    public static ResourceKey IsTabletPCKey { get; } = new SystemResourceKey(nameof(IsTabletPCKey));

    /// <summary>Gets the resource key for the KanjiWindowHeight setting.</summary>
    public static ResourceKey KanjiWindowHeightKey { get; } = new SystemResourceKey(nameof(KanjiWindowHeightKey));

    /// <summary>Gets the resource key for the KeyboardCues setting.</summary>
    public static ResourceKey KeyboardCuesKey { get; } = new SystemResourceKey(nameof(KeyboardCuesKey));

    /// <summary>Gets the resource key for the KeyboardDelay setting.</summary>
    public static ResourceKey KeyboardDelayKey { get; } = new SystemResourceKey(nameof(KeyboardDelayKey));

    /// <summary>Gets the resource key for the KeyboardPreference setting.</summary>
    public static ResourceKey KeyboardPreferenceKey { get; } = new SystemResourceKey(nameof(KeyboardPreferenceKey));

    /// <summary>Gets the resource key for the KeyboardSpeed setting.</summary>
    public static ResourceKey KeyboardSpeedKey { get; } = new SystemResourceKey(nameof(KeyboardSpeedKey));

    /// <summary>Gets the resource key for the ListBoxSmoothScrolling setting.</summary>
    public static ResourceKey ListBoxSmoothScrollingKey { get; } = new SystemResourceKey(nameof(ListBoxSmoothScrollingKey));

    /// <summary>Gets the resource key for the MaximizedPrimaryScreenHeight setting.</summary>
    public static ResourceKey MaximizedPrimaryScreenHeightKey { get; } = new SystemResourceKey(nameof(MaximizedPrimaryScreenHeightKey));

    /// <summary>Gets the resource key for the MaximizedPrimaryScreenWidth setting.</summary>
    public static ResourceKey MaximizedPrimaryScreenWidthKey { get; } = new SystemResourceKey(nameof(MaximizedPrimaryScreenWidthKey));

    /// <summary>Gets the resource key for the MaximumWindowTrackHeight setting.</summary>
    public static ResourceKey MaximumWindowTrackHeightKey { get; } = new SystemResourceKey(nameof(MaximumWindowTrackHeightKey));

    /// <summary>Gets the resource key for the MaximumWindowTrackWidth setting.</summary>
    public static ResourceKey MaximumWindowTrackWidthKey { get; } = new SystemResourceKey(nameof(MaximumWindowTrackWidthKey));

    /// <summary>Gets the resource key for the MenuAnimation setting.</summary>
    public static ResourceKey MenuAnimationKey { get; } = new SystemResourceKey(nameof(MenuAnimationKey));

    /// <summary>Gets the resource key for the MenuBarHeight setting.</summary>
    public static ResourceKey MenuBarHeightKey { get; } = new SystemResourceKey(nameof(MenuBarHeightKey));

    /// <summary>Gets the resource key for the MenuButtonHeight setting.</summary>
    public static ResourceKey MenuButtonHeightKey { get; } = new SystemResourceKey(nameof(MenuButtonHeightKey));

    /// <summary>Gets the resource key for the MenuButtonWidth setting.</summary>
    public static ResourceKey MenuButtonWidthKey { get; } = new SystemResourceKey(nameof(MenuButtonWidthKey));

    /// <summary>Gets the resource key for the MenuCheckmarkHeight setting.</summary>
    public static ResourceKey MenuCheckmarkHeightKey { get; } = new SystemResourceKey(nameof(MenuCheckmarkHeightKey));

    /// <summary>Gets the resource key for the MenuCheckmarkWidth setting.</summary>
    public static ResourceKey MenuCheckmarkWidthKey { get; } = new SystemResourceKey(nameof(MenuCheckmarkWidthKey));

    /// <summary>Gets the resource key for the MenuDropAlignment setting.</summary>
    public static ResourceKey MenuDropAlignmentKey { get; } = new SystemResourceKey(nameof(MenuDropAlignmentKey));

    /// <summary>Gets the resource key for the MenuFade setting.</summary>
    public static ResourceKey MenuFadeKey { get; } = new SystemResourceKey(nameof(MenuFadeKey));

    /// <summary>Gets the resource key for the MenuHeight setting.</summary>
    public static ResourceKey MenuHeightKey { get; } = new SystemResourceKey(nameof(MenuHeightKey));

    /// <summary>Gets the resource key for the MenuPopupAnimation setting.</summary>
    public static ResourceKey MenuPopupAnimationKey { get; } = new SystemResourceKey(nameof(MenuPopupAnimationKey));

    /// <summary>Gets the resource key for the MenuShowDelay setting.</summary>
    public static ResourceKey MenuShowDelayKey { get; } = new SystemResourceKey(nameof(MenuShowDelayKey));

    /// <summary>Gets the resource key for the MenuWidth setting.</summary>
    public static ResourceKey MenuWidthKey { get; } = new SystemResourceKey(nameof(MenuWidthKey));

    /// <summary>Gets the resource key for the MinimizeAnimation setting.</summary>
    public static ResourceKey MinimizeAnimationKey { get; } = new SystemResourceKey(nameof(MinimizeAnimationKey));

    /// <summary>Gets the resource key for the MinimizedGridHeight setting.</summary>
    public static ResourceKey MinimizedGridHeightKey { get; } = new SystemResourceKey(nameof(MinimizedGridHeightKey));

    /// <summary>Gets the resource key for the MinimizedGridWidth setting.</summary>
    public static ResourceKey MinimizedGridWidthKey { get; } = new SystemResourceKey(nameof(MinimizedGridWidthKey));

    /// <summary>Gets the resource key for the MinimizedWindowHeight setting.</summary>
    public static ResourceKey MinimizedWindowHeightKey { get; } = new SystemResourceKey(nameof(MinimizedWindowHeightKey));

    /// <summary>Gets the resource key for the MinimizedWindowWidth setting.</summary>
    public static ResourceKey MinimizedWindowWidthKey { get; } = new SystemResourceKey(nameof(MinimizedWindowWidthKey));

    /// <summary>Gets the resource key for the MinimumWindowHeight setting.</summary>
    public static ResourceKey MinimumWindowHeightKey { get; } = new SystemResourceKey(nameof(MinimumWindowHeightKey));

    /// <summary>Gets the resource key for the MinimumWindowTrackHeight setting.</summary>
    public static ResourceKey MinimumWindowTrackHeightKey { get; } = new SystemResourceKey(nameof(MinimumWindowTrackHeightKey));

    /// <summary>Gets the resource key for the MinimumWindowTrackWidth setting.</summary>
    public static ResourceKey MinimumWindowTrackWidthKey { get; } = new SystemResourceKey(nameof(MinimumWindowTrackWidthKey));

    /// <summary>Gets the resource key for the MinimumWindowWidth setting.</summary>
    public static ResourceKey MinimumWindowWidthKey { get; } = new SystemResourceKey(nameof(MinimumWindowWidthKey));

    /// <summary>Gets the resource key for the MouseHoverHeight setting.</summary>
    public static ResourceKey MouseHoverHeightKey { get; } = new SystemResourceKey(nameof(MouseHoverHeightKey));

    /// <summary>Gets the resource key for the MouseHoverTime setting.</summary>
    public static ResourceKey MouseHoverTimeKey { get; } = new SystemResourceKey(nameof(MouseHoverTimeKey));

    /// <summary>Gets the resource key for the MouseHoverWidth setting.</summary>
    public static ResourceKey MouseHoverWidthKey { get; } = new SystemResourceKey(nameof(MouseHoverWidthKey));

    /// <summary>Gets the resource key for the NavigationChromeDownLevelStyle setting.</summary>
    public static ResourceKey NavigationChromeDownLevelStyleKey { get; } = new SystemResourceKey(nameof(NavigationChromeDownLevelStyleKey));

    /// <summary>Gets the resource key for the NavigationChromeStyle setting.</summary>
    public static ResourceKey NavigationChromeStyleKey { get; } = new SystemResourceKey(nameof(NavigationChromeStyleKey));

    /// <summary>Gets the resource key for the PowerLineStatus setting.</summary>
    public static ResourceKey PowerLineStatusKey { get; } = new SystemResourceKey(nameof(PowerLineStatusKey));

    /// <summary>Gets the resource key for the PrimaryScreenHeight setting.</summary>
    public static ResourceKey PrimaryScreenHeightKey { get; } = new SystemResourceKey(nameof(PrimaryScreenHeightKey));

    /// <summary>Gets the resource key for the PrimaryScreenWidth setting.</summary>
    public static ResourceKey PrimaryScreenWidthKey { get; } = new SystemResourceKey(nameof(PrimaryScreenWidthKey));

    /// <summary>Gets the resource key for the ResizeFrameHorizontalBorderHeight setting.</summary>
    public static ResourceKey ResizeFrameHorizontalBorderHeightKey { get; } = new SystemResourceKey(nameof(ResizeFrameHorizontalBorderHeightKey));

    /// <summary>Gets the resource key for the ResizeFrameVerticalBorderWidth setting.</summary>
    public static ResourceKey ResizeFrameVerticalBorderWidthKey { get; } = new SystemResourceKey(nameof(ResizeFrameVerticalBorderWidthKey));

    /// <summary>Gets the resource key for the ScrollHeight setting.</summary>
    public static ResourceKey ScrollHeightKey { get; } = new SystemResourceKey(nameof(ScrollHeightKey));

    /// <summary>Gets the resource key for the ScrollWidth setting.</summary>
    public static ResourceKey ScrollWidthKey { get; } = new SystemResourceKey(nameof(ScrollWidthKey));

    /// <summary>Gets the resource key for the SelectionFade setting.</summary>
    public static ResourceKey SelectionFadeKey { get; } = new SystemResourceKey(nameof(SelectionFadeKey));

    /// <summary>Gets the resource key for the ShowSounds setting.</summary>
    public static ResourceKey ShowSoundsKey { get; } = new SystemResourceKey(nameof(ShowSoundsKey));

    /// <summary>Gets the resource key for the SmallCaptionHeight setting.</summary>
    public static ResourceKey SmallCaptionHeightKey { get; } = new SystemResourceKey(nameof(SmallCaptionHeightKey));

    /// <summary>Gets the resource key for the SmallCaptionWidth setting.</summary>
    public static ResourceKey SmallCaptionWidthKey { get; } = new SystemResourceKey(nameof(SmallCaptionWidthKey));

    /// <summary>Gets the resource key for the SmallIconHeight setting.</summary>
    public static ResourceKey SmallIconHeightKey { get; } = new SystemResourceKey(nameof(SmallIconHeightKey));

    /// <summary>Gets the resource key for the SmallIconWidth setting.</summary>
    public static ResourceKey SmallIconWidthKey { get; } = new SystemResourceKey(nameof(SmallIconWidthKey));

    /// <summary>Gets the resource key for the SmallWindowCaptionButtonHeight setting.</summary>
    public static ResourceKey SmallWindowCaptionButtonHeightKey { get; } = new SystemResourceKey(nameof(SmallWindowCaptionButtonHeightKey));

    /// <summary>Gets the resource key for the SmallWindowCaptionButtonWidth setting.</summary>
    public static ResourceKey SmallWindowCaptionButtonWidthKey { get; } = new SystemResourceKey(nameof(SmallWindowCaptionButtonWidthKey));

    /// <summary>Gets the resource key for the SnapToDefaultButton setting.</summary>
    public static ResourceKey SnapToDefaultButtonKey { get; } = new SystemResourceKey(nameof(SnapToDefaultButtonKey));

    /// <summary>Gets the resource key for the StylusHotTracking setting.</summary>
    public static ResourceKey StylusHotTrackingKey { get; } = new SystemResourceKey(nameof(StylusHotTrackingKey));

    /// <summary>Gets the resource key for the SwapButtons setting.</summary>
    public static ResourceKey SwapButtonsKey { get; } = new SystemResourceKey(nameof(SwapButtonsKey));

    /// <summary>Gets the resource key for the ThickHorizontalBorderHeight setting.</summary>
    public static ResourceKey ThickHorizontalBorderHeightKey { get; } = new SystemResourceKey(nameof(ThickHorizontalBorderHeightKey));

    /// <summary>Gets the resource key for the ThickVerticalBorderWidth setting.</summary>
    public static ResourceKey ThickVerticalBorderWidthKey { get; } = new SystemResourceKey(nameof(ThickVerticalBorderWidthKey));

    /// <summary>Gets the resource key for the ThinHorizontalBorderHeight setting.</summary>
    public static ResourceKey ThinHorizontalBorderHeightKey { get; } = new SystemResourceKey(nameof(ThinHorizontalBorderHeightKey));

    /// <summary>Gets the resource key for the ThinVerticalBorderWidth setting.</summary>
    public static ResourceKey ThinVerticalBorderWidthKey { get; } = new SystemResourceKey(nameof(ThinVerticalBorderWidthKey));

    /// <summary>Gets the resource key for the ToolTipAnimation setting.</summary>
    public static ResourceKey ToolTipAnimationKey { get; } = new SystemResourceKey(nameof(ToolTipAnimationKey));

    /// <summary>Gets the resource key for the ToolTipFade setting.</summary>
    public static ResourceKey ToolTipFadeKey { get; } = new SystemResourceKey(nameof(ToolTipFadeKey));

    /// <summary>Gets the resource key for the ToolTipPopupAnimation setting.</summary>
    public static ResourceKey ToolTipPopupAnimationKey { get; } = new SystemResourceKey(nameof(ToolTipPopupAnimationKey));

    /// <summary>Gets the resource key for the UIEffects setting.</summary>
    public static ResourceKey UIEffectsKey { get; } = new SystemResourceKey(nameof(UIEffectsKey));

    /// <summary>Gets the resource key for the VerticalScrollBarButtonHeight setting.</summary>
    public static ResourceKey VerticalScrollBarButtonHeightKey { get; } = new SystemResourceKey(nameof(VerticalScrollBarButtonHeightKey));

    /// <summary>Gets the resource key for the VerticalScrollBarThumbHeight setting.</summary>
    public static ResourceKey VerticalScrollBarThumbHeightKey { get; } = new SystemResourceKey(nameof(VerticalScrollBarThumbHeightKey));

    /// <summary>Gets the resource key for the VerticalScrollBarWidth setting.</summary>
    public static ResourceKey VerticalScrollBarWidthKey { get; } = new SystemResourceKey(nameof(VerticalScrollBarWidthKey));

    /// <summary>Gets the resource key for the VirtualScreenHeight setting.</summary>
    public static ResourceKey VirtualScreenHeightKey { get; } = new SystemResourceKey(nameof(VirtualScreenHeightKey));

    /// <summary>Gets the resource key for the VirtualScreenLeft setting.</summary>
    public static ResourceKey VirtualScreenLeftKey { get; } = new SystemResourceKey(nameof(VirtualScreenLeftKey));

    /// <summary>Gets the resource key for the VirtualScreenTop setting.</summary>
    public static ResourceKey VirtualScreenTopKey { get; } = new SystemResourceKey(nameof(VirtualScreenTopKey));

    /// <summary>Gets the resource key for the VirtualScreenWidth setting.</summary>
    public static ResourceKey VirtualScreenWidthKey { get; } = new SystemResourceKey(nameof(VirtualScreenWidthKey));

    /// <summary>Gets the resource key for the WheelScrollLines setting.</summary>
    public static ResourceKey WheelScrollLinesKey { get; } = new SystemResourceKey(nameof(WheelScrollLinesKey));

    /// <summary>Gets the resource key for the WindowCaptionButtonHeight setting.</summary>
    public static ResourceKey WindowCaptionButtonHeightKey { get; } = new SystemResourceKey(nameof(WindowCaptionButtonHeightKey));

    /// <summary>Gets the resource key for the WindowCaptionButtonWidth setting.</summary>
    public static ResourceKey WindowCaptionButtonWidthKey { get; } = new SystemResourceKey(nameof(WindowCaptionButtonWidthKey));

    /// <summary>Gets the resource key for the WindowCaptionHeight setting.</summary>
    public static ResourceKey WindowCaptionHeightKey { get; } = new SystemResourceKey(nameof(WindowCaptionHeightKey));

    /// <summary>Gets the resource key for the WorkArea setting.</summary>
    public static ResourceKey WorkAreaKey { get; } = new SystemResourceKey(nameof(WorkAreaKey));

    /// <summary>Provides one stable resource identity without exposing mutable component-key state.</summary>
    private sealed class SystemResourceKey : ResourceKey
    {
        /// <summary>The diagnostic identity.</summary>
        private readonly string _name;

        /// <summary>Initializes a new instance of the <see cref="SystemResourceKey"/> class.</summary>
        /// <param name="name">The diagnostic identity.</param>
        internal SystemResourceKey(string name) => _name = name;

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(SystemParameters).Assembly;

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
