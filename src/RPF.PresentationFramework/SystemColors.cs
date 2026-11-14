// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the system colors and brushes. The values are the Windows light-theme defaults, which do not follow the user's theme.</summary>
public static class SystemColors
{
    /// <summary>Gets the system color named AccentColor.</summary>
    public static Color AccentColor { get; } = Color.FromRgb(0x00, 0x78, 0xD7);

    /// <summary>Gets the system color named AccentColorDark1.</summary>
    public static Color AccentColorDark1 { get; } = Color.FromRgb(0x00, 0x5A, 0x9E);

    /// <summary>Gets the system color named AccentColorDark2.</summary>
    public static Color AccentColorDark2 { get; } = Color.FromRgb(0x00, 0x45, 0x78);

    /// <summary>Gets the system color named AccentColorDark3.</summary>
    public static Color AccentColorDark3 { get; } = Color.FromRgb(0x00, 0x2A, 0x4D);

    /// <summary>Gets the system color named AccentColorLight1.</summary>
    public static Color AccentColorLight1 { get; } = Color.FromRgb(0x42, 0x9C, 0xE3);

    /// <summary>Gets the system color named AccentColorLight2.</summary>
    public static Color AccentColorLight2 { get; } = Color.FromRgb(0x7A, 0xB6, 0xEA);

    /// <summary>Gets the system color named AccentColorLight3.</summary>
    public static Color AccentColorLight3 { get; } = Color.FromRgb(0xC7, 0xE0, 0xF4);

    /// <summary>Gets the system color named ActiveBorderColor.</summary>
    public static Color ActiveBorderColor { get; } = Color.FromRgb(0xB4, 0xB4, 0xB4);

    /// <summary>Gets the system color named ActiveCaptionColor.</summary>
    public static Color ActiveCaptionColor { get; } = Color.FromRgb(0x99, 0xB4, 0xD1);

    /// <summary>Gets the system color named ActiveCaptionTextColor.</summary>
    public static Color ActiveCaptionTextColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the system color named AppWorkspaceColor.</summary>
    public static Color AppWorkspaceColor { get; } = Color.FromRgb(0xAB, 0xAB, 0xAB);

    /// <summary>Gets the system color named ControlColor.</summary>
    public static Color ControlColor { get; } = Color.FromRgb(0xF0, 0xF0, 0xF0);

    /// <summary>Gets the system color named ControlDarkColor.</summary>
    public static Color ControlDarkColor { get; } = Color.FromRgb(0xA0, 0xA0, 0xA0);

    /// <summary>Gets the system color named ControlDarkDarkColor.</summary>
    public static Color ControlDarkDarkColor { get; } = Color.FromRgb(0x69, 0x69, 0x69);

    /// <summary>Gets the system color named ControlLightColor.</summary>
    public static Color ControlLightColor { get; } = Color.FromRgb(0xE3, 0xE3, 0xE3);

    /// <summary>Gets the system color named ControlLightLightColor.</summary>
    public static Color ControlLightLightColor { get; } = Color.FromRgb(0xFF, 0xFF, 0xFF);

    /// <summary>Gets the system color named ControlTextColor.</summary>
    public static Color ControlTextColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the system color named DesktopColor.</summary>
    public static Color DesktopColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the system color named GradientActiveCaptionColor.</summary>
    public static Color GradientActiveCaptionColor { get; } = Color.FromRgb(0xB9, 0xD1, 0xEA);

    /// <summary>Gets the system color named GradientInactiveCaptionColor.</summary>
    public static Color GradientInactiveCaptionColor { get; } = Color.FromRgb(0xD7, 0xE4, 0xF2);

    /// <summary>Gets the system color named GrayTextColor.</summary>
    public static Color GrayTextColor { get; } = Color.FromRgb(0x6D, 0x6D, 0x6D);

    /// <summary>Gets the system color named HighlightColor.</summary>
    public static Color HighlightColor { get; } = Color.FromRgb(0x00, 0x78, 0xD7);

    /// <summary>Gets the system color named HighlightTextColor.</summary>
    public static Color HighlightTextColor { get; } = Color.FromRgb(0xFF, 0xFF, 0xFF);

    /// <summary>Gets the system color named HotTrackColor.</summary>
    public static Color HotTrackColor { get; } = Color.FromRgb(0x00, 0x66, 0xCC);

