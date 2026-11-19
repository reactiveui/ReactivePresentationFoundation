// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks right-to-left shaping, Arabic joining, mirrored brackets and OpenType features through HarfBuzz with installed fonts.</summary>
[NotInParallel]
public sealed class SkiaTextDirectionTests
{
    /// <summary>The em size.</summary>
    private const double FontSize = 24;

    /// <summary>A font with Hebrew and Arabic glyphs and Arabic joining.</summary>
    private const string ArabicFamily = "DejaVu Sans";

    /// <summary>A font with many optional OpenType features.</summary>
    private const string FeatureFamily = "Inter";

    /// <summary>The bitmap size of the rendering test.</summary>
    private const int BitmapSize = 80;

    /// <summary>Lam followed by alef forms one ligature glyph and one cluster in a right-to-left run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArabicLamAlefJoinsIntoOneCluster()
    {
        RequireFamily(ArabicFamily);
        const string Text = "لا";
        var clusters = new SkiaTextMeasurer().Shape(Text, FontSize, new(ArabicFamily), new(true, null));
        using var layout = SkiaTextLayout.Create(Text, FontSize, new(ArabicFamily), new(true, null));
        await Assert.That(layout.GetGlyphs().Count).IsLessThan(Text.Length);
        await Assert.That(clusters.Count).IsEqualTo(1);
        await Assert.That(clusters[0].Length).IsEqualTo(Text.Length);
        await Assert.That(clusters[0].IsRightToLeft).IsTrue();
    }

    /// <summary>A joined Arabic letter uses a different glyph from its isolated form.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArabicLettersTakeJoiningForms()
    {
        RequireFamily(ArabicFamily);
        using var isolated = SkiaTextLayout.Create("س", FontSize, new(ArabicFamily), new(true, null));
        using var joined = SkiaTextLayout.Create("سل", FontSize, new(ArabicFamily), new(true, null));
        await Assert.That(joined.GetGlyphs()).DoesNotContain(isolated.GetGlyphs()[0]);
    }

    /// <summary>An opening parenthesis in a right-to-left run is drawn with the glyph of the closing one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftRunMirrorsBrackets()
    {
        RequireFamily(ArabicFamily);
        using var mirrored = SkiaTextLayout.Create("(", FontSize, new(ArabicFamily), new(true, null));
        using var closing = SkiaTextLayout.Create(")", FontSize, new(ArabicFamily), new(false, null));
        await Assert.That(mirrored.GetGlyphs()[0]).IsEqualTo(closing.GetGlyphs()[0]);
    }

    /// <summary>A right-to-left run lists its glyphs from left to right, so the logically first character is drawn last.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HebrewRunIsShapedRightToLeft()
    {
        RequireFamily(ArabicFamily);
        using var first = SkiaTextLayout.Create("א", FontSize, new(ArabicFamily), new(true, null));
        using var run = SkiaTextLayout.Create("אב", FontSize, new(ArabicFamily), new(true, null));
        await Assert.That(run.GetGlyphs()[^1]).IsEqualTo(first.GetGlyphs()[0]);
    }

    /// <summary>Each OpenType feature changes the glyphs of a font that has it, and the shaping cache keeps the results apart.</summary>
    /// <param name="family">The font family.</param>
    /// <param name="text">The text.</param>
    /// <param name="feature">The feature.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FeatureFamily, "0", "zero")]
    [Arguments("Source Serif 4", "a", "smcp")]
    [Arguments(FeatureFamily, "1/2", "frac")]
    [Arguments(FeatureFamily, "2", "sups")]
    [Arguments(FeatureFamily, "2", "subs")]
    [Arguments(FeatureFamily, "69", "ss01")]
    [Arguments("Carlito", "123", "onum")]
    public async Task FeatureChangesGlyphs(string family, string text, string feature)
    {
        RequireFamily(family);
        var before = Glyphs(family, text, null);
        var with = Glyphs(family, text, feature);
        var after = Glyphs(family, text, null);
        await Assert.That(string.Join(',', with)).IsNotEqualTo(string.Join(',', before));
        await Assert.That(string.Join(',', after)).IsEqualTo(string.Join(',', before));
    }

    /// <summary>Typography.SlashedZero on a text block reaches the shaper and changes the drawn pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypographyPropertiesReachTheRenderedGlyphs()
    {
        RequireFamily(FeatureFamily);
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var plain = Render(false);
            var slashed = Render(true);
            await Assert.That(plain.AsSpan().SequenceEqual(slashed)).IsFalse();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Skips a test when fontconfig does not resolve a family to itself.</summary>
    /// <param name="family">The family.</param>
    private static void RequireFamily(string family)
    {
        using var face = SKTypeface.FromFamilyName(family);
        if (face is not null && string.Equals(face.FamilyName, family, StringComparison.Ordinal))
        {
            return;
        }

        Skip.Test($"The font family '{family}' is not installed.");
    }

    /// <summary>Shapes text and returns its glyphs.</summary>
    /// <param name="family">The family.</param>
    /// <param name="text">The text.</param>
    /// <param name="features">The features, or null.</param>
    /// <returns>The glyph identifiers.</returns>
    private static List<uint> Glyphs(string family, string text, string? features)
    {
        using var layout = SkiaTextLayout.Create(text, FontSize, new(family), new(null, features));
        return layout.GetGlyphs();
    }

    /// <summary>Renders a zero in a text block, with or without a slashed zero.</summary>
    /// <param name="slashed">Whether Typography.SlashedZero is set.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Render(bool slashed)
    {
        var target = new Controls.TextBlock { Text = "0", FontSize = FontSize, FontFamily = new(FeatureFamily), Foreground = Brushes.Black };
        Documents.Typography.SetSlashedZero(target, slashed);
        target.Measure(new(BitmapSize, BitmapSize));
        target.Arrange(new(0, 0, BitmapSize, BitmapSize));
        using var bitmap = new SKBitmap(BitmapSize, BitmapSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap.Bytes;
    }
}
