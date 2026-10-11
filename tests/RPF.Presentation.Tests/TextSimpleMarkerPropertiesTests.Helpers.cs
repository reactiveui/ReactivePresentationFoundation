// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Media.TextFormatting;

namespace RPF.Presentation.Tests;

/// <summary>Checks generated marker text and its text-source contract.</summary>
public sealed partial class TextSimpleMarkerPropertiesTests
{
    /// <summary>Representative rendering size.</summary>
    private const double InitialEmSize = 12;

    /// <summary>Distinct mutable rendering size.</summary>
    private const double UpdatedEmSize = 18;

    /// <summary>Representative hinting size.</summary>
    private const double InitialHintingSize = 11;

    /// <summary>Representative offset.</summary>
    private const double MarkerOffset = 7;

    /// <summary>Distinct source pixel scale.</summary>
    private const double UpdatedPixelsPerDip = 2;

    /// <summary>The first index after a single character.</summary>
    private const int PastSymbol = 1;

    /// <summary>An ignored or invalid negative numbering index.</summary>
    private const int NegativeIndex = -1;

    /// <summary>A decimal marker with two digits.</summary>
    private const int Ten = 10;

    /// <summary>The alphabet length.</summary>
    private const int AlphabetLength = 26;

    /// <summary>The first repeated alphabetic index.</summary>
    private const int FirstRepeatedLetter = 27;

    /// <summary>The last double alphabetic index.</summary>
    private const int LastDoubleLetter = 702;

    /// <summary>The first triple alphabetic index.</summary>
    private const int FirstTripleLetter = 703;

    /// <summary>A subtractive Roman numeral.</summary>
    private const int Four = 4;

    /// <summary>A second subtractive Roman numeral.</summary>
    private const int Nine = 9;

    /// <summary>A mixed Roman numeral.</summary>
    private const int MixedRoman = 944;

    /// <summary>The last Roman numeral.</summary>
    private const int LastRoman = 3999;

    /// <summary>The first Roman fallback index.</summary>
    private const int FirstRomanFallback = 4000;

    /// <summary>A larger-than-buffer preceding text request.</summary>
    private const int LongPrecedingLimit = 30;

    /// <summary>A negative preceding text request.</summary>
    private const int NegativePrecedingLimit = -2;