    /// <summary>Gets the system color named InactiveBorderColor.</summary>
    public static Color InactiveBorderColor { get; } = Color.FromRgb(0xF4, 0xF7, 0xFC);

    /// <summary>Gets the system color named InactiveCaptionColor.</summary>
    public static Color InactiveCaptionColor { get; } = Color.FromRgb(0xF4, 0xF7, 0xFC);

    /// <summary>Gets the system color named InactiveCaptionTextColor.</summary>
    public static Color InactiveCaptionTextColor { get; } = Color.FromRgb(0x43, 0x4E, 0x54);

    /// <summary>Gets the system color named InfoColor.</summary>
    public static Color InfoColor { get; } = Color.FromRgb(0xFF, 0xFF, 0xE1);

    /// <summary>Gets the system color named InfoTextColor.</summary>
    public static Color InfoTextColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the system color named MenuBarColor.</summary>
    public static Color MenuBarColor { get; } = Color.FromRgb(0xF0, 0xF0, 0xF0);

    /// <summary>Gets the system color named MenuColor.</summary>
    public static Color MenuColor { get; } = Color.FromRgb(0xF0, 0xF0, 0xF0);

    /// <summary>Gets the system color named MenuHighlightColor.</summary>
    public static Color MenuHighlightColor { get; } = Color.FromRgb(0x00, 0x78, 0xD7);

    /// <summary>Gets the system color named MenuTextColor.</summary>
    public static Color MenuTextColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the system color named ScrollBarColor.</summary>
    public static Color ScrollBarColor { get; } = Color.FromRgb(0xC8, 0xC8, 0xC8);

    /// <summary>Gets the system color named WindowColor.</summary>
    public static Color WindowColor { get; } = Color.FromRgb(0xFF, 0xFF, 0xFF);

    /// <summary>Gets the system color named WindowFrameColor.</summary>
    public static Color WindowFrameColor { get; } = Color.FromRgb(0x64, 0x64, 0x64);

    /// <summary>Gets the system color named WindowTextColor.</summary>
    public static Color WindowTextColor { get; } = Color.FromRgb(0x00, 0x00, 0x00);

    /// <summary>Gets the frozen brush for the system color named AccentColor.</summary>
    public static SolidColorBrush AccentColorBrush { get; } = CreateFrozenBrush(AccentColor);

    /// <summary>Gets the frozen brush for the system color named AccentColorDark1.</summary>
    public static SolidColorBrush AccentColorDark1Brush { get; } = CreateFrozenBrush(AccentColorDark1);

    /// <summary>Gets the frozen brush for the system color named AccentColorDark2.</summary>
    public static SolidColorBrush AccentColorDark2Brush { get; } = CreateFrozenBrush(AccentColorDark2);

    /// <summary>Gets the frozen brush for the system color named AccentColorDark3.</summary>
    public static SolidColorBrush AccentColorDark3Brush { get; } = CreateFrozenBrush(AccentColorDark3);

    /// <summary>Gets the frozen brush for the system color named AccentColorLight1.</summary>
    public static SolidColorBrush AccentColorLight1Brush { get; } = CreateFrozenBrush(AccentColorLight1);

    /// <summary>Gets the frozen brush for the system color named AccentColorLight2.</summary>
    public static SolidColorBrush AccentColorLight2Brush { get; } = CreateFrozenBrush(AccentColorLight2);

    /// <summary>Gets the frozen brush for the system color named AccentColorLight3.</summary>
    public static SolidColorBrush AccentColorLight3Brush { get; } = CreateFrozenBrush(AccentColorLight3);

    /// <summary>Gets the frozen brush for the system color named ActiveBorderColor.</summary>
    public static SolidColorBrush ActiveBorderBrush { get; } = CreateFrozenBrush(ActiveBorderColor);

    /// <summary>Gets the frozen brush for the system color named ActiveCaptionColor.</summary>
    public static SolidColorBrush ActiveCaptionBrush { get; } = CreateFrozenBrush(ActiveCaptionColor);

    /// <summary>Gets the frozen brush for the system color named ActiveCaptionTextColor.</summary>
    public static SolidColorBrush ActiveCaptionTextBrush { get; } = CreateFrozenBrush(ActiveCaptionTextColor);

