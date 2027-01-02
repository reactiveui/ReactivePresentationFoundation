// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the system colors and brushes. Values follow the installed desktop palette; unsupported desktop colors use Windows light-theme defaults.</summary>
public static class SystemColors
{
    /// <summary>The key that is returned while inactive selection highlight brush keys are supported.</summary>
    private static readonly ResourceKey InactiveSelectionHighlightBrushResourceKey =
        new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveSelectionHighlightBrush), static () => InactiveSelectionHighlightBrush);

    /// <summary>The key that is returned while inactive selection highlight text brush keys are supported.</summary>
    private static readonly ResourceKey InactiveSelectionHighlightTextBrushResourceKey =
        new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveSelectionHighlightTextBrush), static () => InactiveSelectionHighlightTextBrush);

    /// <summary>Gets the system color named AccentColor.</summary>
    public static Color AccentColor => SystemColorPalette.GetColor(nameof(AccentColor));

    /// <summary>Gets the system color named AccentColorDark1.</summary>
    public static Color AccentColorDark1 => SystemColorPalette.GetColor(nameof(AccentColorDark1));

    /// <summary>Gets the system color named AccentColorDark2.</summary>
    public static Color AccentColorDark2 => SystemColorPalette.GetColor(nameof(AccentColorDark2));

    /// <summary>Gets the system color named AccentColorDark3.</summary>
    public static Color AccentColorDark3 => SystemColorPalette.GetColor(nameof(AccentColorDark3));

    /// <summary>Gets the system color named AccentColorLight1.</summary>
    public static Color AccentColorLight1 => SystemColorPalette.GetColor(nameof(AccentColorLight1));

    /// <summary>Gets the system color named AccentColorLight2.</summary>
    public static Color AccentColorLight2 => SystemColorPalette.GetColor(nameof(AccentColorLight2));

    /// <summary>Gets the system color named AccentColorLight3.</summary>
    public static Color AccentColorLight3 => SystemColorPalette.GetColor(nameof(AccentColorLight3));

    /// <summary>Gets the system color named ActiveBorderColor.</summary>
    public static Color ActiveBorderColor => SystemColorPalette.GetColor(nameof(ActiveBorderColor));

    /// <summary>Gets the system color named ActiveCaptionColor.</summary>
    public static Color ActiveCaptionColor => SystemColorPalette.GetColor(nameof(ActiveCaptionColor));

    /// <summary>Gets the system color named ActiveCaptionTextColor.</summary>
    public static Color ActiveCaptionTextColor => SystemColorPalette.GetColor(nameof(ActiveCaptionTextColor));

    /// <summary>Gets the system color named AppWorkspaceColor.</summary>
    public static Color AppWorkspaceColor => SystemColorPalette.GetColor(nameof(AppWorkspaceColor));

    /// <summary>Gets the system color named ControlColor.</summary>
    public static Color ControlColor => SystemColorPalette.GetColor(nameof(ControlColor));

    /// <summary>Gets the system color named ControlDarkColor.</summary>
    public static Color ControlDarkColor => SystemColorPalette.GetColor(nameof(ControlDarkColor));

    /// <summary>Gets the system color named ControlDarkDarkColor.</summary>
    public static Color ControlDarkDarkColor => SystemColorPalette.GetColor(nameof(ControlDarkDarkColor));

    /// <summary>Gets the system color named ControlLightColor.</summary>
    public static Color ControlLightColor => SystemColorPalette.GetColor(nameof(ControlLightColor));

    /// <summary>Gets the system color named ControlLightLightColor.</summary>
    public static Color ControlLightLightColor => SystemColorPalette.GetColor(nameof(ControlLightLightColor));

    /// <summary>Gets the system color named ControlTextColor.</summary>
    public static Color ControlTextColor => SystemColorPalette.GetColor(nameof(ControlTextColor));

    /// <summary>Gets the system color named DesktopColor.</summary>
    public static Color DesktopColor => SystemColorPalette.GetColor(nameof(DesktopColor));

    /// <summary>Gets the system color named GradientActiveCaptionColor.</summary>
    public static Color GradientActiveCaptionColor => SystemColorPalette.GetColor(nameof(GradientActiveCaptionColor));

    /// <summary>Gets the system color named GradientInactiveCaptionColor.</summary>
    public static Color GradientInactiveCaptionColor => SystemColorPalette.GetColor(nameof(GradientInactiveCaptionColor));

    /// <summary>Gets the system color named GrayTextColor.</summary>
    public static Color GrayTextColor => SystemColorPalette.GetColor(nameof(GrayTextColor));

    /// <summary>Gets the system color named HighlightColor.</summary>
    public static Color HighlightColor => SystemColorPalette.GetColor(nameof(HighlightColor));

    /// <summary>Gets the system color named HighlightTextColor.</summary>
    public static Color HighlightTextColor => SystemColorPalette.GetColor(nameof(HighlightTextColor));

    /// <summary>Gets the system color named HotTrackColor.</summary>
    public static Color HotTrackColor => SystemColorPalette.GetColor(nameof(HotTrackColor));

    /// <summary>Gets the system color named InactiveBorderColor.</summary>
    public static Color InactiveBorderColor => SystemColorPalette.GetColor(nameof(InactiveBorderColor));

    /// <summary>Gets the system color named InactiveCaptionColor.</summary>
    public static Color InactiveCaptionColor => SystemColorPalette.GetColor(nameof(InactiveCaptionColor));

    /// <summary>Gets the system color named InactiveCaptionTextColor.</summary>
    public static Color InactiveCaptionTextColor => SystemColorPalette.GetColor(nameof(InactiveCaptionTextColor));

    /// <summary>Gets the system color named InfoColor.</summary>
    public static Color InfoColor => SystemColorPalette.GetColor(nameof(InfoColor));

    /// <summary>Gets the system color named InfoTextColor.</summary>
    public static Color InfoTextColor => SystemColorPalette.GetColor(nameof(InfoTextColor));

    /// <summary>Gets the system color named MenuBarColor.</summary>
    public static Color MenuBarColor => SystemColorPalette.GetColor(nameof(MenuBarColor));

    /// <summary>Gets the system color named MenuColor.</summary>
    public static Color MenuColor => SystemColorPalette.GetColor(nameof(MenuColor));

    /// <summary>Gets the system color named MenuHighlightColor.</summary>
    public static Color MenuHighlightColor => SystemColorPalette.GetColor(nameof(MenuHighlightColor));

    /// <summary>Gets the system color named MenuTextColor.</summary>
    public static Color MenuTextColor => SystemColorPalette.GetColor(nameof(MenuTextColor));

    /// <summary>Gets the system color named ScrollBarColor.</summary>
    public static Color ScrollBarColor => SystemColorPalette.GetColor(nameof(ScrollBarColor));

    /// <summary>Gets the system color named WindowColor.</summary>
    public static Color WindowColor => SystemColorPalette.GetColor(nameof(WindowColor));

    /// <summary>Gets the system color named WindowFrameColor.</summary>
    public static Color WindowFrameColor => SystemColorPalette.GetColor(nameof(WindowFrameColor));

    /// <summary>Gets the system color named WindowTextColor.</summary>
    public static Color WindowTextColor => SystemColorPalette.GetColor(nameof(WindowTextColor));

    /// <summary>Gets the frozen brush for the system color named AccentColor.</summary>
    public static SolidColorBrush AccentColorBrush => SystemColorPalette.GetBrush(nameof(AccentColor));

    /// <summary>Gets the frozen brush for the system color named AccentColorDark1.</summary>
    public static SolidColorBrush AccentColorDark1Brush => SystemColorPalette.GetBrush(nameof(AccentColorDark1));

    /// <summary>Gets the frozen brush for the system color named AccentColorDark2.</summary>
    public static SolidColorBrush AccentColorDark2Brush => SystemColorPalette.GetBrush(nameof(AccentColorDark2));

    /// <summary>Gets the frozen brush for the system color named AccentColorDark3.</summary>
    public static SolidColorBrush AccentColorDark3Brush => SystemColorPalette.GetBrush(nameof(AccentColorDark3));

    /// <summary>Gets the frozen brush for the system color named AccentColorLight1.</summary>
    public static SolidColorBrush AccentColorLight1Brush => SystemColorPalette.GetBrush(nameof(AccentColorLight1));

    /// <summary>Gets the frozen brush for the system color named AccentColorLight2.</summary>
    public static SolidColorBrush AccentColorLight2Brush => SystemColorPalette.GetBrush(nameof(AccentColorLight2));

    /// <summary>Gets the frozen brush for the system color named AccentColorLight3.</summary>
    public static SolidColorBrush AccentColorLight3Brush => SystemColorPalette.GetBrush(nameof(AccentColorLight3));

    /// <summary>Gets the frozen brush for the system color named ActiveBorderColor.</summary>
    public static SolidColorBrush ActiveBorderBrush => SystemColorPalette.GetBrush(nameof(ActiveBorderColor));

    /// <summary>Gets the frozen brush for the system color named ActiveCaptionColor.</summary>
    public static SolidColorBrush ActiveCaptionBrush => SystemColorPalette.GetBrush(nameof(ActiveCaptionColor));

    /// <summary>Gets the frozen brush for the system color named ActiveCaptionTextColor.</summary>
    public static SolidColorBrush ActiveCaptionTextBrush => SystemColorPalette.GetBrush(nameof(ActiveCaptionTextColor));

    /// <summary>Gets the frozen brush for the system color named AppWorkspaceColor.</summary>
    public static SolidColorBrush AppWorkspaceBrush => SystemColorPalette.GetBrush(nameof(AppWorkspaceColor));

    /// <summary>Gets the frozen brush for the system color named ControlColor.</summary>
    public static SolidColorBrush ControlBrush => SystemColorPalette.GetBrush(nameof(ControlColor));

    /// <summary>Gets the frozen brush for the system color named ControlDarkColor.</summary>
    public static SolidColorBrush ControlDarkBrush => SystemColorPalette.GetBrush(nameof(ControlDarkColor));

    /// <summary>Gets the frozen brush for the system color named ControlDarkDarkColor.</summary>
    public static SolidColorBrush ControlDarkDarkBrush => SystemColorPalette.GetBrush(nameof(ControlDarkDarkColor));

    /// <summary>Gets the frozen brush for the system color named ControlLightColor.</summary>
    public static SolidColorBrush ControlLightBrush => SystemColorPalette.GetBrush(nameof(ControlLightColor));

    /// <summary>Gets the frozen brush for the system color named ControlLightLightColor.</summary>
    public static SolidColorBrush ControlLightLightBrush => SystemColorPalette.GetBrush(nameof(ControlLightLightColor));

    /// <summary>Gets the frozen brush for the system color named ControlTextColor.</summary>
    public static SolidColorBrush ControlTextBrush => SystemColorPalette.GetBrush(nameof(ControlTextColor));

    /// <summary>Gets the frozen brush for the system color named DesktopColor.</summary>
    public static SolidColorBrush DesktopBrush => SystemColorPalette.GetBrush(nameof(DesktopColor));

    /// <summary>Gets the frozen brush for the system color named GradientActiveCaptionColor.</summary>
    public static SolidColorBrush GradientActiveCaptionBrush => SystemColorPalette.GetBrush(nameof(GradientActiveCaptionColor));

    /// <summary>Gets the frozen brush for the system color named GradientInactiveCaptionColor.</summary>
    public static SolidColorBrush GradientInactiveCaptionBrush => SystemColorPalette.GetBrush(nameof(GradientInactiveCaptionColor));

    /// <summary>Gets the frozen brush for the system color named GrayTextColor.</summary>
    public static SolidColorBrush GrayTextBrush => SystemColorPalette.GetBrush(nameof(GrayTextColor));

    /// <summary>Gets the frozen brush for the system color named HighlightColor.</summary>
    public static SolidColorBrush HighlightBrush => SystemColorPalette.GetBrush(nameof(HighlightColor));

    /// <summary>Gets the frozen brush for the system color named HighlightTextColor.</summary>
    public static SolidColorBrush HighlightTextBrush => SystemColorPalette.GetBrush(nameof(HighlightTextColor));

    /// <summary>Gets the frozen brush for the system color named HotTrackColor.</summary>
    public static SolidColorBrush HotTrackBrush => SystemColorPalette.GetBrush(nameof(HotTrackColor));

    /// <summary>Gets the frozen brush for the system color named InactiveBorderColor.</summary>
    public static SolidColorBrush InactiveBorderBrush => SystemColorPalette.GetBrush(nameof(InactiveBorderColor));

    /// <summary>Gets the frozen brush for the system color named InactiveCaptionColor.</summary>
    public static SolidColorBrush InactiveCaptionBrush => SystemColorPalette.GetBrush(nameof(InactiveCaptionColor));

    /// <summary>Gets the frozen brush for the system color named InactiveCaptionTextColor.</summary>
    public static SolidColorBrush InactiveCaptionTextBrush => SystemColorPalette.GetBrush(nameof(InactiveCaptionTextColor));

    /// <summary>Gets the frozen brush for the system color named InfoColor.</summary>
    public static SolidColorBrush InfoBrush => SystemColorPalette.GetBrush(nameof(InfoColor));

    /// <summary>Gets the frozen brush for the system color named InfoTextColor.</summary>
    public static SolidColorBrush InfoTextBrush => SystemColorPalette.GetBrush(nameof(InfoTextColor));

    /// <summary>Gets the frozen brush for the system color named MenuBarColor.</summary>
    public static SolidColorBrush MenuBarBrush => SystemColorPalette.GetBrush(nameof(MenuBarColor));

    /// <summary>Gets the frozen brush for the system color named MenuColor.</summary>
    public static SolidColorBrush MenuBrush => SystemColorPalette.GetBrush(nameof(MenuColor));

    /// <summary>Gets the frozen brush for the system color named MenuHighlightColor.</summary>
    public static SolidColorBrush MenuHighlightBrush => SystemColorPalette.GetBrush(nameof(MenuHighlightColor));

    /// <summary>Gets the frozen brush for the system color named MenuTextColor.</summary>
    public static SolidColorBrush MenuTextBrush => SystemColorPalette.GetBrush(nameof(MenuTextColor));

    /// <summary>Gets the frozen brush for the system color named ScrollBarColor.</summary>
    public static SolidColorBrush ScrollBarBrush => SystemColorPalette.GetBrush(nameof(ScrollBarColor));

    /// <summary>Gets the frozen brush for the system color named WindowColor.</summary>
    public static SolidColorBrush WindowBrush => SystemColorPalette.GetBrush(nameof(WindowColor));

    /// <summary>Gets the frozen brush for the system color named WindowFrameColor.</summary>
    public static SolidColorBrush WindowFrameBrush => SystemColorPalette.GetBrush(nameof(WindowFrameColor));

    /// <summary>Gets the frozen brush for the system color named WindowTextColor.</summary>
    public static SolidColorBrush WindowTextBrush => SystemColorPalette.GetBrush(nameof(WindowTextColor));

    /// <summary>Gets the frozen brush for the inactive selection highlight.</summary>
    public static SolidColorBrush InactiveSelectionHighlightBrush => SystemColorPalette.GetBrush("InactiveSelectionHighlight");

    /// <summary>Gets the frozen brush for the inactive selection highlight text.</summary>
    public static SolidColorBrush InactiveSelectionHighlightTextBrush => SystemColorPalette.GetBrush("InactiveSelectionHighlightText");

    /// <summary>Gets the resource key named AccentColorBrushKey.</summary>
    public static ResourceKey AccentColorBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorBrush), static () => AccentColorBrush);

    /// <summary>Gets the resource key named AccentColorDark1BrushKey.</summary>
    public static ResourceKey AccentColorDark1BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark1BrushKey), static () => AccentColorDark1Brush);

    /// <summary>Gets the resource key named AccentColorDark1Key.</summary>
    public static ResourceKey AccentColorDark1Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark1Key), static () => AccentColorDark1);

    /// <summary>Gets the resource key named AccentColorDark2BrushKey.</summary>
    public static ResourceKey AccentColorDark2BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark2BrushKey), static () => AccentColorDark2Brush);

    /// <summary>Gets the resource key named AccentColorDark2Key.</summary>
    public static ResourceKey AccentColorDark2Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark2Key), static () => AccentColorDark2);

    /// <summary>Gets the resource key named AccentColorDark3BrushKey.</summary>
    public static ResourceKey AccentColorDark3BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark3BrushKey), static () => AccentColorDark3Brush);

    /// <summary>Gets the resource key named AccentColorDark3Key.</summary>
    public static ResourceKey AccentColorDark3Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorDark3Key), static () => AccentColorDark3);

    /// <summary>Gets the resource key named AccentColorKey.</summary>
    public static ResourceKey AccentColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColor), static () => AccentColor);

    /// <summary>Gets the resource key named AccentColorLight1BrushKey.</summary>
    public static ResourceKey AccentColorLight1BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight1BrushKey), static () => AccentColorLight1Brush);

    /// <summary>Gets the resource key named AccentColorLight1Key.</summary>
    public static ResourceKey AccentColorLight1Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight1Key), static () => AccentColorLight1);

    /// <summary>Gets the resource key named AccentColorLight2BrushKey.</summary>
    public static ResourceKey AccentColorLight2BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight2BrushKey), static () => AccentColorLight2Brush);

    /// <summary>Gets the resource key named AccentColorLight2Key.</summary>
    public static ResourceKey AccentColorLight2Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight2Key), static () => AccentColorLight2);

    /// <summary>Gets the resource key named AccentColorLight3BrushKey.</summary>
    public static ResourceKey AccentColorLight3BrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight3BrushKey), static () => AccentColorLight3Brush);

    /// <summary>Gets the resource key named AccentColorLight3Key.</summary>
    public static ResourceKey AccentColorLight3Key { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AccentColorLight3Key), static () => AccentColorLight3);

    /// <summary>Gets the resource key named ActiveBorderBrushKey.</summary>
    public static ResourceKey ActiveBorderBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveBorderBrush), static () => ActiveBorderBrush);

    /// <summary>Gets the resource key named ActiveBorderColorKey.</summary>
    public static ResourceKey ActiveBorderColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveBorderColor), static () => ActiveBorderColor);

    /// <summary>Gets the resource key named ActiveCaptionBrushKey.</summary>
    public static ResourceKey ActiveCaptionBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveCaptionBrush), static () => ActiveCaptionBrush);

    /// <summary>Gets the resource key named ActiveCaptionColorKey.</summary>
    public static ResourceKey ActiveCaptionColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveCaptionColor), static () => ActiveCaptionColor);

    /// <summary>Gets the resource key named ActiveCaptionTextBrushKey.</summary>
    public static ResourceKey ActiveCaptionTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveCaptionTextBrush), static () => ActiveCaptionTextBrush);

    /// <summary>Gets the resource key named ActiveCaptionTextColorKey.</summary>
    public static ResourceKey ActiveCaptionTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ActiveCaptionTextColor), static () => ActiveCaptionTextColor);

    /// <summary>Gets the resource key named AppWorkspaceBrushKey.</summary>
    public static ResourceKey AppWorkspaceBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AppWorkspaceBrush), static () => AppWorkspaceBrush);

    /// <summary>Gets the resource key named AppWorkspaceColorKey.</summary>
    public static ResourceKey AppWorkspaceColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(AppWorkspaceColor), static () => AppWorkspaceColor);

    /// <summary>Gets the resource key named ControlBrushKey.</summary>
    public static ResourceKey ControlBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlBrush), static () => ControlBrush);

    /// <summary>Gets the resource key named ControlColorKey.</summary>
    public static ResourceKey ControlColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlColor), static () => ControlColor);

    /// <summary>Gets the resource key named ControlDarkBrushKey.</summary>
    public static ResourceKey ControlDarkBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlDarkBrush), static () => ControlDarkBrush);

    /// <summary>Gets the resource key named ControlDarkColorKey.</summary>
    public static ResourceKey ControlDarkColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlDarkColor), static () => ControlDarkColor);

    /// <summary>Gets the resource key named ControlDarkDarkBrushKey.</summary>
    public static ResourceKey ControlDarkDarkBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlDarkDarkBrush), static () => ControlDarkDarkBrush);

    /// <summary>Gets the resource key named ControlDarkDarkColorKey.</summary>
    public static ResourceKey ControlDarkDarkColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlDarkDarkColor), static () => ControlDarkDarkColor);

    /// <summary>Gets the resource key named ControlLightBrushKey.</summary>
    public static ResourceKey ControlLightBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlLightBrush), static () => ControlLightBrush);

    /// <summary>Gets the resource key named ControlLightColorKey.</summary>
    public static ResourceKey ControlLightColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlLightColor), static () => ControlLightColor);

    /// <summary>Gets the resource key named ControlLightLightBrushKey.</summary>
    public static ResourceKey ControlLightLightBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlLightLightBrush), static () => ControlLightLightBrush);

    /// <summary>Gets the resource key named ControlLightLightColorKey.</summary>
    public static ResourceKey ControlLightLightColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlLightLightColor), static () => ControlLightLightColor);

    /// <summary>Gets the resource key named ControlTextBrushKey.</summary>
    public static ResourceKey ControlTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlTextBrush), static () => ControlTextBrush);

    /// <summary>Gets the resource key named ControlTextColorKey.</summary>
    public static ResourceKey ControlTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ControlTextColor), static () => ControlTextColor);

    /// <summary>Gets the resource key named DesktopBrushKey.</summary>
    public static ResourceKey DesktopBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(DesktopBrush), static () => DesktopBrush);

    /// <summary>Gets the resource key named DesktopColorKey.</summary>
    public static ResourceKey DesktopColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(DesktopColor), static () => DesktopColor);

    /// <summary>Gets the resource key named GradientActiveCaptionBrushKey.</summary>
    public static ResourceKey GradientActiveCaptionBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(GradientActiveCaptionBrush), static () => GradientActiveCaptionBrush);

    /// <summary>Gets the resource key named GradientActiveCaptionColorKey.</summary>
    public static ResourceKey GradientActiveCaptionColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(GradientActiveCaptionColor), static () => GradientActiveCaptionColor);

    /// <summary>Gets the resource key named GradientInactiveCaptionBrushKey.</summary>
    public static ResourceKey GradientInactiveCaptionBrushKey { get; } =
        new SystemValueResourceKey(typeof(SystemColors), nameof(GradientInactiveCaptionBrush), static () => GradientInactiveCaptionBrush);

    /// <summary>Gets the resource key named GradientInactiveCaptionColorKey.</summary>
    public static ResourceKey GradientInactiveCaptionColorKey { get; } =
        new SystemValueResourceKey(typeof(SystemColors), nameof(GradientInactiveCaptionColor), static () => GradientInactiveCaptionColor);

    /// <summary>Gets the resource key named GrayTextBrushKey.</summary>
    public static ResourceKey GrayTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(GrayTextBrush), static () => GrayTextBrush);

    /// <summary>Gets the resource key named GrayTextColorKey.</summary>
    public static ResourceKey GrayTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(GrayTextColor), static () => GrayTextColor);

    /// <summary>Gets the resource key named HighlightBrushKey.</summary>
    public static ResourceKey HighlightBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HighlightBrush), static () => HighlightBrush);

    /// <summary>Gets the resource key named HighlightColorKey.</summary>
    public static ResourceKey HighlightColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HighlightColor), static () => HighlightColor);

    /// <summary>Gets the resource key named HighlightTextBrushKey.</summary>
    public static ResourceKey HighlightTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HighlightTextBrush), static () => HighlightTextBrush);

    /// <summary>Gets the resource key named HighlightTextColorKey.</summary>
    public static ResourceKey HighlightTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HighlightTextColor), static () => HighlightTextColor);

    /// <summary>Gets the resource key named HotTrackBrushKey.</summary>
    public static ResourceKey HotTrackBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HotTrackBrush), static () => HotTrackBrush);

    /// <summary>Gets the resource key named HotTrackColorKey.</summary>
    public static ResourceKey HotTrackColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(HotTrackColor), static () => HotTrackColor);

    /// <summary>Gets the resource key named InactiveBorderBrushKey.</summary>
    public static ResourceKey InactiveBorderBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveBorderBrush), static () => InactiveBorderBrush);

    /// <summary>Gets the resource key named InactiveBorderColorKey.</summary>
    public static ResourceKey InactiveBorderColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveBorderColor), static () => InactiveBorderColor);

    /// <summary>Gets the resource key named InactiveCaptionBrushKey.</summary>
    public static ResourceKey InactiveCaptionBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveCaptionBrush), static () => InactiveCaptionBrush);

    /// <summary>Gets the resource key named InactiveCaptionColorKey.</summary>
    public static ResourceKey InactiveCaptionColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveCaptionColor), static () => InactiveCaptionColor);

    /// <summary>Gets the resource key named InactiveCaptionTextBrushKey.</summary>
    public static ResourceKey InactiveCaptionTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveCaptionTextBrush), static () => InactiveCaptionTextBrush);

    /// <summary>Gets the resource key named InactiveCaptionTextColorKey.</summary>
    public static ResourceKey InactiveCaptionTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InactiveCaptionTextColor), static () => InactiveCaptionTextColor);

    /// <summary>Gets the resource key named InactiveSelectionHighlightBrushKey, or the control brush key when the compatibility switch turns the key off.</summary>
    public static ResourceKey InactiveSelectionHighlightBrushKey =>
        FrameworkCompatibilityPreferences.GetAreInactiveSelectionHighlightBrushKeysSupported() ? InactiveSelectionHighlightBrushResourceKey : ControlBrushKey;

    /// <summary>Gets the resource key named InactiveSelectionHighlightTextBrushKey, or the control text brush key when the compatibility switch turns the key off.</summary>
    public static ResourceKey InactiveSelectionHighlightTextBrushKey =>
        FrameworkCompatibilityPreferences.GetAreInactiveSelectionHighlightBrushKeysSupported() ? InactiveSelectionHighlightTextBrushResourceKey : ControlTextBrushKey;

    /// <summary>Gets the resource key named InfoBrushKey.</summary>
    public static ResourceKey InfoBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InfoBrush), static () => InfoBrush);

    /// <summary>Gets the resource key named InfoColorKey.</summary>
    public static ResourceKey InfoColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InfoColor), static () => InfoColor);

    /// <summary>Gets the resource key named InfoTextBrushKey.</summary>
    public static ResourceKey InfoTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InfoTextBrush), static () => InfoTextBrush);

    /// <summary>Gets the resource key named InfoTextColorKey.</summary>
    public static ResourceKey InfoTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(InfoTextColor), static () => InfoTextColor);

    /// <summary>Gets the resource key named MenuBarBrushKey.</summary>
    public static ResourceKey MenuBarBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuBarBrush), static () => MenuBarBrush);

    /// <summary>Gets the resource key named MenuBarColorKey.</summary>
    public static ResourceKey MenuBarColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuBarColor), static () => MenuBarColor);

    /// <summary>Gets the resource key named MenuBrushKey.</summary>
    public static ResourceKey MenuBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuBrush), static () => MenuBrush);

    /// <summary>Gets the resource key named MenuColorKey.</summary>
    public static ResourceKey MenuColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuColor), static () => MenuColor);

    /// <summary>Gets the resource key named MenuHighlightBrushKey.</summary>
    public static ResourceKey MenuHighlightBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuHighlightBrush), static () => MenuHighlightBrush);

    /// <summary>Gets the resource key named MenuHighlightColorKey.</summary>
    public static ResourceKey MenuHighlightColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuHighlightColor), static () => MenuHighlightColor);

    /// <summary>Gets the resource key named MenuTextBrushKey.</summary>
    public static ResourceKey MenuTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuTextBrush), static () => MenuTextBrush);

    /// <summary>Gets the resource key named MenuTextColorKey.</summary>
    public static ResourceKey MenuTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(MenuTextColor), static () => MenuTextColor);

    /// <summary>Gets the resource key named ScrollBarBrushKey.</summary>
    public static ResourceKey ScrollBarBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ScrollBarBrush), static () => ScrollBarBrush);

    /// <summary>Gets the resource key named ScrollBarColorKey.</summary>
    public static ResourceKey ScrollBarColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(ScrollBarColor), static () => ScrollBarColor);

    /// <summary>Gets the resource key named WindowBrushKey.</summary>
    public static ResourceKey WindowBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowBrush), static () => WindowBrush);

    /// <summary>Gets the resource key named WindowColorKey.</summary>
    public static ResourceKey WindowColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowColor), static () => WindowColor);

    /// <summary>Gets the resource key named WindowFrameBrushKey.</summary>
    public static ResourceKey WindowFrameBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowFrameBrush), static () => WindowFrameBrush);

    /// <summary>Gets the resource key named WindowFrameColorKey.</summary>
    public static ResourceKey WindowFrameColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowFrameColor), static () => WindowFrameColor);

    /// <summary>Gets the resource key named WindowTextBrushKey.</summary>
    public static ResourceKey WindowTextBrushKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowTextBrush), static () => WindowTextBrush);

    /// <summary>Gets the resource key named WindowTextColorKey.</summary>
    public static ResourceKey WindowTextColorKey { get; } = new SystemValueResourceKey(typeof(SystemColors), nameof(WindowTextColor), static () => WindowTextColor);
}
