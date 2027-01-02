// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Controls.Primitives;

namespace System.Windows;

/// <summary>Exposes portable system presentation settings and resource keys.</summary>
/// <remarks>Values come from the desktop where RPF can read the setting and are the Windows 96-DPI defaults where it cannot; see docs/platform/system-settings.md.</remarks>
public static class SystemParameters
{
    /// <summary>A portable default component value.</summary>
    private const int MouseHoverTimeMilliseconds = 400;

    /// <summary>A portable default component value.</summary>
    private const double WindowCornerRadiusSize = 8;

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

    /// <summary>The portable default for <see cref="KeyboardCues"/>.</summary>
    private const bool KeyboardCuesDefault = false;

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
        add => SystemParameterChanges.Add(value, null);
        remove => SystemParameterChanges.Remove(value);
    }

    /// <summary>Gets the resource key used for the theme-wide keyboard focus style.</summary>
    public static ResourceKey FocusVisualStyleKey { get; } = new SystemResourceKey("FocusVisualStyle");

    /// <summary>Gets whether focus cues should remain visible independently of the latest input device.</summary>
    /// <remarks>A platform that has the setting supplies it; the others default to input-modality behavior.</remarks>
    public static bool KeyboardCues => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.KeyboardCues, KeyboardCuesDefault);

    /// <summary>Gets the value of Border.</summary>
    public static int Border => BorderDefault;

    /// <summary>Gets the value of BorderWidth.</summary>
    public static double BorderWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.BorderWidth, BorderWidthDefault);

    /// <summary>Gets the value of CaptionHeight.</summary>
    public static double CaptionHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.CaptionHeight, CaptionHeightDefault);

    /// <summary>Gets the value of CaptionWidth.</summary>
    public static double CaptionWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.CaptionWidth, CaptionWidthDefault);

    /// <summary>Gets the value of CaretWidth.</summary>
    public static double CaretWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.CaretWidth, CaretWidthDefault);

    /// <summary>Gets the value of ClientAreaAnimation.</summary>
    public static bool ClientAreaAnimation => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.ClientAreaAnimation, ClientAreaAnimationDefault);

    /// <summary>Gets the value of ComboBoxAnimation.</summary>
    public static bool ComboBoxAnimation => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.ComboBoxAnimation, ComboBoxAnimationDefault);

    /// <summary>Gets the value of ComboBoxPopupAnimation.</summary>
    public static PopupAnimation ComboBoxPopupAnimation => ComboBoxAnimation ? PopupAnimation.Slide : PopupAnimation.None;

    /// <summary>Gets the value of CursorHeight.</summary>
    public static double CursorHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.CursorHeight, CursorHeightDefault);

    /// <summary>Gets the value of CursorShadow.</summary>
    public static bool CursorShadow => CursorShadowDefault;

    /// <summary>Gets the value of CursorWidth.</summary>
    public static double CursorWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.CursorWidth, CursorWidthDefault);

    /// <summary>Gets the value of DragFullWindows.</summary>
    public static bool DragFullWindows => DragFullWindowsDefault;

    /// <summary>Gets the value of DropShadow.</summary>
    public static bool DropShadow => DropShadowDefault;

    /// <summary>Gets the value of FixedFrameHorizontalBorderHeight.</summary>
    public static double FixedFrameHorizontalBorderHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.FixedFrameHorizontalBorderHeight, FixedFrameHorizontalBorderHeightDefault);

    /// <summary>Gets the value of FixedFrameVerticalBorderWidth.</summary>
    public static double FixedFrameVerticalBorderWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.FixedFrameVerticalBorderWidth, FixedFrameVerticalBorderWidthDefault);

    /// <summary>Gets the value of FlatMenu.</summary>
    public static bool FlatMenu => FlatMenuDefault;

    /// <summary>Gets the value of FocusBorderHeight.</summary>
    public static double FocusBorderHeight => FocusBorderHeightDefault;

    /// <summary>Gets the value of FocusBorderWidth.</summary>
    public static double FocusBorderWidth => FocusBorderWidthDefault;

    /// <summary>Gets the value of FocusHorizontalBorderHeight.</summary>
    public static double FocusHorizontalBorderHeight => FocusHorizontalBorderHeightDefault;

    /// <summary>Gets the value of FocusVerticalBorderWidth.</summary>
    public static double FocusVerticalBorderWidth => FocusVerticalBorderWidthDefault;

    /// <summary>Gets the value of ForegroundFlashCount.</summary>
    public static int ForegroundFlashCount => ForegroundFlashCountDefault;

    /// <summary>Gets the value of FullPrimaryScreenHeight.</summary>
    public static double FullPrimaryScreenHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.FullPrimaryScreenHeight, FullPrimaryScreenHeightDefault);

    /// <summary>Gets the value of FullPrimaryScreenWidth.</summary>
    public static double FullPrimaryScreenWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.FullPrimaryScreenWidth, FullPrimaryScreenWidthDefault);

    /// <summary>Gets the value of GradientCaptions.</summary>
    public static bool GradientCaptions => GradientCaptionsDefault;

    /// <summary>Gets a value indicating whether the user asked the desktop for high contrast.</summary>
    public static bool HighContrast => SystemHighContrast.Current;

    /// <summary>Gets the value of HorizontalScrollBarButtonWidth.</summary>
    public static double HorizontalScrollBarButtonWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.HorizontalScrollBarButtonWidth, HorizontalScrollBarButtonWidthDefault);

    /// <summary>Gets the value of HorizontalScrollBarHeight.</summary>
    public static double HorizontalScrollBarHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.HorizontalScrollBarHeight, HorizontalScrollBarHeightDefault);

    /// <summary>Gets the value of HorizontalScrollBarThumbWidth.</summary>
    public static double HorizontalScrollBarThumbWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.HorizontalScrollBarThumbWidth, HorizontalScrollBarThumbWidthDefault);

    /// <summary>Gets the value of HotTracking.</summary>
    public static bool HotTracking => HotTrackingDefault;

    /// <summary>Gets the value of IconGridHeight.</summary>
    public static double IconGridHeight => IconGridHeightDefault;

    /// <summary>Gets the value of IconGridWidth.</summary>
    public static double IconGridWidth => IconGridWidthDefault;

    /// <summary>Gets the value of IconHeight.</summary>
    public static double IconHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.IconHeight, IconHeightDefault);

    /// <summary>Gets the value of IconHorizontalSpacing.</summary>
    public static double IconHorizontalSpacing => IconHorizontalSpacingDefault;

    /// <summary>Gets the value of IconTitleWrap.</summary>
    public static bool IconTitleWrap => IconTitleWrapDefault;

    /// <summary>Gets the value of IconVerticalSpacing.</summary>
    public static double IconVerticalSpacing => IconVerticalSpacingDefault;

    /// <summary>Gets the value of IconWidth.</summary>
    public static double IconWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.IconWidth, IconWidthDefault);

    /// <summary>Gets the value of IsGlassEnabled.</summary>
    public static bool IsGlassEnabled => IsGlassEnabledDefault;

    /// <summary>Gets the value of IsImmEnabled.</summary>
    public static bool IsImmEnabled => IsImmEnabledDefault;

    /// <summary>Gets the value of IsMediaCenter.</summary>
    public static bool IsMediaCenter => IsMediaCenterDefault;

    /// <summary>Gets the value of IsMenuDropRightAligned.</summary>
    public static bool IsMenuDropRightAligned => IsMenuDropRightAlignedDefault;

    /// <summary>Gets the value of IsMiddleEastEnabled.</summary>
    public static bool IsMiddleEastEnabled => IsMiddleEastEnabledDefault;

    /// <summary>Gets the value of IsMousePresent.</summary>
    public static bool IsMousePresent => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.IsMousePresent, IsMousePresentDefault);

    /// <summary>Gets the value of IsMouseWheelPresent.</summary>
    public static bool IsMouseWheelPresent => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.IsMouseWheelPresent, IsMouseWheelPresentDefault);

    /// <summary>Gets the value of IsPenWindows.</summary>
    public static bool IsPenWindows => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.IsPenWindows, IsPenWindowsDefault);

    /// <summary>Gets the value of IsRemotelyControlled.</summary>
    public static bool IsRemotelyControlled => IsRemotelyControlledDefault;

    /// <summary>Gets the value of IsRemoteSession.</summary>
    public static bool IsRemoteSession => IsRemoteSessionDefault;

    /// <summary>Gets the value of IsSlowMachine.</summary>
    public static bool IsSlowMachine => IsSlowMachineDefault;

    /// <summary>Gets the value of IsTabletPC.</summary>
    public static bool IsTabletPC => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.IsTabletPC, IsTabletPCDefault);

    /// <summary>Gets the value of KanjiWindowHeight.</summary>
    public static double KanjiWindowHeight => KanjiWindowHeightDefault;

    /// <summary>Gets the value of KeyboardDelay.</summary>
    public static int KeyboardDelay => SystemMetrics.GetInt32(RPF.Presentation.SystemMetric.KeyboardDelay, KeyboardDelayDefault);

    /// <summary>Gets the value of KeyboardPreference.</summary>
    public static bool KeyboardPreference => KeyboardPreferenceDefault;

    /// <summary>Gets the value of KeyboardSpeed.</summary>
    public static int KeyboardSpeed => SystemMetrics.GetInt32(RPF.Presentation.SystemMetric.KeyboardSpeed, KeyboardSpeedDefault);

    /// <summary>Gets the value of ListBoxSmoothScrolling.</summary>
    public static bool ListBoxSmoothScrolling => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.ListBoxSmoothScrolling, ListBoxSmoothScrollingDefault);

    /// <summary>Gets the value of MaximizedPrimaryScreenHeight.</summary>
    public static double MaximizedPrimaryScreenHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.MaximizedPrimaryScreenHeight, MaximizedPrimaryScreenHeightDefault);

    /// <summary>Gets the value of MaximizedPrimaryScreenWidth.</summary>
    public static double MaximizedPrimaryScreenWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.MaximizedPrimaryScreenWidth, MaximizedPrimaryScreenWidthDefault);

    /// <summary>Gets the value of MaximumWindowTrackHeight.</summary>
    public static double MaximumWindowTrackHeight => MaximumWindowTrackHeightDefault;

    /// <summary>Gets the value of MaximumWindowTrackWidth.</summary>
    public static double MaximumWindowTrackWidth => MaximumWindowTrackWidthDefault;

    /// <summary>Gets the value of MenuAnimation.</summary>
    public static bool MenuAnimation => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.MenuAnimation, MenuAnimationDefault);

    /// <summary>Gets the value of MenuBarHeight.</summary>
    public static double MenuBarHeight => MenuBarHeightDefault;

    /// <summary>Gets the value of MenuButtonHeight.</summary>
    public static double MenuButtonHeight => MenuButtonHeightDefault;

    /// <summary>Gets the value of MenuButtonWidth.</summary>
    public static double MenuButtonWidth => MenuButtonWidthDefault;

    /// <summary>Gets the value of MenuCheckmarkHeight.</summary>
    public static double MenuCheckmarkHeight => MenuCheckmarkHeightDefault;

    /// <summary>Gets the value of MenuCheckmarkWidth.</summary>
    public static double MenuCheckmarkWidth => MenuCheckmarkWidthDefault;

    /// <summary>Gets the value of MenuDropAlignment.</summary>
    public static bool MenuDropAlignment => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.MenuDropAlignment, MenuDropAlignmentDefault);

    /// <summary>Gets the value of MenuFade.</summary>
    public static bool MenuFade => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.MenuFade, MenuFadeDefault);

    /// <summary>Gets the value of MenuHeight.</summary>
    public static double MenuHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.MenuHeight, MenuHeightDefault);

    /// <summary>Gets the value of MenuPopupAnimation.</summary>
    public static PopupAnimation MenuPopupAnimation => GetMenuPopupAnimation();

    /// <summary>Gets the value of MenuShowDelay.</summary>
    public static int MenuShowDelay => SystemMetrics.GetInt32(RPF.Presentation.SystemMetric.MenuShowDelay, MenuShowDelayDefault);

    /// <summary>Gets the value of MenuWidth.</summary>
    public static double MenuWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.MenuWidth, MenuWidthDefault);

    /// <summary>Gets the value of MinimizeAnimation.</summary>
    public static bool MinimizeAnimation => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.MinimizeAnimation, MinimizeAnimationDefault);

    /// <summary>Gets the value of MinimizedGridHeight.</summary>
    public static double MinimizedGridHeight => MinimizedGridHeightDefault;

    /// <summary>Gets the value of MinimizedGridWidth.</summary>
    public static double MinimizedGridWidth => MinimizedGridWidthDefault;

    /// <summary>Gets the value of MinimizedWindowHeight.</summary>
    public static double MinimizedWindowHeight => MinimizedWindowHeightDefault;

    /// <summary>Gets the value of MinimizedWindowWidth.</summary>
    public static double MinimizedWindowWidth => MinimizedWindowWidthDefault;

    /// <summary>Gets the value of MinimumHorizontalDragDistance.</summary>
    public static double MinimumHorizontalDragDistance => SystemMetrics.Get(RPF.Presentation.SystemMetric.MinimumHorizontalDragDistance, MinimumHorizontalDragDistanceDefault);

    /// <summary>Gets the value of MinimumVerticalDragDistance.</summary>
    public static double MinimumVerticalDragDistance => SystemMetrics.Get(RPF.Presentation.SystemMetric.MinimumVerticalDragDistance, MinimumVerticalDragDistanceDefault);

    /// <summary>Gets the value of MinimumWindowHeight.</summary>
    public static double MinimumWindowHeight => MinimumWindowHeightDefault;

    /// <summary>Gets the value of MinimumWindowTrackHeight.</summary>
    public static double MinimumWindowTrackHeight => MinimumWindowTrackHeightDefault;

    /// <summary>Gets the value of MinimumWindowTrackWidth.</summary>
    public static double MinimumWindowTrackWidth => MinimumWindowTrackWidthDefault;

    /// <summary>Gets the value of MinimumWindowWidth.</summary>
    public static double MinimumWindowWidth => MinimumWindowWidthDefault;

    /// <summary>Gets the value of MouseHoverHeight.</summary>
    public static double MouseHoverHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.MouseHoverHeight, MouseHoverHeightDefault);

    /// <summary>Gets the value of MouseHoverTime.</summary>
    public static TimeSpan MouseHoverTime => TimeSpan.FromMilliseconds(SystemMetrics.GetInt32(RPF.Presentation.SystemMetric.MouseHoverTime, MouseHoverTimeMilliseconds));

    /// <summary>Gets the value of MouseHoverWidth.</summary>
    public static double MouseHoverWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.MouseHoverWidth, MouseHoverWidthDefault);

    /// <summary>Gets the value of PowerLineStatus.</summary>
    public static PowerLineStatus PowerLineStatus => PowerLineStatus.Online;

    /// <summary>Gets the value of PrimaryScreenHeight.</summary>
    public static double PrimaryScreenHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.PrimaryScreenHeight, PrimaryScreenHeightDefault);

    /// <summary>Gets the value of PrimaryScreenWidth.</summary>
    public static double PrimaryScreenWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.PrimaryScreenWidth, PrimaryScreenWidthDefault);

    /// <summary>Gets the value of ResizeFrameHorizontalBorderHeight.</summary>
    public static double ResizeFrameHorizontalBorderHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.ResizeFrameHorizontalBorderHeight, ResizeFrameHorizontalBorderHeightDefault);

    /// <summary>Gets the value of ResizeFrameVerticalBorderWidth.</summary>
    public static double ResizeFrameVerticalBorderWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.ResizeFrameVerticalBorderWidth, ResizeFrameVerticalBorderWidthDefault);

    /// <summary>Gets the value of ScrollHeight.</summary>
    public static double ScrollHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.ScrollHeight, ScrollHeightDefault);

    /// <summary>Gets the value of ScrollWidth.</summary>
    public static double ScrollWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.ScrollWidth, ScrollWidthDefault);

    /// <summary>Gets the value of SelectionFade.</summary>
    public static bool SelectionFade => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.SelectionFade, SelectionFadeDefault);

    /// <summary>Gets the value of ShowSounds.</summary>
    public static bool ShowSounds => ShowSoundsDefault;

    /// <summary>Gets the value of SmallCaptionHeight.</summary>
    public static double SmallCaptionHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallCaptionHeight, SmallCaptionHeightDefault);

    /// <summary>Gets the value of SmallCaptionWidth.</summary>
    public static double SmallCaptionWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallCaptionWidth, SmallCaptionWidthDefault);

    /// <summary>Gets the value of SmallIconHeight.</summary>
    public static double SmallIconHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallIconHeight, SmallIconHeightDefault);

    /// <summary>Gets the value of SmallIconWidth.</summary>
    public static double SmallIconWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallIconWidth, SmallIconWidthDefault);

    /// <summary>Gets the value of SmallWindowCaptionButtonHeight.</summary>
    public static double SmallWindowCaptionButtonHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallWindowCaptionButtonHeight, SmallWindowCaptionButtonHeightDefault);

    /// <summary>Gets the value of SmallWindowCaptionButtonWidth.</summary>
    public static double SmallWindowCaptionButtonWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.SmallWindowCaptionButtonWidth, SmallWindowCaptionButtonWidthDefault);

    /// <summary>Gets the value of SnapToDefaultButton.</summary>
    public static bool SnapToDefaultButton => SnapToDefaultButtonDefault;

    /// <summary>Gets the value of StylusHotTracking.</summary>
    public static bool StylusHotTracking => StylusHotTrackingDefault;

    /// <summary>Gets the value of SwapButtons.</summary>
    public static bool SwapButtons => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.SwapButtons, SwapButtonsDefault);

    /// <summary>Gets the value of ThickHorizontalBorderHeight.</summary>
    public static double ThickHorizontalBorderHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.ThickHorizontalBorderHeight, ThickHorizontalBorderHeightDefault);

    /// <summary>Gets the value of ThickVerticalBorderWidth.</summary>
    public static double ThickVerticalBorderWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.ThickVerticalBorderWidth, ThickVerticalBorderWidthDefault);

    /// <summary>Gets the value of ThinHorizontalBorderHeight.</summary>
    public static double ThinHorizontalBorderHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.ThinHorizontalBorderHeight, ThinHorizontalBorderHeightDefault);

    /// <summary>Gets the value of ThinVerticalBorderWidth.</summary>
    public static double ThinVerticalBorderWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.ThinVerticalBorderWidth, ThinVerticalBorderWidthDefault);

    /// <summary>Gets the value of ToolTipAnimation.</summary>
    public static bool ToolTipAnimation => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.ToolTipAnimation, ToolTipAnimationDefault);

    /// <summary>Gets the value of ToolTipFade.</summary>
    public static bool ToolTipFade => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.ToolTipFade, ToolTipFadeDefault);

    /// <summary>Gets the value of ToolTipPopupAnimation.</summary>
    public static PopupAnimation ToolTipPopupAnimation => ToolTipAnimation && ToolTipFade ? PopupAnimation.Fade : PopupAnimation.None;

    /// <summary>Gets the value of UIEffects.</summary>
    public static bool UIEffects => SystemMetrics.GetBoolean(RPF.Presentation.SystemMetric.UIEffects, UIEffectsDefault);

    /// <summary>Gets the value of UxThemeColor.</summary>
    public static string UxThemeColor => UxThemeInfo.Color;

    /// <summary>Gets the value of UxThemeName.</summary>
    public static string UxThemeName => UxThemeInfo.Name;

    /// <summary>Gets the value of VerticalScrollBarButtonHeight.</summary>
    public static double VerticalScrollBarButtonHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.VerticalScrollBarButtonHeight, VerticalScrollBarButtonHeightDefault);

    /// <summary>Gets the value of VerticalScrollBarThumbHeight.</summary>
    public static double VerticalScrollBarThumbHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.VerticalScrollBarThumbHeight, VerticalScrollBarThumbHeightDefault);

    /// <summary>Gets the value of VerticalScrollBarWidth.</summary>
    public static double VerticalScrollBarWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.VerticalScrollBarWidth, VerticalScrollBarWidthDefault);

    /// <summary>Gets the value of VirtualScreenHeight.</summary>
    public static double VirtualScreenHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.VirtualScreenHeight, VirtualScreenHeightDefault);

    /// <summary>Gets the value of VirtualScreenLeft.</summary>
    public static double VirtualScreenLeft => SystemMetrics.Get(RPF.Presentation.SystemMetric.VirtualScreenLeft, VirtualScreenLeftDefault);

    /// <summary>Gets the value of VirtualScreenTop.</summary>
    public static double VirtualScreenTop => SystemMetrics.Get(RPF.Presentation.SystemMetric.VirtualScreenTop, VirtualScreenTopDefault);

    /// <summary>Gets the value of VirtualScreenWidth.</summary>
    public static double VirtualScreenWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.VirtualScreenWidth, VirtualScreenWidthDefault);

    /// <summary>Gets the value of WheelScrollLines.</summary>
    public static int WheelScrollLines => SystemMetrics.GetInt32(RPF.Presentation.SystemMetric.WheelScrollLines, WheelScrollLinesDefault);

    /// <summary>Gets the value of WindowCaptionButtonHeight.</summary>
    public static double WindowCaptionButtonHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.WindowCaptionButtonHeight, WindowCaptionButtonHeightDefault);

    /// <summary>Gets the value of WindowCaptionButtonWidth.</summary>
    public static double WindowCaptionButtonWidth => SystemMetrics.Get(RPF.Presentation.SystemMetric.WindowCaptionButtonWidth, WindowCaptionButtonWidthDefault);

    /// <summary>Gets the value of WindowCaptionHeight.</summary>
    public static double WindowCaptionHeight => SystemMetrics.Get(RPF.Presentation.SystemMetric.WindowCaptionHeight, WindowCaptionHeightDefault);

    /// <summary>Gets the value of WindowCornerRadius.</summary>
    public static CornerRadius WindowCornerRadius { get; } = new(WindowCornerRadiusSize);

    /// <summary>Gets the value of WindowGlassBrush.</summary>
    public static Brush WindowGlassBrush { get; } = RPF.Presentation.FrozenBrushes.Create(DefaultGlassColor);

    /// <summary>Gets the value of WindowGlassColor.</summary>
    public static Color WindowGlassColor => DefaultGlassColor;

    /// <summary>Gets the value of WindowNonClientFrameThickness.</summary>
    public static Thickness WindowNonClientFrameThickness => SystemMetrics.GetWindowFrame(
        includeCaption: true,
        ResizeFrameVerticalBorderWidthDefault,
        ResizeFrameHorizontalBorderHeightDefault,
        WindowCaptionHeightDefault);

    /// <summary>Gets the value of WindowResizeBorderThickness.</summary>
    public static Thickness WindowResizeBorderThickness => SystemMetrics.GetWindowFrame(
        includeCaption: false,
        ResizeFrameVerticalBorderWidthDefault,
        ResizeFrameHorizontalBorderHeightDefault,
        WindowCaptionHeightDefault);

    /// <summary>Gets the value of WorkArea.</summary>
    public static Rect WorkArea => SystemMetrics.GetWorkArea(new(0, 0, WorkAreaWidth, WorkAreaHeight));

    /// <summary>Gets the resource key for the Border setting.</summary>
    public static ResourceKey BorderKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(Border), static () => Border);

    /// <summary>Gets the resource key for the BorderWidth setting.</summary>
    public static ResourceKey BorderWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(BorderWidth), static () => BorderWidth);

    /// <summary>Gets the resource key for the CaptionHeight setting.</summary>
    public static ResourceKey CaptionHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CaptionHeight), static () => CaptionHeight);

    /// <summary>Gets the resource key for the CaptionWidth setting.</summary>
    public static ResourceKey CaptionWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CaptionWidth), static () => CaptionWidth);

    /// <summary>Gets the resource key for the CaretWidth setting.</summary>
    public static ResourceKey CaretWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CaretWidth), static () => CaretWidth);

    /// <summary>Gets the resource key for the ClientAreaAnimation setting.</summary>
    public static ResourceKey ClientAreaAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ClientAreaAnimation), static () => ClientAreaAnimation);

    /// <summary>Gets the resource key for the ComboBoxAnimation setting.</summary>
    public static ResourceKey ComboBoxAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ComboBoxAnimation), static () => ComboBoxAnimation);

    /// <summary>Gets the resource key for the ComboBoxPopupAnimation setting.</summary>
    public static ResourceKey ComboBoxPopupAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ComboBoxPopupAnimation), static () => ComboBoxPopupAnimation);

    /// <summary>Gets the resource key for the CursorHeight setting.</summary>
    public static ResourceKey CursorHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CursorHeight), static () => CursorHeight);

    /// <summary>Gets the resource key for the CursorShadow setting.</summary>
    public static ResourceKey CursorShadowKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CursorShadow), static () => CursorShadow);

    /// <summary>Gets the resource key for the CursorWidth setting.</summary>
    public static ResourceKey CursorWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(CursorWidth), static () => CursorWidth);

    /// <summary>Gets the resource key for the DragFullWindows setting.</summary>
    public static ResourceKey DragFullWindowsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(DragFullWindows), static () => DragFullWindows);

    /// <summary>Gets the resource key for the DropShadow setting.</summary>
    public static ResourceKey DropShadowKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(DropShadow), static () => DropShadow);

    /// <summary>Gets the resource key for the FixedFrameHorizontalBorderHeight setting.</summary>
    public static ResourceKey FixedFrameHorizontalBorderHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(FixedFrameHorizontalBorderHeight), static () => FixedFrameHorizontalBorderHeight);

    /// <summary>Gets the resource key for the FixedFrameVerticalBorderWidth setting.</summary>
    public static ResourceKey FixedFrameVerticalBorderWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(FixedFrameVerticalBorderWidth), static () => FixedFrameVerticalBorderWidth);

    /// <summary>Gets the resource key for the FlatMenu setting.</summary>
    public static ResourceKey FlatMenuKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FlatMenu), static () => FlatMenu);

    /// <summary>Gets the resource key for the FocusBorderHeight setting.</summary>
    public static ResourceKey FocusBorderHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FocusBorderHeight), static () => FocusBorderHeight);

    /// <summary>Gets the resource key for the FocusBorderWidth setting.</summary>
    public static ResourceKey FocusBorderWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FocusBorderWidth), static () => FocusBorderWidth);

    /// <summary>Gets the resource key for the FocusHorizontalBorderHeight setting.</summary>
    public static ResourceKey FocusHorizontalBorderHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(FocusHorizontalBorderHeight), static () => FocusHorizontalBorderHeight);

    /// <summary>Gets the resource key for the FocusVerticalBorderWidth setting.</summary>
    public static ResourceKey FocusVerticalBorderWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FocusVerticalBorderWidth), static () => FocusVerticalBorderWidth);

    /// <summary>Gets the resource key for the ForegroundFlashCount setting.</summary>
    public static ResourceKey ForegroundFlashCountKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ForegroundFlashCount), static () => ForegroundFlashCount);

    /// <summary>Gets the resource key for the FullPrimaryScreenHeight setting.</summary>
    public static ResourceKey FullPrimaryScreenHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FullPrimaryScreenHeight), static () => FullPrimaryScreenHeight);

    /// <summary>Gets the resource key for the FullPrimaryScreenWidth setting.</summary>
    public static ResourceKey FullPrimaryScreenWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(FullPrimaryScreenWidth), static () => FullPrimaryScreenWidth);

    /// <summary>Gets the resource key for the GradientCaptions setting.</summary>
    public static ResourceKey GradientCaptionsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(GradientCaptions), static () => GradientCaptions);

    /// <summary>Gets the resource key for the HighContrast setting.</summary>
    public static ResourceKey HighContrastKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(HighContrast), static () => HighContrast);

    /// <summary>Gets the resource key for the HorizontalScrollBarButtonWidth setting.</summary>
    public static ResourceKey HorizontalScrollBarButtonWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(HorizontalScrollBarButtonWidth), static () => HorizontalScrollBarButtonWidth);

    /// <summary>Gets the resource key for the HorizontalScrollBarHeight setting.</summary>
    public static ResourceKey HorizontalScrollBarHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(HorizontalScrollBarHeight), static () => HorizontalScrollBarHeight);

    /// <summary>Gets the resource key for the HorizontalScrollBarThumbWidth setting.</summary>
    public static ResourceKey HorizontalScrollBarThumbWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(HorizontalScrollBarThumbWidth), static () => HorizontalScrollBarThumbWidth);

    /// <summary>Gets the resource key for the HotTracking setting.</summary>
    public static ResourceKey HotTrackingKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(HotTracking), static () => HotTracking);

    /// <summary>Gets the resource key for the IconGridHeight setting.</summary>
    public static ResourceKey IconGridHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconGridHeight), static () => IconGridHeight);

    /// <summary>Gets the resource key for the IconGridWidth setting.</summary>
    public static ResourceKey IconGridWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconGridWidth), static () => IconGridWidth);

    /// <summary>Gets the resource key for the IconHeight setting.</summary>
    public static ResourceKey IconHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconHeight), static () => IconHeight);

    /// <summary>Gets the resource key for the IconHorizontalSpacing setting.</summary>
    public static ResourceKey IconHorizontalSpacingKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconHorizontalSpacing), static () => IconHorizontalSpacing);

    /// <summary>Gets the resource key for the IconTitleWrap setting.</summary>
    public static ResourceKey IconTitleWrapKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconTitleWrap), static () => IconTitleWrap);

    /// <summary>Gets the resource key for the IconVerticalSpacing setting.</summary>
    public static ResourceKey IconVerticalSpacingKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconVerticalSpacing), static () => IconVerticalSpacing);

    /// <summary>Gets the resource key for the IconWidth setting.</summary>
    public static ResourceKey IconWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IconWidth), static () => IconWidth);

    /// <summary>Gets the resource key for the IsImmEnabled setting.</summary>
    public static ResourceKey IsImmEnabledKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsImmEnabled), static () => IsImmEnabled);

    /// <summary>Gets the resource key for the IsMediaCenter setting.</summary>
    public static ResourceKey IsMediaCenterKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsMediaCenter), static () => IsMediaCenter);

    /// <summary>Gets the resource key for the IsMenuDropRightAligned setting.</summary>
    public static ResourceKey IsMenuDropRightAlignedKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsMenuDropRightAligned), static () => IsMenuDropRightAligned);

    /// <summary>Gets the resource key for the IsMiddleEastEnabled setting.</summary>
    public static ResourceKey IsMiddleEastEnabledKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsMiddleEastEnabled), static () => IsMiddleEastEnabled);

    /// <summary>Gets the resource key for the IsMousePresent setting.</summary>
    public static ResourceKey IsMousePresentKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsMousePresent), static () => IsMousePresent);

    /// <summary>Gets the resource key for the IsMouseWheelPresent setting.</summary>
    public static ResourceKey IsMouseWheelPresentKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsMouseWheelPresent), static () => IsMouseWheelPresent);

    /// <summary>Gets the resource key for the IsPenWindows setting.</summary>
    public static ResourceKey IsPenWindowsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsPenWindows), static () => IsPenWindows);

    /// <summary>Gets the resource key for the IsRemotelyControlled setting.</summary>
    public static ResourceKey IsRemotelyControlledKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsRemotelyControlled), static () => IsRemotelyControlled);

    /// <summary>Gets the resource key for the IsRemoteSession setting.</summary>
    public static ResourceKey IsRemoteSessionKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsRemoteSession), static () => IsRemoteSession);

    /// <summary>Gets the resource key for the IsSlowMachine setting.</summary>
    public static ResourceKey IsSlowMachineKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsSlowMachine), static () => IsSlowMachine);

    /// <summary>Gets the resource key for the IsTabletPC setting.</summary>
    public static ResourceKey IsTabletPCKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(IsTabletPC), static () => IsTabletPC);

    /// <summary>Gets the resource key for the KanjiWindowHeight setting.</summary>
    public static ResourceKey KanjiWindowHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(KanjiWindowHeight), static () => KanjiWindowHeight);

    /// <summary>Gets the resource key for the KeyboardCues setting.</summary>
    public static ResourceKey KeyboardCuesKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(KeyboardCues), static () => KeyboardCues);

    /// <summary>Gets the resource key for the KeyboardDelay setting.</summary>
    public static ResourceKey KeyboardDelayKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(KeyboardDelay), static () => KeyboardDelay);

    /// <summary>Gets the resource key for the KeyboardPreference setting.</summary>
    public static ResourceKey KeyboardPreferenceKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(KeyboardPreference), static () => KeyboardPreference);

    /// <summary>Gets the resource key for the KeyboardSpeed setting.</summary>
    public static ResourceKey KeyboardSpeedKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(KeyboardSpeed), static () => KeyboardSpeed);

    /// <summary>Gets the resource key for the ListBoxSmoothScrolling setting.</summary>
    public static ResourceKey ListBoxSmoothScrollingKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ListBoxSmoothScrolling), static () => ListBoxSmoothScrolling);

    /// <summary>Gets the resource key for the MaximizedPrimaryScreenHeight setting.</summary>
    public static ResourceKey MaximizedPrimaryScreenHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(MaximizedPrimaryScreenHeight), static () => MaximizedPrimaryScreenHeight);

    /// <summary>Gets the resource key for the MaximizedPrimaryScreenWidth setting.</summary>
    public static ResourceKey MaximizedPrimaryScreenWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(MaximizedPrimaryScreenWidth), static () => MaximizedPrimaryScreenWidth);

    /// <summary>Gets the resource key for the MaximumWindowTrackHeight setting.</summary>
    public static ResourceKey MaximumWindowTrackHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MaximumWindowTrackHeight), static () => MaximumWindowTrackHeight);

    /// <summary>Gets the resource key for the MaximumWindowTrackWidth setting.</summary>
    public static ResourceKey MaximumWindowTrackWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MaximumWindowTrackWidth), static () => MaximumWindowTrackWidth);

    /// <summary>Gets the resource key for the MenuAnimation setting.</summary>
    public static ResourceKey MenuAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuAnimation), static () => MenuAnimation);

    /// <summary>Gets the resource key for the MenuBarHeight setting.</summary>
    public static ResourceKey MenuBarHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuBarHeight), static () => MenuBarHeight);

    /// <summary>Gets the resource key for the MenuButtonHeight setting.</summary>
    public static ResourceKey MenuButtonHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuButtonHeight), static () => MenuButtonHeight);

    /// <summary>Gets the resource key for the MenuButtonWidth setting.</summary>
    public static ResourceKey MenuButtonWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuButtonWidth), static () => MenuButtonWidth);

    /// <summary>Gets the resource key for the MenuCheckmarkHeight setting.</summary>
    public static ResourceKey MenuCheckmarkHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuCheckmarkHeight), static () => MenuCheckmarkHeight);

    /// <summary>Gets the resource key for the MenuCheckmarkWidth setting.</summary>
    public static ResourceKey MenuCheckmarkWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuCheckmarkWidth), static () => MenuCheckmarkWidth);

    /// <summary>Gets the resource key for the MenuDropAlignment setting.</summary>
    public static ResourceKey MenuDropAlignmentKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuDropAlignment), static () => MenuDropAlignment);

    /// <summary>Gets the resource key for the MenuFade setting.</summary>
    public static ResourceKey MenuFadeKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuFade), static () => MenuFade);

    /// <summary>Gets the resource key for the MenuHeight setting.</summary>
    public static ResourceKey MenuHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuHeight), static () => MenuHeight);

    /// <summary>Gets the resource key for the MenuPopupAnimation setting.</summary>
    public static ResourceKey MenuPopupAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuPopupAnimation), static () => MenuPopupAnimation);

    /// <summary>Gets the resource key for the MenuShowDelay setting.</summary>
    public static ResourceKey MenuShowDelayKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuShowDelay), static () => MenuShowDelay);

    /// <summary>Gets the resource key for the MenuWidth setting.</summary>
    public static ResourceKey MenuWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MenuWidth), static () => MenuWidth);

    /// <summary>Gets the resource key for the MinimizeAnimation setting.</summary>
    public static ResourceKey MinimizeAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimizeAnimation), static () => MinimizeAnimation);

    /// <summary>Gets the resource key for the MinimizedGridHeight setting.</summary>
    public static ResourceKey MinimizedGridHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimizedGridHeight), static () => MinimizedGridHeight);

    /// <summary>Gets the resource key for the MinimizedGridWidth setting.</summary>
    public static ResourceKey MinimizedGridWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimizedGridWidth), static () => MinimizedGridWidth);

    /// <summary>Gets the resource key for the MinimizedWindowHeight setting.</summary>
    public static ResourceKey MinimizedWindowHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimizedWindowHeight), static () => MinimizedWindowHeight);

    /// <summary>Gets the resource key for the MinimizedWindowWidth setting.</summary>
    public static ResourceKey MinimizedWindowWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimizedWindowWidth), static () => MinimizedWindowWidth);

    /// <summary>Gets the resource key for the MinimumWindowHeight setting.</summary>
    public static ResourceKey MinimumWindowHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimumWindowHeight), static () => MinimumWindowHeight);

    /// <summary>Gets the resource key for the MinimumWindowTrackHeight setting.</summary>
    public static ResourceKey MinimumWindowTrackHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimumWindowTrackHeight), static () => MinimumWindowTrackHeight);

    /// <summary>Gets the resource key for the MinimumWindowTrackWidth setting.</summary>
    public static ResourceKey MinimumWindowTrackWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimumWindowTrackWidth), static () => MinimumWindowTrackWidth);

    /// <summary>Gets the resource key for the MinimumWindowWidth setting.</summary>
    public static ResourceKey MinimumWindowWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MinimumWindowWidth), static () => MinimumWindowWidth);

    /// <summary>Gets the resource key for the MouseHoverHeight setting.</summary>
    public static ResourceKey MouseHoverHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MouseHoverHeight), static () => MouseHoverHeight);

    /// <summary>Gets the resource key for the MouseHoverTime setting.</summary>
    public static ResourceKey MouseHoverTimeKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MouseHoverTime), static () => MouseHoverTime);

    /// <summary>Gets the resource key for the MouseHoverWidth setting.</summary>
    public static ResourceKey MouseHoverWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(MouseHoverWidth), static () => MouseHoverWidth);

    /// <summary>Gets the resource key for the NavigationChromeDownLevelStyle setting.</summary>
    public static ResourceKey NavigationChromeDownLevelStyleKey { get; } = new SystemResourceKey("NavigationChromeDownLevelStyle");

    /// <summary>Gets the resource key for the NavigationChromeStyle setting.</summary>
    public static ResourceKey NavigationChromeStyleKey { get; } = new SystemResourceKey("NavigationChromeStyle");

    /// <summary>Gets the resource key for the PowerLineStatus setting.</summary>
    public static ResourceKey PowerLineStatusKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(PowerLineStatus), static () => PowerLineStatus);

    /// <summary>Gets the resource key for the PrimaryScreenHeight setting.</summary>
    public static ResourceKey PrimaryScreenHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(PrimaryScreenHeight), static () => PrimaryScreenHeight);

    /// <summary>Gets the resource key for the PrimaryScreenWidth setting.</summary>
    public static ResourceKey PrimaryScreenWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(PrimaryScreenWidth), static () => PrimaryScreenWidth);

    /// <summary>Gets the resource key for the ResizeFrameHorizontalBorderHeight setting.</summary>
    public static ResourceKey ResizeFrameHorizontalBorderHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(ResizeFrameHorizontalBorderHeight), static () => ResizeFrameHorizontalBorderHeight);

    /// <summary>Gets the resource key for the ResizeFrameVerticalBorderWidth setting.</summary>
    public static ResourceKey ResizeFrameVerticalBorderWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(ResizeFrameVerticalBorderWidth), static () => ResizeFrameVerticalBorderWidth);

    /// <summary>Gets the resource key for the ScrollHeight setting.</summary>
    public static ResourceKey ScrollHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ScrollHeight), static () => ScrollHeight);

    /// <summary>Gets the resource key for the ScrollWidth setting.</summary>
    public static ResourceKey ScrollWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ScrollWidth), static () => ScrollWidth);

    /// <summary>Gets the resource key for the SelectionFade setting.</summary>
    public static ResourceKey SelectionFadeKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SelectionFade), static () => SelectionFade);

    /// <summary>Gets the resource key for the ShowSounds setting.</summary>
    public static ResourceKey ShowSoundsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ShowSounds), static () => ShowSounds);

    /// <summary>Gets the resource key for the SmallCaptionHeight setting.</summary>
    public static ResourceKey SmallCaptionHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallCaptionHeight), static () => SmallCaptionHeight);

    /// <summary>Gets the resource key for the SmallCaptionWidth setting.</summary>
    public static ResourceKey SmallCaptionWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallCaptionWidth), static () => SmallCaptionWidth);

    /// <summary>Gets the resource key for the SmallIconHeight setting.</summary>
    public static ResourceKey SmallIconHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallIconHeight), static () => SmallIconHeight);

    /// <summary>Gets the resource key for the SmallIconWidth setting.</summary>
    public static ResourceKey SmallIconWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallIconWidth), static () => SmallIconWidth);

    /// <summary>Gets the resource key for the SmallWindowCaptionButtonHeight setting.</summary>
    public static ResourceKey SmallWindowCaptionButtonHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallWindowCaptionButtonHeight), static () => SmallWindowCaptionButtonHeight);

    /// <summary>Gets the resource key for the SmallWindowCaptionButtonWidth setting.</summary>
    public static ResourceKey SmallWindowCaptionButtonWidthKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(SmallWindowCaptionButtonWidth), static () => SmallWindowCaptionButtonWidth);

    /// <summary>Gets the resource key for the SnapToDefaultButton setting.</summary>
    public static ResourceKey SnapToDefaultButtonKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SnapToDefaultButton), static () => SnapToDefaultButton);

    /// <summary>Gets the resource key for the StylusHotTracking setting.</summary>
    public static ResourceKey StylusHotTrackingKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(StylusHotTracking), static () => StylusHotTracking);

    /// <summary>Gets the resource key for the SwapButtons setting.</summary>
    public static ResourceKey SwapButtonsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(SwapButtons), static () => SwapButtons);

    /// <summary>Gets the resource key for the ThickHorizontalBorderHeight setting.</summary>
    public static ResourceKey ThickHorizontalBorderHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(ThickHorizontalBorderHeight), static () => ThickHorizontalBorderHeight);

    /// <summary>Gets the resource key for the ThickVerticalBorderWidth setting.</summary>
    public static ResourceKey ThickVerticalBorderWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ThickVerticalBorderWidth), static () => ThickVerticalBorderWidth);

    /// <summary>Gets the resource key for the ThinHorizontalBorderHeight setting.</summary>
    public static ResourceKey ThinHorizontalBorderHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(ThinHorizontalBorderHeight), static () => ThinHorizontalBorderHeight);

    /// <summary>Gets the resource key for the ThinVerticalBorderWidth setting.</summary>
    public static ResourceKey ThinVerticalBorderWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ThinVerticalBorderWidth), static () => ThinVerticalBorderWidth);

    /// <summary>Gets the resource key for the ToolTipAnimation setting.</summary>
    public static ResourceKey ToolTipAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ToolTipAnimation), static () => ToolTipAnimation);

    /// <summary>Gets the resource key for the ToolTipFade setting.</summary>
    public static ResourceKey ToolTipFadeKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ToolTipFade), static () => ToolTipFade);

    /// <summary>Gets the resource key for the ToolTipPopupAnimation setting.</summary>
    public static ResourceKey ToolTipPopupAnimationKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(ToolTipPopupAnimation), static () => ToolTipPopupAnimation);

    /// <summary>Gets the resource key for the UIEffects setting.</summary>
    public static ResourceKey UIEffectsKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(UIEffects), static () => UIEffects);

    /// <summary>Gets the resource key for the VerticalScrollBarButtonHeight setting.</summary>
    public static ResourceKey VerticalScrollBarButtonHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(VerticalScrollBarButtonHeight), static () => VerticalScrollBarButtonHeight);

    /// <summary>Gets the resource key for the VerticalScrollBarThumbHeight setting.</summary>
    public static ResourceKey VerticalScrollBarThumbHeightKey { get; } =
        new SystemValueResourceKey(typeof(SystemParameters), nameof(VerticalScrollBarThumbHeight), static () => VerticalScrollBarThumbHeight);

    /// <summary>Gets the resource key for the VerticalScrollBarWidth setting.</summary>
    public static ResourceKey VerticalScrollBarWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(VerticalScrollBarWidth), static () => VerticalScrollBarWidth);

    /// <summary>Gets the resource key for the VirtualScreenHeight setting.</summary>
    public static ResourceKey VirtualScreenHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(VirtualScreenHeight), static () => VirtualScreenHeight);

    /// <summary>Gets the resource key for the VirtualScreenLeft setting.</summary>
    public static ResourceKey VirtualScreenLeftKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(VirtualScreenLeft), static () => VirtualScreenLeft);

    /// <summary>Gets the resource key for the VirtualScreenTop setting.</summary>
    public static ResourceKey VirtualScreenTopKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(VirtualScreenTop), static () => VirtualScreenTop);

    /// <summary>Gets the resource key for the VirtualScreenWidth setting.</summary>
    public static ResourceKey VirtualScreenWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(VirtualScreenWidth), static () => VirtualScreenWidth);

    /// <summary>Gets the resource key for the WheelScrollLines setting.</summary>
    public static ResourceKey WheelScrollLinesKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(WheelScrollLines), static () => WheelScrollLines);

    /// <summary>Gets the resource key for the WindowCaptionButtonHeight setting.</summary>
    public static ResourceKey WindowCaptionButtonHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(WindowCaptionButtonHeight), static () => WindowCaptionButtonHeight);

    /// <summary>Gets the resource key for the WindowCaptionButtonWidth setting.</summary>
    public static ResourceKey WindowCaptionButtonWidthKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(WindowCaptionButtonWidth), static () => WindowCaptionButtonWidth);

    /// <summary>Gets the resource key for the WindowCaptionHeight setting.</summary>
    public static ResourceKey WindowCaptionHeightKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(WindowCaptionHeight), static () => WindowCaptionHeight);

    /// <summary>Gets the resource key for the WorkArea setting.</summary>
    public static ResourceKey WorkAreaKey { get; } = new SystemValueResourceKey(typeof(SystemParameters), nameof(WorkArea), static () => WorkArea);

    /// <summary>Gets the animation of menus: none when menus are not animated, otherwise a fade or a scroll, as WPF does.</summary>
    /// <returns>The animation.</returns>
    private static PopupAnimation GetMenuPopupAnimation()
    {
        if (!MenuAnimation)
        {
            return PopupAnimation.None;
        }

        return MenuFade ? PopupAnimation.Fade : PopupAnimation.Scroll;
    }

    /// <summary>Provides one stable resource identity for a style the theme supplies, which resource lookup finds in the theme resources.</summary>
    [TypeConverter(typeof(SystemKeyConverter))]
    private sealed class SystemResourceKey : ResourceKey, IStaticMemberKey
    {
        /// <summary>The diagnostic identity.</summary>
        private readonly string _name;

        /// <summary>Initializes a new instance of the <see cref="SystemResourceKey"/> class.</summary>
        /// <param name="name">The diagnostic identity.</param>
        internal SystemResourceKey(string name) => _name = name;

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(SystemParameters).Assembly;

        /// <inheritdoc/>
        public Type OwnerType => typeof(SystemParameters);

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