    /// <summary>Gets the frozen brush for the system color named AppWorkspaceColor.</summary>
    public static SolidColorBrush AppWorkspaceBrush { get; } = CreateFrozenBrush(AppWorkspaceColor);

    /// <summary>Gets the frozen brush for the system color named ControlColor.</summary>
    public static SolidColorBrush ControlBrush { get; } = CreateFrozenBrush(ControlColor);

    /// <summary>Gets the frozen brush for the system color named ControlDarkColor.</summary>
    public static SolidColorBrush ControlDarkBrush { get; } = CreateFrozenBrush(ControlDarkColor);

    /// <summary>Gets the frozen brush for the system color named ControlDarkDarkColor.</summary>
    public static SolidColorBrush ControlDarkDarkBrush { get; } = CreateFrozenBrush(ControlDarkDarkColor);

    /// <summary>Gets the frozen brush for the system color named ControlLightColor.</summary>
    public static SolidColorBrush ControlLightBrush { get; } = CreateFrozenBrush(ControlLightColor);

    /// <summary>Gets the frozen brush for the system color named ControlLightLightColor.</summary>
    public static SolidColorBrush ControlLightLightBrush { get; } = CreateFrozenBrush(ControlLightLightColor);

    /// <summary>Gets the frozen brush for the system color named ControlTextColor.</summary>
    public static SolidColorBrush ControlTextBrush { get; } = CreateFrozenBrush(ControlTextColor);

    /// <summary>Gets the frozen brush for the system color named DesktopColor.</summary>
    public static SolidColorBrush DesktopBrush { get; } = CreateFrozenBrush(DesktopColor);

    /// <summary>Gets the frozen brush for the system color named GradientActiveCaptionColor.</summary>
    public static SolidColorBrush GradientActiveCaptionBrush { get; } = CreateFrozenBrush(GradientActiveCaptionColor);

    /// <summary>Gets the frozen brush for the system color named GradientInactiveCaptionColor.</summary>
    public static SolidColorBrush GradientInactiveCaptionBrush { get; } = CreateFrozenBrush(GradientInactiveCaptionColor);

    /// <summary>Gets the frozen brush for the system color named GrayTextColor.</summary>
    public static SolidColorBrush GrayTextBrush { get; } = CreateFrozenBrush(GrayTextColor);

    /// <summary>Gets the frozen brush for the system color named HighlightColor.</summary>
    public static SolidColorBrush HighlightBrush { get; } = CreateFrozenBrush(HighlightColor);

    /// <summary>Gets the frozen brush for the system color named HighlightTextColor.</summary>
    public static SolidColorBrush HighlightTextBrush { get; } = CreateFrozenBrush(HighlightTextColor);

    /// <summary>Gets the frozen brush for the system color named HotTrackColor.</summary>
    public static SolidColorBrush HotTrackBrush { get; } = CreateFrozenBrush(HotTrackColor);

    /// <summary>Gets the frozen brush for the system color named InactiveBorderColor.</summary>
    public static SolidColorBrush InactiveBorderBrush { get; } = CreateFrozenBrush(InactiveBorderColor);

    /// <summary>Gets the frozen brush for the system color named InactiveCaptionColor.</summary>
    public static SolidColorBrush InactiveCaptionBrush { get; } = CreateFrozenBrush(InactiveCaptionColor);

    /// <summary>Gets the frozen brush for the system color named InactiveCaptionTextColor.</summary>
    public static SolidColorBrush InactiveCaptionTextBrush { get; } = CreateFrozenBrush(InactiveCaptionTextColor);

    /// <summary>Gets the frozen brush for the system color named InfoColor.</summary>
    public static SolidColorBrush InfoBrush { get; } = CreateFrozenBrush(InfoColor);

    /// <summary>Gets the frozen brush for the system color named InfoTextColor.</summary>
    public static SolidColorBrush InfoTextBrush { get; } = CreateFrozenBrush(InfoTextColor);

    /// <summary>Gets the frozen brush for the system color named MenuBarColor.</summary>
    public static SolidColorBrush MenuBarBrush { get; } = CreateFrozenBrush(MenuBarColor);

