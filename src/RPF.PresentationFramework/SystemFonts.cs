// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the system font settings. The values are the Windows defaults, which do not follow the user's font settings.</summary>
public static class SystemFonts
{
    /// <summary>The font family used by the system fonts.</summary>
    private const string DefaultFontFamily = "Segoe UI";

    /// <summary>The font size, in device-independent units, used by the system fonts.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>Gets the caption font family.</summary>
    public static FontFamily CaptionFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the caption font family resource key.</summary>
    public static ResourceKey CaptionFontFamilyKey { get; } = new SystemValueResourceKey(nameof(CaptionFontFamilyKey), static () => CaptionFontFamily);

    /// <summary>Gets the caption font size.</summary>
    public static double CaptionFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the caption font size resource key.</summary>
    public static ResourceKey CaptionFontSizeKey { get; } = new SystemValueResourceKey(nameof(CaptionFontSizeKey), static () => CaptionFontSize);

    /// <summary>Gets the caption font style.</summary>
    public static FontStyle CaptionFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the caption font style resource key.</summary>
    public static ResourceKey CaptionFontStyleKey { get; } = new SystemValueResourceKey(nameof(CaptionFontStyleKey), static () => CaptionFontStyle);

    /// <summary>Gets the caption font text decorations.</summary>
    public static TextDecorationCollection CaptionFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the caption font text decorations resource key.</summary>
    public static ResourceKey CaptionFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(CaptionFontTextDecorationsKey), static () => CaptionFontTextDecorations);

    /// <summary>Gets the caption font weight.</summary>
    public static FontWeight CaptionFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the caption font weight resource key.</summary>
    public static ResourceKey CaptionFontWeightKey { get; } = new SystemValueResourceKey(nameof(CaptionFontWeightKey), static () => CaptionFontWeight);

    /// <summary>Gets the icon font family.</summary>
    public static FontFamily IconFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the icon font family resource key.</summary>
    public static ResourceKey IconFontFamilyKey { get; } = new SystemValueResourceKey(nameof(IconFontFamilyKey), static () => IconFontFamily);

    /// <summary>Gets the icon font size.</summary>
    public static double IconFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the icon font size resource key.</summary>
    public static ResourceKey IconFontSizeKey { get; } = new SystemValueResourceKey(nameof(IconFontSizeKey), static () => IconFontSize);

    /// <summary>Gets the icon font style.</summary>
    public static FontStyle IconFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the icon font style resource key.</summary>
    public static ResourceKey IconFontStyleKey { get; } = new SystemValueResourceKey(nameof(IconFontStyleKey), static () => IconFontStyle);

    /// <summary>Gets the icon font text decorations.</summary>
    public static TextDecorationCollection IconFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the icon font text decorations resource key.</summary>
    public static ResourceKey IconFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(IconFontTextDecorationsKey), static () => IconFontTextDecorations);

    /// <summary>Gets the icon font weight.</summary>
    public static FontWeight IconFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the icon font weight resource key.</summary>
    public static ResourceKey IconFontWeightKey { get; } = new SystemValueResourceKey(nameof(IconFontWeightKey), static () => IconFontWeight);

    /// <summary>Gets the menu font family.</summary>
    public static FontFamily MenuFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the menu font family resource key.</summary>
    public static ResourceKey MenuFontFamilyKey { get; } = new SystemValueResourceKey(nameof(MenuFontFamilyKey), static () => MenuFontFamily);

    /// <summary>Gets the menu font size.</summary>
    public static double MenuFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the menu font size resource key.</summary>
    public static ResourceKey MenuFontSizeKey { get; } = new SystemValueResourceKey(nameof(MenuFontSizeKey), static () => MenuFontSize);

    /// <summary>Gets the menu font style.</summary>
    public static FontStyle MenuFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the menu font style resource key.</summary>
    public static ResourceKey MenuFontStyleKey { get; } = new SystemValueResourceKey(nameof(MenuFontStyleKey), static () => MenuFontStyle);

    /// <summary>Gets the menu font text decorations.</summary>
    public static TextDecorationCollection MenuFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the menu font text decorations resource key.</summary>
    public static ResourceKey MenuFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(MenuFontTextDecorationsKey), static () => MenuFontTextDecorations);

    /// <summary>Gets the menu font weight.</summary>
    public static FontWeight MenuFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the menu font weight resource key.</summary>
    public static ResourceKey MenuFontWeightKey { get; } = new SystemValueResourceKey(nameof(MenuFontWeightKey), static () => MenuFontWeight);

    /// <summary>Gets the message font family.</summary>
    public static FontFamily MessageFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the message font family resource key.</summary>
    public static ResourceKey MessageFontFamilyKey { get; } = new SystemValueResourceKey(nameof(MessageFontFamilyKey), static () => MessageFontFamily);

    /// <summary>Gets the message font size.</summary>
    public static double MessageFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the message font size resource key.</summary>
    public static ResourceKey MessageFontSizeKey { get; } = new SystemValueResourceKey(nameof(MessageFontSizeKey), static () => MessageFontSize);

    /// <summary>Gets the message font style.</summary>
    public static FontStyle MessageFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the message font style resource key.</summary>
    public static ResourceKey MessageFontStyleKey { get; } = new SystemValueResourceKey(nameof(MessageFontStyleKey), static () => MessageFontStyle);

    /// <summary>Gets the message font text decorations.</summary>
    public static TextDecorationCollection MessageFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the message font text decorations resource key.</summary>
    public static ResourceKey MessageFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(MessageFontTextDecorationsKey), static () => MessageFontTextDecorations);

    /// <summary>Gets the message font weight.</summary>
    public static FontWeight MessageFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the message font weight resource key.</summary>
    public static ResourceKey MessageFontWeightKey { get; } = new SystemValueResourceKey(nameof(MessageFontWeightKey), static () => MessageFontWeight);

    /// <summary>Gets the small caption font family.</summary>
    public static FontFamily SmallCaptionFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the small caption font family resource key.</summary>
    public static ResourceKey SmallCaptionFontFamilyKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontFamilyKey), static () => SmallCaptionFontFamily);

    /// <summary>Gets the small caption font size.</summary>
    public static double SmallCaptionFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the small caption font size resource key.</summary>
    public static ResourceKey SmallCaptionFontSizeKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontSizeKey), static () => SmallCaptionFontSize);

    /// <summary>Gets the small caption font style.</summary>
    public static FontStyle SmallCaptionFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the small caption font style resource key.</summary>
    public static ResourceKey SmallCaptionFontStyleKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontStyleKey), static () => SmallCaptionFontStyle);

    /// <summary>Gets the small caption font text decorations.</summary>
    public static TextDecorationCollection SmallCaptionFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the small caption font text decorations resource key.</summary>
    public static ResourceKey SmallCaptionFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontTextDecorationsKey), static () => SmallCaptionFontTextDecorations);

    /// <summary>Gets the small caption font weight.</summary>
    public static FontWeight SmallCaptionFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the small caption font weight resource key.</summary>
    public static ResourceKey SmallCaptionFontWeightKey { get; } = new SystemValueResourceKey(nameof(SmallCaptionFontWeightKey), static () => SmallCaptionFontWeight);

    /// <summary>Gets the status font family.</summary>
    public static FontFamily StatusFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the status font family resource key.</summary>
    public static ResourceKey StatusFontFamilyKey { get; } = new SystemValueResourceKey(nameof(StatusFontFamilyKey), static () => StatusFontFamily);

    /// <summary>Gets the status font size.</summary>
    public static double StatusFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the status font size resource key.</summary>
    public static ResourceKey StatusFontSizeKey { get; } = new SystemValueResourceKey(nameof(StatusFontSizeKey), static () => StatusFontSize);

    /// <summary>Gets the status font style.</summary>
    public static FontStyle StatusFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the status font style resource key.</summary>
    public static ResourceKey StatusFontStyleKey { get; } = new SystemValueResourceKey(nameof(StatusFontStyleKey), static () => StatusFontStyle);

    /// <summary>Gets the status font text decorations.</summary>
    public static TextDecorationCollection StatusFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the status font text decorations resource key.</summary>
    public static ResourceKey StatusFontTextDecorationsKey { get; } = new SystemValueResourceKey(nameof(StatusFontTextDecorationsKey), static () => StatusFontTextDecorations);

    /// <summary>Gets the status font weight.</summary>
    public static FontWeight StatusFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the status font weight resource key.</summary>
    public static ResourceKey StatusFontWeightKey { get; } = new SystemValueResourceKey(nameof(StatusFontWeightKey), static () => StatusFontWeight);

    /// <summary>Creates a frozen, empty set of text decorations for a system font.</summary>
    /// <returns>The frozen set of decorations.</returns>
    private static TextDecorationCollection CreateFrozenDecorations()
    {
        var decorations = new TextDecorationCollection();
        decorations.Freeze();
        return decorations;
    }
}
