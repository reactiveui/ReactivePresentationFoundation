// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Printing.Tests;

/// <summary>Registers a text measurer that lays text out with a synthetic font file, so text tests do not depend on installed fonts.</summary>
internal sealed class XpsTextFixture : IDisposable
{
    /// <summary>The embedding flags of a font that may be edited and subset.</summary>
    private const int Editable = 0x0008;

    /// <summary>The directory that holds the font file.</summary>
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-xps-text-{Guid.NewGuid():N}");

    /// <summary>The measurer that was registered before the fixture.</summary>
    private readonly ITextMeasurer? _previous = TextServices.Measurer;

    /// <summary>Initializes a new instance of the <see cref="XpsTextFixture"/> class and registers its measurer.</summary>
    /// <param name="provideGlyphs">Whether the measurer also shapes glyphs, as the Skia measurer does.</param>
    /// <param name="withFontFile">Whether the shaped runs name the font file.</param>
    internal XpsTextFixture(bool provideGlyphs, bool withFontFile = true)
    {
        _ = Directory.CreateDirectory(_directory);
        FontPath = Path.Combine(_directory, "font.ttf");
        File.WriteAllBytes(FontPath, ControlledTrueTypeFont.CreateEmbedding(Editable));
        var face = new GlyphTypeface(new Uri(FontPath));
        TextServices.Measurer = provideGlyphs ? new XpsGlyphTextMeasurer(face, withFontFile ? FontPath : null) : new XpsTextMeasurer(face);
    }

    /// <summary>Gets the measurer when it shapes glyphs, or null.</summary>
    internal static XpsGlyphTextMeasurer? Glyphs => TextServices.Measurer as XpsGlyphTextMeasurer;

    /// <summary>Gets the path of the font file.</summary>
    internal string FontPath { get; }

    /// <summary>Gets the typeface of the font file.</summary>
    internal Typeface Typeface => new(new FontFamily($"{new Uri(FontPath).AbsoluteUri}#{ReadFamilyName()}"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    /// <inheritdoc/>
    public void Dispose()
    {
        TextServices.Measurer = _previous;
        Directory.Delete(_directory, true);
    }

    /// <summary>Reads the family name of the font file.</summary>
    /// <returns>The first family name of the font.</returns>
    private string ReadFamilyName()
    {
        using var names = new GlyphTypeface(new Uri(FontPath)).FamilyNames!.Values.GetEnumerator();
        return names.MoveNext() ? names.Current : string.Empty;
    }
}