    /// <summary>Gets the frozen brush for the system color named MenuColor.</summary>
    public static SolidColorBrush MenuBrush { get; } = CreateFrozenBrush(MenuColor);

    /// <summary>Gets the frozen brush for the system color named MenuHighlightColor.</summary>
    public static SolidColorBrush MenuHighlightBrush { get; } = CreateFrozenBrush(MenuHighlightColor);

    /// <summary>Gets the frozen brush for the system color named MenuTextColor.</summary>
    public static SolidColorBrush MenuTextBrush { get; } = CreateFrozenBrush(MenuTextColor);

    /// <summary>Gets the frozen brush for the system color named ScrollBarColor.</summary>
    public static SolidColorBrush ScrollBarBrush { get; } = CreateFrozenBrush(ScrollBarColor);

    /// <summary>Gets the frozen brush for the system color named WindowColor.</summary>
    public static SolidColorBrush WindowBrush { get; } = CreateFrozenBrush(WindowColor);

    /// <summary>Gets the frozen brush for the system color named WindowFrameColor.</summary>
    public static SolidColorBrush WindowFrameBrush { get; } = CreateFrozenBrush(WindowFrameColor);

    /// <summary>Gets the frozen brush for the system color named WindowTextColor.</summary>
    public static SolidColorBrush WindowTextBrush { get; } = CreateFrozenBrush(WindowTextColor);

    /// <summary>Gets the frozen brush for the inactive selection highlight.</summary>
    public static SolidColorBrush InactiveSelectionHighlightBrush { get; } = CreateFrozenBrush(Color.FromRgb(0xCC, 0xE8, 0xFF));

    /// <summary>Gets the frozen brush for the inactive selection highlight text.</summary>
    public static SolidColorBrush InactiveSelectionHighlightTextBrush { get; } = CreateFrozenBrush(Color.FromRgb(0x00, 0x00, 0x00));

