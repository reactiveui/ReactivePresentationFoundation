// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows;

/// <summary>Provides the system font settings. The fonts come from the desktop where RPF can read them and are Segoe UI 12 where it cannot.</summary>
public static class SystemFonts
{
    /// <summary>Gets the caption font family.</summary>
    public static FontFamily CaptionFontFamily => SystemMetrics.GetFont(SystemFontRole.Caption).Family;

    /// <summary>Gets the caption font family resource key.</summary>
    public static ResourceKey CaptionFontFamilyKey { get; } = new SystemValueResourceKey(nameof(CaptionFontFamilyKey), static () => CaptionFontFamily);

    /// <summary>Gets the caption font size.</summary>
    public static double CaptionFontSize => SystemMetrics.GetFont(SystemFontRole.Caption).Size;

    /// <summary>Gets the caption font size resource key.</summary>
    public static ResourceKey CaptionFontSizeKey { get; } = new SystemValueResourceKey(nameof(CaptionFontSizeKey), static () => CaptionFontSize);

    /// <summary>Gets the caption font style.</summary>
    public static FontStyle CaptionFontStyle => SystemMetrics.GetFont(SystemFontRole.Caption).Style;

    /// <summary>Gets the caption font style resource key.</summary>
    public static ResourceKey CaptionFontStyleKey { get; } = new SystemValueResourceKey(nameof(CaptionFontStyleKey), static () => CaptionFontStyle);

