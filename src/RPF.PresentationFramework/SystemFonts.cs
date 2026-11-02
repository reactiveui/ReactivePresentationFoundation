// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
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
    public static ResourceKey CaptionFontFamilyKey { get; } = new SystemFontResourceKey(nameof(CaptionFontFamilyKey));

    /// <summary>Gets the caption font size.</summary>
    public static double CaptionFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the caption font size resource key.</summary>
    public static ResourceKey CaptionFontSizeKey { get; } = new SystemFontResourceKey(nameof(CaptionFontSizeKey));

    /// <summary>Gets the caption font style.</summary>
    public static FontStyle CaptionFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the caption font style resource key.</summary>
    public static ResourceKey CaptionFontStyleKey { get; } = new SystemFontResourceKey(nameof(CaptionFontStyleKey));

    /// <summary>Gets the caption font text decorations.</summary>
    public static TextDecorationCollection CaptionFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the caption font text decorations resource key.</summary>
    public static ResourceKey CaptionFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(CaptionFontTextDecorationsKey));

    /// <summary>Gets the caption font weight.</summary>
    public static FontWeight CaptionFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the caption font weight resource key.</summary>
    public static ResourceKey CaptionFontWeightKey { get; } = new SystemFontResourceKey(nameof(CaptionFontWeightKey));

    /// <summary>Gets the icon font family.</summary>
    public static FontFamily IconFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the icon font family resource key.</summary>
    public static ResourceKey IconFontFamilyKey { get; } = new SystemFontResourceKey(nameof(IconFontFamilyKey));

    /// <summary>Gets the icon font size.</summary>
    public static double IconFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the icon font size resource key.</summary>
    public static ResourceKey IconFontSizeKey { get; } = new SystemFontResourceKey(nameof(IconFontSizeKey));

    /// <summary>Gets the icon font style.</summary>
    public static FontStyle IconFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the icon font style resource key.</summary>
    public static ResourceKey IconFontStyleKey { get; } = new SystemFontResourceKey(nameof(IconFontStyleKey));

    /// <summary>Gets the icon font text decorations.</summary>
    public static TextDecorationCollection IconFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the icon font text decorations resource key.</summary>
    public static ResourceKey IconFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(IconFontTextDecorationsKey));

    /// <summary>Gets the icon font weight.</summary>
    public static FontWeight IconFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the icon font weight resource key.</summary>
    public static ResourceKey IconFontWeightKey { get; } = new SystemFontResourceKey(nameof(IconFontWeightKey));

    /// <summary>Gets the menu font family.</summary>
    public static FontFamily MenuFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the menu font family resource key.</summary>
    public static ResourceKey MenuFontFamilyKey { get; } = new SystemFontResourceKey(nameof(MenuFontFamilyKey));

    /// <summary>Gets the menu font size.</summary>
    public static double MenuFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the menu font size resource key.</summary>
    public static ResourceKey MenuFontSizeKey { get; } = new SystemFontResourceKey(nameof(MenuFontSizeKey));

    /// <summary>Gets the menu font style.</summary>
    public static FontStyle MenuFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the menu font style resource key.</summary>
    public static ResourceKey MenuFontStyleKey { get; } = new SystemFontResourceKey(nameof(MenuFontStyleKey));

    /// <summary>Gets the menu font text decorations.</summary>
    public static TextDecorationCollection MenuFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the menu font text decorations resource key.</summary>
    public static ResourceKey MenuFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(MenuFontTextDecorationsKey));

    /// <summary>Gets the menu font weight.</summary>
    public static FontWeight MenuFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the menu font weight resource key.</summary>
    public static ResourceKey MenuFontWeightKey { get; } = new SystemFontResourceKey(nameof(MenuFontWeightKey));

    /// <summary>Gets the message font family.</summary>
    public static FontFamily MessageFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the message font family resource key.</summary>
    public static ResourceKey MessageFontFamilyKey { get; } = new SystemFontResourceKey(nameof(MessageFontFamilyKey));

    /// <summary>Gets the message font size.</summary>
    public static double MessageFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the message font size resource key.</summary>
    public static ResourceKey MessageFontSizeKey { get; } = new SystemFontResourceKey(nameof(MessageFontSizeKey));

    /// <summary>Gets the message font style.</summary>
    public static FontStyle MessageFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the message font style resource key.</summary>
    public static ResourceKey MessageFontStyleKey { get; } = new SystemFontResourceKey(nameof(MessageFontStyleKey));

    /// <summary>Gets the message font text decorations.</summary>
    public static TextDecorationCollection MessageFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the message font text decorations resource key.</summary>
    public static ResourceKey MessageFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(MessageFontTextDecorationsKey));

    /// <summary>Gets the message font weight.</summary>
    public static FontWeight MessageFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the message font weight resource key.</summary>
    public static ResourceKey MessageFontWeightKey { get; } = new SystemFontResourceKey(nameof(MessageFontWeightKey));

    /// <summary>Gets the small caption font family.</summary>
    public static FontFamily SmallCaptionFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the small caption font family resource key.</summary>
    public static ResourceKey SmallCaptionFontFamilyKey { get; } = new SystemFontResourceKey(nameof(SmallCaptionFontFamilyKey));

    /// <summary>Gets the small caption font size.</summary>
    public static double SmallCaptionFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the small caption font size resource key.</summary>
    public static ResourceKey SmallCaptionFontSizeKey { get; } = new SystemFontResourceKey(nameof(SmallCaptionFontSizeKey));

    /// <summary>Gets the small caption font style.</summary>
    public static FontStyle SmallCaptionFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the small caption font style resource key.</summary>
    public static ResourceKey SmallCaptionFontStyleKey { get; } = new SystemFontResourceKey(nameof(SmallCaptionFontStyleKey));

    /// <summary>Gets the small caption font text decorations.</summary>
    public static TextDecorationCollection SmallCaptionFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the small caption font text decorations resource key.</summary>
    public static ResourceKey SmallCaptionFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(SmallCaptionFontTextDecorationsKey));

    /// <summary>Gets the small caption font weight.</summary>
    public static FontWeight SmallCaptionFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the small caption font weight resource key.</summary>
    public static ResourceKey SmallCaptionFontWeightKey { get; } = new SystemFontResourceKey(nameof(SmallCaptionFontWeightKey));

    /// <summary>Gets the status font family.</summary>
    public static FontFamily StatusFontFamily { get; } = new(DefaultFontFamily);

    /// <summary>Gets the status font family resource key.</summary>
    public static ResourceKey StatusFontFamilyKey { get; } = new SystemFontResourceKey(nameof(StatusFontFamilyKey));

    /// <summary>Gets the status font size.</summary>
    public static double StatusFontSize { get; } = DefaultFontSize;

    /// <summary>Gets the status font size resource key.</summary>
    public static ResourceKey StatusFontSizeKey { get; } = new SystemFontResourceKey(nameof(StatusFontSizeKey));

    /// <summary>Gets the status font style.</summary>
    public static FontStyle StatusFontStyle { get; } = FontStyles.Normal;

    /// <summary>Gets the status font style resource key.</summary>
    public static ResourceKey StatusFontStyleKey { get; } = new SystemFontResourceKey(nameof(StatusFontStyleKey));

    /// <summary>Gets the status font text decorations.</summary>
    public static TextDecorationCollection StatusFontTextDecorations { get; } = CreateFrozenDecorations();

    /// <summary>Gets the status font text decorations resource key.</summary>
    public static ResourceKey StatusFontTextDecorationsKey { get; } = new SystemFontResourceKey(nameof(StatusFontTextDecorationsKey));

    /// <summary>Gets the status font weight.</summary>
    public static FontWeight StatusFontWeight { get; } = FontWeights.Normal;

    /// <summary>Gets the status font weight resource key.</summary>
    public static ResourceKey StatusFontWeightKey { get; } = new SystemFontResourceKey(nameof(StatusFontWeightKey));

    /// <summary>Creates a frozen, empty set of text decorations for a system font.</summary>
    /// <returns>The frozen set of decorations.</returns>
    private static TextDecorationCollection CreateFrozenDecorations()
    {
        var decorations = new TextDecorationCollection();
        decorations.Freeze();
        return decorations;
    }

    /// <summary>Provides one stable resource identity for a system font setting.</summary>
    private sealed class SystemFontResourceKey : ResourceKey
    {
        /// <summary>The diagnostic identity.</summary>
        private readonly string _name;

        /// <summary>Initializes a new instance of the <see cref="SystemFontResourceKey"/> class.</summary>
        /// <param name="name">The diagnostic identity.</param>
        internal SystemFontResourceKey(string name) => _name = name;

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(SystemFonts).Assembly;

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