    /// <summary>Gets the resource key named AccentColorBrushKey.</summary>
    public static ResourceKey AccentColorBrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorBrushKey), static () => AccentColorBrush);

    /// <summary>Gets the resource key named AccentColorDark1BrushKey.</summary>
    public static ResourceKey AccentColorDark1BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorDark1BrushKey), static () => AccentColorDark1Brush);

    /// <summary>Gets the resource key named AccentColorDark1Key.</summary>
    public static ResourceKey AccentColorDark1Key { get; } = new SystemColorResourceKey(nameof(AccentColorDark1Key), static () => AccentColorDark1);

    /// <summary>Gets the resource key named AccentColorDark2BrushKey.</summary>
    public static ResourceKey AccentColorDark2BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorDark2BrushKey), static () => AccentColorDark2Brush);

    /// <summary>Gets the resource key named AccentColorDark2Key.</summary>
    public static ResourceKey AccentColorDark2Key { get; } = new SystemColorResourceKey(nameof(AccentColorDark2Key), static () => AccentColorDark2);

    /// <summary>Gets the resource key named AccentColorDark3BrushKey.</summary>
    public static ResourceKey AccentColorDark3BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorDark3BrushKey), static () => AccentColorDark3Brush);

    /// <summary>Gets the resource key named AccentColorDark3Key.</summary>
    public static ResourceKey AccentColorDark3Key { get; } = new SystemColorResourceKey(nameof(AccentColorDark3Key), static () => AccentColorDark3);

    /// <summary>Gets the resource key named AccentColorKey.</summary>
    public static ResourceKey AccentColorKey { get; } = new SystemColorResourceKey(nameof(AccentColorKey), static () => AccentColor);

    /// <summary>Gets the resource key named AccentColorLight1BrushKey.</summary>
    public static ResourceKey AccentColorLight1BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorLight1BrushKey), static () => AccentColorLight1Brush);

    /// <summary>Gets the resource key named AccentColorLight1Key.</summary>
    public static ResourceKey AccentColorLight1Key { get; } = new SystemColorResourceKey(nameof(AccentColorLight1Key), static () => AccentColorLight1);

    /// <summary>Gets the resource key named AccentColorLight2BrushKey.</summary>
    public static ResourceKey AccentColorLight2BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorLight2BrushKey), static () => AccentColorLight2Brush);

    /// <summary>Gets the resource key named AccentColorLight2Key.</summary>
    public static ResourceKey AccentColorLight2Key { get; } = new SystemColorResourceKey(nameof(AccentColorLight2Key), static () => AccentColorLight2);

    /// <summary>Gets the resource key named AccentColorLight3BrushKey.</summary>
    public static ResourceKey AccentColorLight3BrushKey { get; } = new SystemColorResourceKey(nameof(AccentColorLight3BrushKey), static () => AccentColorLight3Brush);

    /// <summary>Gets the resource key named AccentColorLight3Key.</summary>
    public static ResourceKey AccentColorLight3Key { get; } = new SystemColorResourceKey(nameof(AccentColorLight3Key), static () => AccentColorLight3);

    /// <summary>Gets the resource key named ActiveBorderBrushKey.</summary>
    public static ResourceKey ActiveBorderBrushKey { get; } = new SystemColorResourceKey(nameof(ActiveBorderBrushKey), static () => ActiveBorderBrush);

    /// <summary>Gets the resource key named ActiveBorderColorKey.</summary>
    public static ResourceKey ActiveBorderColorKey { get; } = new SystemColorResourceKey(nameof(ActiveBorderColorKey), static () => ActiveBorderColor);

    /// <summary>Gets the resource key named ActiveCaptionBrushKey.</summary>
    public static ResourceKey ActiveCaptionBrushKey { get; } = new SystemColorResourceKey(nameof(ActiveCaptionBrushKey), static () => ActiveCaptionBrush);

    /// <summary>Gets the resource key named ActiveCaptionColorKey.</summary>
    public static ResourceKey ActiveCaptionColorKey { get; } = new SystemColorResourceKey(nameof(ActiveCaptionColorKey), static () => ActiveCaptionColor);

    /// <summary>Gets the resource key named ActiveCaptionTextBrushKey.</summary>
    public static ResourceKey ActiveCaptionTextBrushKey { get; } = new SystemColorResourceKey(nameof(ActiveCaptionTextBrushKey), static () => ActiveCaptionTextBrush);

    /// <summary>Gets the resource key named ActiveCaptionTextColorKey.</summary>
    public static ResourceKey ActiveCaptionTextColorKey { get; } = new SystemColorResourceKey(nameof(ActiveCaptionTextColorKey), static () => ActiveCaptionTextColor);

    /// <summary>Gets the resource key named AppWorkspaceBrushKey.</summary>
    public static ResourceKey AppWorkspaceBrushKey { get; } = new SystemColorResourceKey(nameof(AppWorkspaceBrushKey), static () => AppWorkspaceBrush);

    /// <summary>Gets the resource key named AppWorkspaceColorKey.</summary>
    public static ResourceKey AppWorkspaceColorKey { get; } = new SystemColorResourceKey(nameof(AppWorkspaceColorKey), static () => AppWorkspaceColor);

    /// <summary>Gets the resource key named ControlBrushKey.</summary>
    public static ResourceKey ControlBrushKey { get; } = new SystemColorResourceKey(nameof(ControlBrushKey), static () => ControlBrush);

    /// <summary>Gets the resource key named ControlColorKey.</summary>
    public static ResourceKey ControlColorKey { get; } = new SystemColorResourceKey(nameof(ControlColorKey), static () => ControlColor);

    /// <summary>Gets the resource key named ControlDarkBrushKey.</summary>
    public static ResourceKey ControlDarkBrushKey { get; } = new SystemColorResourceKey(nameof(ControlDarkBrushKey), static () => ControlDarkBrush);

    /// <summary>Gets the resource key named ControlDarkColorKey.</summary>
    public static ResourceKey ControlDarkColorKey { get; } = new SystemColorResourceKey(nameof(ControlDarkColorKey), static () => ControlDarkColor);

    /// <summary>Gets the resource key named ControlDarkDarkBrushKey.</summary>
    public static ResourceKey ControlDarkDarkBrushKey { get; } = new SystemColorResourceKey(nameof(ControlDarkDarkBrushKey), static () => ControlDarkDarkBrush);

    /// <summary>Gets the resource key named ControlDarkDarkColorKey.</summary>
    public static ResourceKey ControlDarkDarkColorKey { get; } = new SystemColorResourceKey(nameof(ControlDarkDarkColorKey), static () => ControlDarkDarkColor);

    /// <summary>Gets the resource key named ControlLightBrushKey.</summary>
    public static ResourceKey ControlLightBrushKey { get; } = new SystemColorResourceKey(nameof(ControlLightBrushKey), static () => ControlLightBrush);

    /// <summary>Gets the resource key named ControlLightColorKey.</summary>
    public static ResourceKey ControlLightColorKey { get; } = new SystemColorResourceKey(nameof(ControlLightColorKey), static () => ControlLightColor);

    /// <summary>Gets the resource key named ControlLightLightBrushKey.</summary>
    public static ResourceKey ControlLightLightBrushKey { get; } = new SystemColorResourceKey(nameof(ControlLightLightBrushKey), static () => ControlLightLightBrush);

    /// <summary>Gets the resource key named ControlLightLightColorKey.</summary>
    public static ResourceKey ControlLightLightColorKey { get; } = new SystemColorResourceKey(nameof(ControlLightLightColorKey), static () => ControlLightLightColor);

    /// <summary>Gets the resource key named ControlTextBrushKey.</summary>
    public static ResourceKey ControlTextBrushKey { get; } = new SystemColorResourceKey(nameof(ControlTextBrushKey), static () => ControlTextBrush);

    /// <summary>Gets the resource key named ControlTextColorKey.</summary>
    public static ResourceKey ControlTextColorKey { get; } = new SystemColorResourceKey(nameof(ControlTextColorKey), static () => ControlTextColor);

    /// <summary>Gets the resource key named DesktopBrushKey.</summary>
    public static ResourceKey DesktopBrushKey { get; } = new SystemColorResourceKey(nameof(DesktopBrushKey), static () => DesktopBrush);

    /// <summary>Gets the resource key named DesktopColorKey.</summary>
    public static ResourceKey DesktopColorKey { get; } = new SystemColorResourceKey(nameof(DesktopColorKey), static () => DesktopColor);

    /// <summary>Gets the resource key named GradientActiveCaptionBrushKey.</summary>
    public static ResourceKey GradientActiveCaptionBrushKey { get; } = new SystemColorResourceKey(nameof(GradientActiveCaptionBrushKey), static () => GradientActiveCaptionBrush);

    /// <summary>Gets the resource key named GradientActiveCaptionColorKey.</summary>
    public static ResourceKey GradientActiveCaptionColorKey { get; } = new SystemColorResourceKey(nameof(GradientActiveCaptionColorKey), static () => GradientActiveCaptionColor);

    /// <summary>Gets the resource key named GradientInactiveCaptionBrushKey.</summary>
    public static ResourceKey GradientInactiveCaptionBrushKey { get; } = new SystemColorResourceKey(nameof(GradientInactiveCaptionBrushKey), static () => GradientInactiveCaptionBrush);

    /// <summary>Gets the resource key named GradientInactiveCaptionColorKey.</summary>
    public static ResourceKey GradientInactiveCaptionColorKey { get; } = new SystemColorResourceKey(nameof(GradientInactiveCaptionColorKey), static () => GradientInactiveCaptionColor);

    /// <summary>Gets the resource key named GrayTextBrushKey.</summary>
    public static ResourceKey GrayTextBrushKey { get; } = new SystemColorResourceKey(nameof(GrayTextBrushKey), static () => GrayTextBrush);

    /// <summary>Gets the resource key named GrayTextColorKey.</summary>
    public static ResourceKey GrayTextColorKey { get; } = new SystemColorResourceKey(nameof(GrayTextColorKey), static () => GrayTextColor);

    /// <summary>Gets the resource key named HighlightBrushKey.</summary>
    public static ResourceKey HighlightBrushKey { get; } = new SystemColorResourceKey(nameof(HighlightBrushKey), static () => HighlightBrush);

    /// <summary>Gets the resource key named HighlightColorKey.</summary>
    public static ResourceKey HighlightColorKey { get; } = new SystemColorResourceKey(nameof(HighlightColorKey), static () => HighlightColor);

    /// <summary>Gets the resource key named HighlightTextBrushKey.</summary>
    public static ResourceKey HighlightTextBrushKey { get; } = new SystemColorResourceKey(nameof(HighlightTextBrushKey), static () => HighlightTextBrush);

    /// <summary>Gets the resource key named HighlightTextColorKey.</summary>
    public static ResourceKey HighlightTextColorKey { get; } = new SystemColorResourceKey(nameof(HighlightTextColorKey), static () => HighlightTextColor);

    /// <summary>Gets the resource key named HotTrackBrushKey.</summary>
    public static ResourceKey HotTrackBrushKey { get; } = new SystemColorResourceKey(nameof(HotTrackBrushKey), static () => HotTrackBrush);

    /// <summary>Gets the resource key named HotTrackColorKey.</summary>
    public static ResourceKey HotTrackColorKey { get; } = new SystemColorResourceKey(nameof(HotTrackColorKey), static () => HotTrackColor);

    /// <summary>Gets the resource key named InactiveBorderBrushKey.</summary>
    public static ResourceKey InactiveBorderBrushKey { get; } = new SystemColorResourceKey(nameof(InactiveBorderBrushKey), static () => InactiveBorderBrush);

    /// <summary>Gets the resource key named InactiveBorderColorKey.</summary>
    public static ResourceKey InactiveBorderColorKey { get; } = new SystemColorResourceKey(nameof(InactiveBorderColorKey), static () => InactiveBorderColor);

    /// <summary>Gets the resource key named InactiveCaptionBrushKey.</summary>
    public static ResourceKey InactiveCaptionBrushKey { get; } = new SystemColorResourceKey(nameof(InactiveCaptionBrushKey), static () => InactiveCaptionBrush);

    /// <summary>Gets the resource key named InactiveCaptionColorKey.</summary>
    public static ResourceKey InactiveCaptionColorKey { get; } = new SystemColorResourceKey(nameof(InactiveCaptionColorKey), static () => InactiveCaptionColor);

    /// <summary>Gets the resource key named InactiveCaptionTextBrushKey.</summary>
    public static ResourceKey InactiveCaptionTextBrushKey { get; } = new SystemColorResourceKey(nameof(InactiveCaptionTextBrushKey), static () => InactiveCaptionTextBrush);

    /// <summary>Gets the resource key named InactiveCaptionTextColorKey.</summary>
    public static ResourceKey InactiveCaptionTextColorKey { get; } = new SystemColorResourceKey(nameof(InactiveCaptionTextColorKey), static () => InactiveCaptionTextColor);

    /// <summary>Gets the resource key named InactiveSelectionHighlightBrushKey.</summary>
    public static ResourceKey InactiveSelectionHighlightBrushKey { get; } =
        new SystemColorResourceKey(nameof(InactiveSelectionHighlightBrushKey), static () => InactiveSelectionHighlightBrush);

    /// <summary>Gets the resource key named InactiveSelectionHighlightTextBrushKey.</summary>
    public static ResourceKey InactiveSelectionHighlightTextBrushKey { get; } =
        new SystemColorResourceKey(nameof(InactiveSelectionHighlightTextBrushKey), static () => InactiveSelectionHighlightTextBrush);

    /// <summary>Gets the resource key named InfoBrushKey.</summary>
    public static ResourceKey InfoBrushKey { get; } = new SystemColorResourceKey(nameof(InfoBrushKey), static () => InfoBrush);

    /// <summary>Gets the resource key named InfoColorKey.</summary>
    public static ResourceKey InfoColorKey { get; } = new SystemColorResourceKey(nameof(InfoColorKey), static () => InfoColor);

    /// <summary>Gets the resource key named InfoTextBrushKey.</summary>
    public static ResourceKey InfoTextBrushKey { get; } = new SystemColorResourceKey(nameof(InfoTextBrushKey), static () => InfoTextBrush);

    /// <summary>Gets the resource key named InfoTextColorKey.</summary>
    public static ResourceKey InfoTextColorKey { get; } = new SystemColorResourceKey(nameof(InfoTextColorKey), static () => InfoTextColor);

    /// <summary>Gets the resource key named MenuBarBrushKey.</summary>
    public static ResourceKey MenuBarBrushKey { get; } = new SystemColorResourceKey(nameof(MenuBarBrushKey), static () => MenuBarBrush);

    /// <summary>Gets the resource key named MenuBarColorKey.</summary>
    public static ResourceKey MenuBarColorKey { get; } = new SystemColorResourceKey(nameof(MenuBarColorKey), static () => MenuBarColor);

    /// <summary>Gets the resource key named MenuBrushKey.</summary>
    public static ResourceKey MenuBrushKey { get; } = new SystemColorResourceKey(nameof(MenuBrushKey), static () => MenuBrush);

    /// <summary>Gets the resource key named MenuColorKey.</summary>
    public static ResourceKey MenuColorKey { get; } = new SystemColorResourceKey(nameof(MenuColorKey), static () => MenuColor);

    /// <summary>Gets the resource key named MenuHighlightBrushKey.</summary>
    public static ResourceKey MenuHighlightBrushKey { get; } = new SystemColorResourceKey(nameof(MenuHighlightBrushKey), static () => MenuHighlightBrush);

    /// <summary>Gets the resource key named MenuHighlightColorKey.</summary>
    public static ResourceKey MenuHighlightColorKey { get; } = new SystemColorResourceKey(nameof(MenuHighlightColorKey), static () => MenuHighlightColor);

    /// <summary>Gets the resource key named MenuTextBrushKey.</summary>
    public static ResourceKey MenuTextBrushKey { get; } = new SystemColorResourceKey(nameof(MenuTextBrushKey), static () => MenuTextBrush);

    /// <summary>Gets the resource key named MenuTextColorKey.</summary>
    public static ResourceKey MenuTextColorKey { get; } = new SystemColorResourceKey(nameof(MenuTextColorKey), static () => MenuTextColor);

    /// <summary>Gets the resource key named ScrollBarBrushKey.</summary>
    public static ResourceKey ScrollBarBrushKey { get; } = new SystemColorResourceKey(nameof(ScrollBarBrushKey), static () => ScrollBarBrush);

    /// <summary>Gets the resource key named ScrollBarColorKey.</summary>
    public static ResourceKey ScrollBarColorKey { get; } = new SystemColorResourceKey(nameof(ScrollBarColorKey), static () => ScrollBarColor);

    /// <summary>Gets the resource key named WindowBrushKey.</summary>
    public static ResourceKey WindowBrushKey { get; } = new SystemColorResourceKey(nameof(WindowBrushKey), static () => WindowBrush);

    /// <summary>Gets the resource key named WindowColorKey.</summary>
    public static ResourceKey WindowColorKey { get; } = new SystemColorResourceKey(nameof(WindowColorKey), static () => WindowColor);

    /// <summary>Gets the resource key named WindowFrameBrushKey.</summary>
    public static ResourceKey WindowFrameBrushKey { get; } = new SystemColorResourceKey(nameof(WindowFrameBrushKey), static () => WindowFrameBrush);

    /// <summary>Gets the resource key named WindowFrameColorKey.</summary>
    public static ResourceKey WindowFrameColorKey { get; } = new SystemColorResourceKey(nameof(WindowFrameColorKey), static () => WindowFrameColor);

    /// <summary>Gets the resource key named WindowTextBrushKey.</summary>
    public static ResourceKey WindowTextBrushKey { get; } = new SystemColorResourceKey(nameof(WindowTextBrushKey), static () => WindowTextBrush);

    /// <summary>Gets the resource key named WindowTextColorKey.</summary>
    public static ResourceKey WindowTextColorKey { get; } = new SystemColorResourceKey(nameof(WindowTextColorKey), static () => WindowTextColor);

    /// <summary>Creates a frozen solid brush for a system color.</summary>
    /// <param name="color">The color of the brush.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Provides one stable resource identity for a system color, which resource lookup resolves to the color or its brush.</summary>
    private sealed class SystemColorResourceKey : ResourceKey, ISystemResourceKey
    {
        /// <summary>The diagnostic identity.</summary>
        private readonly string _name;

        /// <summary>Reads the color or the brush the key stands for.</summary>
        private readonly Func<object> _read;

        /// <summary>Initializes a new instance of the <see cref="SystemColorResourceKey"/> class.</summary>
        /// <param name="name">The diagnostic identity.</param>
        /// <param name="read">Reads the color or the brush the key stands for.</param>
        internal SystemColorResourceKey(string name, Func<object> read)
        {
            _name = name;
            _read = read;
        }

        /// <inheritdoc/>
        public object Resource => _read();

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(SystemColors).Assembly;

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