    /// <summary>Gets the caption font text decorations.</summary>
    public static TextDecorationCollection CaptionFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.Caption).TextDecorations;

    /// <summary>Gets the caption font text decorations resource key.</summary>
    public static ResourceKey CaptionFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(CaptionFontTextDecorationsKey), static () => CaptionFontTextDecorations);

    /// <summary>Gets the caption font weight.</summary>
    public static FontWeight CaptionFontWeight => SystemMetrics.GetFont(SystemFontRole.Caption).Weight;

    /// <summary>Gets the caption font weight resource key.</summary>
    public static ResourceKey CaptionFontWeightKey { get; } = new SystemValueResourceKey(nameof(CaptionFontWeightKey), static () => CaptionFontWeight);

    /// <summary>Gets the icon font family.</summary>
    public static FontFamily IconFontFamily => SystemMetrics.GetFont(SystemFontRole.Icon).Family;

    /// <summary>Gets the icon font family resource key.</summary>
    public static ResourceKey IconFontFamilyKey { get; } = new SystemValueResourceKey(nameof(IconFontFamilyKey), static () => IconFontFamily);

    /// <summary>Gets the icon font size.</summary>
    public static double IconFontSize => SystemMetrics.GetFont(SystemFontRole.Icon).Size;

    /// <summary>Gets the icon font size resource key.</summary>
    public static ResourceKey IconFontSizeKey { get; } = new SystemValueResourceKey(nameof(IconFontSizeKey), static () => IconFontSize);

    /// <summary>Gets the icon font style.</summary>
    public static FontStyle IconFontStyle => SystemMetrics.GetFont(SystemFontRole.Icon).Style;

    /// <summary>Gets the icon font style resource key.</summary>
    public static ResourceKey IconFontStyleKey { get; } = new SystemValueResourceKey(nameof(IconFontStyleKey), static () => IconFontStyle);

    /// <summary>Gets the icon font text decorations.</summary>
    public static TextDecorationCollection IconFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.Icon).TextDecorations;

    /// <summary>Gets the icon font text decorations resource key.</summary>
    public static ResourceKey IconFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(IconFontTextDecorationsKey), static () => IconFontTextDecorations);

    /// <summary>Gets the icon font weight.</summary>
    public static FontWeight IconFontWeight => SystemMetrics.GetFont(SystemFontRole.Icon).Weight;

    /// <summary>Gets the icon font weight resource key.</summary>
    public static ResourceKey IconFontWeightKey { get; } = new SystemValueResourceKey(nameof(IconFontWeightKey), static () => IconFontWeight);

    /// <summary>Gets the menu font family.</summary>
    public static FontFamily MenuFontFamily => SystemMetrics.GetFont(SystemFontRole.Menu).Family;

    /// <summary>Gets the menu font family resource key.</summary>
    public static ResourceKey MenuFontFamilyKey { get; } = new SystemValueResourceKey(nameof(MenuFontFamilyKey), static () => MenuFontFamily);

    /// <summary>Gets the menu font size.</summary>
    public static double MenuFontSize => SystemMetrics.GetFont(SystemFontRole.Menu).Size;

    /// <summary>Gets the menu font size resource key.</summary>
    public static ResourceKey MenuFontSizeKey { get; } = new SystemValueResourceKey(nameof(MenuFontSizeKey), static () => MenuFontSize);

    /// <summary>Gets the menu font style.</summary>
    public static FontStyle MenuFontStyle => SystemMetrics.GetFont(SystemFontRole.Menu).Style;

    /// <summary>Gets the menu font style resource key.</summary>
    public static ResourceKey MenuFontStyleKey { get; } = new SystemValueResourceKey(nameof(MenuFontStyleKey), static () => MenuFontStyle);

    /// <summary>Gets the menu font text decorations.</summary>
    public static TextDecorationCollection MenuFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.Menu).TextDecorations;

    /// <summary>Gets the menu font text decorations resource key.</summary>
    public static ResourceKey MenuFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(MenuFontTextDecorationsKey), static () => MenuFontTextDecorations);

    /// <summary>Gets the menu font weight.</summary>
    public static FontWeight MenuFontWeight => SystemMetrics.GetFont(SystemFontRole.Menu).Weight;

    /// <summary>Gets the menu font weight resource key.</summary>
    public static ResourceKey MenuFontWeightKey { get; } = new SystemValueResourceKey(nameof(MenuFontWeightKey), static () => MenuFontWeight);

    /// <summary>Gets the message font family.</summary>
    public static FontFamily MessageFontFamily => SystemMetrics.GetFont(SystemFontRole.Message).Family;

    /// <summary>Gets the message font family resource key.</summary>
    public static ResourceKey MessageFontFamilyKey { get; } = new SystemValueResourceKey(nameof(MessageFontFamilyKey), static () => MessageFontFamily);

    /// <summary>Gets the message font size.</summary>
    public static double MessageFontSize => SystemMetrics.GetFont(SystemFontRole.Message).Size;

    /// <summary>Gets the message font size resource key.</summary>
    public static ResourceKey MessageFontSizeKey { get; } = new SystemValueResourceKey(nameof(MessageFontSizeKey), static () => MessageFontSize);

    /// <summary>Gets the message font style.</summary>
    public static FontStyle MessageFontStyle => SystemMetrics.GetFont(SystemFontRole.Message).Style;

    /// <summary>Gets the message font style resource key.</summary>
    public static ResourceKey MessageFontStyleKey { get; } = new SystemValueResourceKey(nameof(MessageFontStyleKey), static () => MessageFontStyle);

    /// <summary>Gets the message font text decorations.</summary>
    public static TextDecorationCollection MessageFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.Message).TextDecorations;

    /// <summary>Gets the message font text decorations resource key.</summary>
    public static ResourceKey MessageFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(MessageFontTextDecorationsKey), static () => MessageFontTextDecorations);

    /// <summary>Gets the message font weight.</summary>
    public static FontWeight MessageFontWeight => SystemMetrics.GetFont(SystemFontRole.Message).Weight;

    /// <summary>Gets the message font weight resource key.</summary>
    public static ResourceKey MessageFontWeightKey { get; } = new SystemValueResourceKey(nameof(MessageFontWeightKey), static () => MessageFontWeight);

    /// <summary>Gets the small caption font family.</summary>
    public static FontFamily SmallCaptionFontFamily => SystemMetrics.GetFont(SystemFontRole.SmallCaption).Family;

    /// <summary>Gets the small caption font family resource key.</summary>
    public static ResourceKey SmallCaptionFontFamilyKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontFamilyKey), static () => SmallCaptionFontFamily);

    /// <summary>Gets the small caption font size.</summary>
    public static double SmallCaptionFontSize => SystemMetrics.GetFont(SystemFontRole.SmallCaption).Size;

    /// <summary>Gets the small caption font size resource key.</summary>
    public static ResourceKey SmallCaptionFontSizeKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontSizeKey), static () => SmallCaptionFontSize);

    /// <summary>Gets the small caption font style.</summary>
    public static FontStyle SmallCaptionFontStyle => SystemMetrics.GetFont(SystemFontRole.SmallCaption).Style;

    /// <summary>Gets the small caption font style resource key.</summary>
    public static ResourceKey SmallCaptionFontStyleKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontStyleKey), static () => SmallCaptionFontStyle);

    /// <summary>Gets the small caption font text decorations.</summary>
    public static TextDecorationCollection SmallCaptionFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.SmallCaption).TextDecorations;

    /// <summary>Gets the small caption font text decorations resource key.</summary>
    public static ResourceKey SmallCaptionFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontTextDecorationsKey), static () => SmallCaptionFontTextDecorations);

    /// <summary>Gets the small caption font weight.</summary>
    public static FontWeight SmallCaptionFontWeight => SystemMetrics.GetFont(SystemFontRole.SmallCaption).Weight;

    /// <summary>Gets the small caption font weight resource key.</summary>
    public static ResourceKey SmallCaptionFontWeightKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontWeightKey), static () => SmallCaptionFontWeight);

    /// <summary>Gets the status font family.</summary>
    public static FontFamily StatusFontFamily => SystemMetrics.GetFont(SystemFontRole.Status).Family;

    /// <summary>Gets the status font family resource key.</summary>
    public static ResourceKey StatusFontFamilyKey { get; } = new SystemValueResourceKey(nameof(StatusFontFamilyKey), static () => StatusFontFamily);

    /// <summary>Gets the status font size.</summary>
    public static double StatusFontSize => SystemMetrics.GetFont(SystemFontRole.Status).Size;

    /// <summary>Gets the status font size resource key.</summary>
    public static ResourceKey StatusFontSizeKey { get; } = new SystemValueResourceKey(nameof(StatusFontSizeKey), static () => StatusFontSize);

    /// <summary>Gets the status font style.</summary>
    public static FontStyle StatusFontStyle => SystemMetrics.GetFont(SystemFontRole.Status).Style;

    /// <summary>Gets the status font style resource key.</summary>
    public static ResourceKey StatusFontStyleKey { get; } = new SystemValueResourceKey(nameof(StatusFontStyleKey), static () => StatusFontStyle);

    /// <summary>Gets the status font text decorations.</summary>
    public static TextDecorationCollection StatusFontTextDecorations => SystemMetrics.GetFont(SystemFontRole.Status).TextDecorations;

    /// <summary>Gets the status font text decorations resource key.</summary>
    public static ResourceKey StatusFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(StatusFontTextDecorationsKey), static () => StatusFontTextDecorations);

    /// <summary>Gets the status font weight.</summary>
    public static FontWeight StatusFontWeight => SystemMetrics.GetFont(SystemFontRole.Status).Weight;

    /// <summary>Gets the status font weight resource key.</summary>
    public static ResourceKey StatusFontWeightKey { get; } = new SystemValueResourceKey(nameof(StatusFontWeightKey), static () => StatusFontWeight);
}