    /// <summary>Finds the retained array wrapper in a character buffer reference.</summary>
    private static readonly FieldInfo BufferField = typeof(CharacterBufferReference)
        .GetField("_charBuffer", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Finds the retained character array in the internal array wrapper.</summary>
    private static readonly FieldInfo ArrayField = typeof(CharacterBufferReference).Assembly
        .GetType("MS.Internal.CharacterBuffer+CharArrayCharacterBuffer")!
        .GetField("_characterArray", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Finds the retained starting offset in a character buffer reference.</summary>
    private static readonly FieldInfo OffsetField = typeof(CharacterBufferReference)
        .GetField("_offsetToFirstChar", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Creates a marker from ordinary mutable paragraph defaults.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="index">The numbering index.</param>
    /// <param name="properties">The paragraph run properties.</param>
    /// <returns>The marker under test.</returns>
    private static TextSimpleMarkerProperties Create(TextMarkerStyle style, int index, MutableRunProperties properties) =>
        new(style, MarkerOffset, index, new Paragraph(properties));

    /// <summary>Reads the retained characters from an opaque run reference.</summary>
    /// <param name="run">The character run.</param>
    /// <returns>The characters in the requested run slice.</returns>
    private static string ReadCharacters(TextCharacters run)
    {
        CharacterBufferReference reference = run.CharacterBufferReference;
        object buffer = BufferField.GetValue(reference)!;
        char[] characters = (char[])ArrayField.GetValue(buffer)!;
        int offset = (int)OffsetField.GetValue(reference)!;
        return new(characters, offset, run.Length);
    }

    /// <summary>Reads the retained characters from an opaque preceding-text range.</summary>
    /// <param name="range">The source range.</param>
    /// <returns>The characters in the range.</returns>
    private static string ReadCharacters(CharacterBufferRange range)
    {
        if (range.Length == 0)
        {
            return string.Empty;
        }

        CharacterBufferReference reference = range.CharacterBufferReference;
        object buffer = BufferField.GetValue(reference)!;
        char[] characters = (char[])ArrayField.GetValue(buffer)!;
        int offset = (int)OffsetField.GetValue(reference)!;
        return new(characters, offset, range.Length);
    }

    /// <summary>Supplies the required paragraph slots.</summary>
    /// <param name="properties">The paragraph's run properties.</param>
    private sealed class Paragraph(TextRunProperties properties) : TextParagraphProperties
    {
        /// <inheritdoc/>
        public override FlowDirection FlowDirection => FlowDirection.LeftToRight;

        /// <inheritdoc/>
        public override TextAlignment TextAlignment => TextAlignment.Left;

        /// <inheritdoc/>
        public override double LineHeight => 0;

        /// <inheritdoc/>
        public override bool FirstLineInParagraph => true;

        /// <inheritdoc/>
        public override TextRunProperties DefaultTextRunProperties => properties;

        /// <inheritdoc/>
        public override TextWrapping TextWrapping => TextWrapping.Wrap;

        /// <inheritdoc/>
        public override TextMarkerProperties TextMarkerProperties => null!;

        /// <inheritdoc/>
        public override double Indent => 0;
    }

    /// <summary>Offers mutable defaults for snapshot and identity checks.</summary>
    private sealed class MutableRunProperties : TextRunProperties
    {
        /// <summary>The independently replaceable decoration collection.</summary>
        private TextDecorationCollection _decorations = new();

        /// <inheritdoc/>
        public override Typeface Typeface => CurrentTypeface;

        /// <summary>Gets or sets the mutable Typeface value.</summary>
        public Typeface CurrentTypeface { get; set; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => CurrentFontRenderingEmSize;

        /// <summary>Gets or sets the mutable FontRenderingEmSize value.</summary>
        public double CurrentFontRenderingEmSize { get; set; } = InitialEmSize;

        /// <inheritdoc/>
        public override double FontHintingEmSize => CurrentFontHintingEmSize;

        /// <summary>Gets or sets the mutable FontHintingEmSize value.</summary>
        public double CurrentFontHintingEmSize { get; set; } = InitialHintingSize;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => CurrentTextDecorations;

        /// <summary>Gets or sets the mutable TextDecorations value.</summary>
        public TextDecorationCollection CurrentTextDecorations => _decorations;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => CurrentForegroundBrush;

        /// <summary>Gets or sets the mutable ForegroundBrush value.</summary>
        public Brush CurrentForegroundBrush { get; set; } = Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => CurrentBackgroundBrush;

        /// <summary>Gets or sets the mutable BackgroundBrush value.</summary>
        public Brush CurrentBackgroundBrush { get; set; } = Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CurrentCultureInfo;

        /// <summary>Gets or sets the mutable CultureInfo value.</summary>
        public CultureInfo CurrentCultureInfo { get; set; } = CultureInfo.GetCultureInfo("en-US");

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => throw new InvalidOperationException("TextEffects must not be read.");

        /// <inheritdoc/>
        public override BaselineAlignment BaselineAlignment => CurrentBaselineAlignment;

        /// <summary>Gets or sets the mutable BaselineAlignment value.</summary>
        public BaselineAlignment CurrentBaselineAlignment { get; set; } = BaselineAlignment.Superscript;

        /// <inheritdoc/>
        public override TextRunTypographyProperties TypographyProperties => throw new InvalidOperationException("Typography must not be read.");

        /// <inheritdoc/>
        public override NumberSubstitution NumberSubstitution => throw new InvalidOperationException("Number substitution must not be read.");

        /// <summary>Replaces decorations to check that a marker retains the previous collection.</summary>
        /// <param name="decorations">The new paragraph decorations.</param>
        public void SetDecorations(TextDecorationCollection decorations) => _decorations = decorations;
    }
}
