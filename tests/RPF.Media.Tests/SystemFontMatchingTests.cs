// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Markup;

namespace RPF.Media.Tests;

/// <summary>Checks trait matching and style simulation for typefaces of installed families.</summary>
[NotInParallel]
public sealed class SystemFontMatchingTests
{
    /// <summary>A bold request is met by the bold face without simulation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldRequestUsesTheBoldFace()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Sample), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.None);
        await Assert.That(face.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(typeface.IsBoldSimulated).IsFalse();
        await Assert.That(typeface.IsObliqueSimulated).IsFalse();
    }

    /// <summary>A bold request to a family without a bold face is met by the regular face with bold simulation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldRequestWithoutABoldFaceSimulatesBold()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Alpha), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.BoldSimulation);
        await Assert.That(face.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(typeface.IsBoldSimulated).IsTrue();
        await Assert.That(typeface.IsObliqueSimulated).IsFalse();
        await Assert.That(typeface.Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>Italic and oblique requests to a family without an italic face are met with oblique simulation.</summary>
    /// <param name="italic">Whether the request is italic rather than oblique.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ItalicRequestWithoutAnItalicFaceSimulatesOblique(bool italic)
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Alpha), italic ? FontStyles.Italic : FontStyles.Oblique, FontWeights.Normal, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.ItalicSimulation);
        await Assert.That(face.Style).IsEqualTo(FontStyles.Oblique);
        await Assert.That(typeface.IsObliqueSimulated).IsTrue();
        await Assert.That(typeface.IsBoldSimulated).IsFalse();
    }

    /// <summary>A bold italic request to a plain family simulates both.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldItalicRequestSimulatesBoth()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Alpha), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.BoldItalicSimulation);
        await Assert.That(typeface.IsBoldSimulated).IsTrue();
        await Assert.That(typeface.IsObliqueSimulated).IsTrue();
    }

    /// <summary>An oblique request matches the simulated upright face even when a physical italic exists.</summary>
    /// <param name="bold">Whether to request the bold weight.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObliqueRequestUsesTheUprightFace(bool bold)
    {
        using var scope = SystemFontScope.CreateSample();

        var weight = bold ? FontWeights.Bold : FontWeights.Normal;
        var typeface = new Typeface(new(SystemFontScope.Sample), FontStyles.Oblique, weight, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.Style).IsEqualTo(FontStyles.Oblique);
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.ItalicSimulation);
        await Assert.That(typeface.IsObliqueSimulated).IsTrue();
        await Assert.That(face.FontUri.LocalPath.EndsWith(bold ? "RpfSample-Bold.ttf" : "RpfSample-Regular.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>The nearest weight wins: light and medium requests take the regular face and semibold takes bold.</summary>
    /// <param name="requested">The requested OpenType weight.</param>
    /// <param name="expected">The OpenType weight of the face that is expected.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(300, 400)]
    [Arguments(500, 400)]
    [Arguments(600, 700)]
    [Arguments(900, 700)]
    public async Task PicksTheNearestWeight(int requested, int expected)
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Sample), FontStyles.Normal, FontWeight.FromOpenTypeWeight(requested), FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(expected);
        await Assert.That(typeface.IsBoldSimulated).IsFalse();
    }

    /// <summary>Weight, style and stretch of the typeface stay as requested even when another face or a simulation serves them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypefaceKeepsTheRequestedTraits()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Alpha), FontStyles.Italic, FontWeights.Bold, FontStretches.Condensed);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(typeface.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(typeface.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(typeface.Stretch).IsEqualTo(FontStretches.Condensed);
        await Assert.That(face.Stretch).IsEqualTo(FontStretches.Normal);
    }

    /// <summary>The metric properties and the face names are those of the chosen face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsAndFaceNamesComeFromTheChosenFace()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Sample), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(typeface.XHeight).IsEqualTo(face.XHeight);
        await Assert.That(typeface.CapsHeight).IsEqualTo(face.CapsHeight);
        await Assert.That(typeface.UnderlinePosition).IsEqualTo(face.UnderlinePosition);
        await Assert.That(typeface.UnderlineThickness).IsEqualTo(face.UnderlineThickness);
        await Assert.That(typeface.StrikethroughPosition).IsEqualTo(face.StrikethroughPosition);
        await Assert.That(typeface.StrikethroughThickness).IsEqualTo(face.StrikethroughThickness);
        await Assert.That(typeface.FaceNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo("Bold");
    }

    /// <summary>The matching vector prefers the closer face, then the larger projection, then the larger components.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatchingStyleOrdersFacesLikeWpf()
    {
        var target = MatchingStyle.Create(FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var light = MatchingStyle.Create(FontStyles.Normal, FontWeights.Light, FontStretches.Normal);
        var medium = MatchingStyle.Create(FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
        var bold = MatchingStyle.Create(FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(medium.IsBetterMatch(target, bold)).IsTrue();
        await Assert.That(bold.IsBetterMatch(target, medium)).IsFalse();

        // Light and medium are equally far from normal, so the heavier one wins the tie.
        await Assert.That(medium.IsBetterMatch(target, light)).IsTrue();
        await Assert.That(light.IsBetterMatch(target, medium)).IsFalse();
        await Assert.That(light.IsBetterMatch(target, light)).IsFalse();
    }
}
