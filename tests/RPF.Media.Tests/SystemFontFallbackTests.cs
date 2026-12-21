// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Markup;

namespace RPF.Media.Tests;

/// <summary>Checks the system composite fonts and the fallback to installed families.</summary>
[NotInParallel]
public sealed class SystemFontFallbackTests
{
    /// <summary>The name of the composite font that the fallback tests change.</summary>
    private const string UserInterfaceName = "Global User Interface";

    /// <summary>The file name of the Ebrima test font.</summary>
    private const string EbrimaFile = "ebrima.ttf";

    /// <summary>The code point of the Latin capital letter A, which every fixture font covers.</summary>
    private const int LatinA = 0x41;

    /// <summary>The code point of a CJK ideograph that no fixture font covers.</summary>
    private const int Ideograph = 0x4E00;

    /// <summary>The number of system composite fonts.</summary>
    private const int CompositeFontCount = 4;

    /// <summary>The number of family maps of Global User Interface.</summary>
    private const int UserInterfaceMaps = 173;

    /// <summary>The number of family maps of Global Monospace.</summary>
    private const int MonospaceMaps = 87;

    /// <summary>The number of family maps of Global Sans Serif.</summary>
    private const int SansSerifMaps = 89;

    /// <summary>The number of family maps of Global Serif.</summary>
    private const int SerifMaps = 92;

    /// <summary>The number of typefaces of a system composite font.</summary>
    private const int CompositeFaces = 2;

    /// <summary>The baseline of the fixture Arial font in em units.</summary>
    private const double ArialBaseline = 0.8;

    /// <summary>The line spacing of the fixture Arial font in em units.</summary>
    private const double ArialLineSpacing = 1.0;

    /// <summary>The family list in which no family is installed.</summary>
    private const string MissingList = "No Such Family, Another Missing One";

    /// <summary>The file name of the fixture font that is expected from a fallback.</summary>
    private const string DejaVuFile = "dejavu.ttf";

    /// <summary>The name of the DejaVu Sans fixture family.</summary>
    private const string DejaVu = "DejaVu Sans";

    /// <summary>The ported composite fonts keep the names, metrics, typefaces and map counts of the WPF definitions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadsTheFourCompositeFontDefinitions()
    {
        var fonts = SystemCompositeFont.All;

        await Assert.That(fonts.Length).IsEqualTo(CompositeFontCount);
        await Assert.That(fonts[0].Name).IsEqualTo(UserInterfaceName);
        await Assert.That(fonts[1].Name).IsEqualTo("Global Monospace");
        await Assert.That(fonts[2].Name).IsEqualTo("Global Sans Serif");
        await Assert.That(fonts[3].Name).IsEqualTo("Global Serif");
        await Assert.That(fonts[0].Maps.Count).IsEqualTo(UserInterfaceMaps);
        await Assert.That(fonts[1].Maps.Count).IsEqualTo(MonospaceMaps);
        await Assert.That(fonts[2].Maps.Count).IsEqualTo(SansSerifMaps);
        await Assert.That(fonts[3].Maps.Count).IsEqualTo(SerifMaps);
        await Assert.That(fonts[0].Baseline).IsEqualTo(SystemFontScope.CompositeBaseline);
        await Assert.That(fonts[0].LineSpacing).IsEqualTo(SystemFontScope.CompositeLineSpacing);
        await Assert.That(fonts[0].Typefaces.Count).IsEqualTo(CompositeFaces);
        await Assert.That(fonts[0].Typefaces[0].XHeight).IsEqualTo(SystemFontScope.CompositeXHeight);
        await Assert.That(fonts[0].Typefaces[1].Weight).IsEqualTo(FontWeights.Bold);
    }

    /// <summary>The family map of a character depends on the language of the text.</summary>
    /// <param name="language">The language tag, or null.</param>
    /// <param name="expectedFirstTarget">The first family the map names.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, "Yu Gothic UI")]
    [Arguments("ja", "Yu Gothic UI")]
    [Arguments("ko", "Malgun Gothic")]
    [Arguments("zh-Hans", "Microsoft YaHei UI")]
    [Arguments("zh-Hant-TW", "Microsoft JhengHei UI")]
    [Arguments("zh-HK", "Microsoft JhengHei UI")]
    public async Task ChoosesTheFamilyMapOfTheLanguage(string? language, string expectedFirstTarget)
    {
        var map = SystemCompositeFont.All[0].FindMap(Ideograph, language);

        await Assert.That(map).IsNotNull();
        await Assert.That(map!.Target.StartsWith(expectedFirstTarget, StringComparison.Ordinal)).IsTrue();
        await Assert.That(SystemCompositeFont.All[0].FindMap(LatinA, language)!.Target.StartsWith("Segoe UI", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A missing family resolves to Global User Interface, so the typeface reports composite metrics and no glyph typeface instead of failing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFamilyUsesTheGlobalUserInterfaceComposite()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(SystemFontScope.Missing);
        var bold = new Typeface(new(SystemFontScope.Missing), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsFalse();
        await Assert.That(face).IsNull();
        await Assert.That(typeface.XHeight).IsEqualTo(SystemFontScope.CompositeXHeight);
        await Assert.That(typeface.CapsHeight).IsEqualTo(SystemFontScope.CompositeCapsHeight);
        await Assert.That(typeface.UnderlinePosition).IsEqualTo(SystemFontScope.CompositeUnderlinePosition);
        await Assert.That(typeface.StrikethroughThickness).IsEqualTo(SystemFontScope.CompositeThickness);
        await Assert.That(typeface.IsBoldSimulated).IsFalse();
        await Assert.That(bold.FaceNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo("Bold");
    }

    /// <summary>A family list without any installed family is described by Arial when Arial is installed, otherwise by Global User Interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnresolvedFamilyUsesArialWhenInstalled()
    {
        using var scope = SystemFontScope.CreateSample();
        var missing = new FontFamily(MissingList);

        await Assert.That(missing.Baseline).IsEqualTo(SystemFontScope.CompositeBaseline);
        await Assert.That(missing.LineSpacing).IsEqualTo(SystemFontScope.CompositeLineSpacing);

        scope.WriteRegular("arial.ttf", "Arial");
        scope.Activate();
        var withArial = new FontFamily(MissingList);

        await Assert.That(withArial.Baseline).IsEqualTo(ArialBaseline);
        await Assert.That(withArial.LineSpacing).IsEqualTo(ArialLineSpacing);
        await Assert.That(withArial.FamilyNames[XmlLanguage.GetLanguage(SystemFontScope.English)]).IsEqualTo("Arial");
    }

    /// <summary>An explicit fallback family replaces Global User Interface when the family is missing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitFallbackFamilyServesAMissingFamily()
    {
        using var scope = SystemFontScope.CreateSample();

        var typeface = new Typeface(new(SystemFontScope.Missing), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, new(SystemFontScope.Beta));

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.FontUri.LocalPath.EndsWith("beta.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Family maps are empty for installed families and are those of the composite font for a family that resolves to one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyMapsAreThoseOfTheCompositeFontAFamilyResolvesTo()
    {
        using var scope = SystemFontScope.CreateSample();
        var composite = new FontFamily();
        composite.FamilyMaps.Add(new() { Target = SystemFontScope.Beta });

        await Assert.That(new FontFamily(SystemFontScope.Beta).FamilyMaps.Count).IsEqualTo(0);
        await Assert.That(new FontFamily(UserInterfaceName).FamilyMaps.Count).IsEqualTo(UserInterfaceMaps);
        await Assert.That(composite.FamilyMaps.Count).IsEqualTo(1);
        await Assert.That(new Typeface(composite, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.FontUri.LocalPath.EndsWith("beta.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Contrasts the fixed installed collection with the editable maps of an anonymous family.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyMapsExposeTheWpfListContract()
    {
        using var scope = SystemFontScope.CreateSample();
        var installed = new FontFamily(SystemFontScope.Beta);
        var map = new FontFamilyMap { Target = SystemFontScope.Beta };
        var fixedMaps = installed.FamilyMaps;
        await Assert.That(fixedMaps).IsSameReferenceAs(installed.FamilyMaps);
        await Assert.That(((System.Collections.IList)fixedMaps).IsFixedSize).IsTrue();
        await Assert.That(() => fixedMaps.Add(map)).Throws<NotSupportedException>();
        var composite = new FontFamily();
        var maps = composite.FamilyMaps;
        await Assert.That(((System.Collections.IList)maps).IsFixedSize).IsFalse();
        maps.Add(map);
        await Assert.That(composite.FamilyMaps[0]).IsSameReferenceAs(map);
        var spacing = composite.LineSpacing;
        map.Target = SystemFontScope.Missing;
        await Assert.That(composite.LineSpacing).IsEqualTo(spacing);
        maps.Clear();
        await Assert.That(composite.FamilyMaps.Count).IsEqualTo(0);
    }

    /// <summary>Every system composite font reports its own maps, a family list reports the first family it finds, and an unknown family reports none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemCompositeFamiliesReportTheirMaps()
    {
        using var scope = SystemFontScope.CreateSample();

        await Assert.That(new FontFamily("Global Monospace").FamilyMaps.Count).IsEqualTo(MonospaceMaps);
        await Assert.That(new FontFamily("Global Sans Serif").FamilyMaps.Count).IsEqualTo(SansSerifMaps);
        await Assert.That(new FontFamily("Global Serif").FamilyMaps.Count).IsEqualTo(SerifMaps);
        await Assert.That(ReferenceEquals(new FontFamily("global user interface").FamilyMaps, SystemCompositeFont.All[0].Maps)).IsTrue();
        await Assert.That(new FontFamily($"{MissingList}, Global Serif").FamilyMaps.Count).IsEqualTo(SerifMaps);
        await Assert.That(new FontFamily($"Global Serif, {SystemFontScope.Beta}").FamilyMaps.Count).IsEqualTo(SerifMaps);
        await Assert.That(new FontFamily(MissingList).FamilyMaps.Count).IsEqualTo(0);
        await Assert.That(new FontFamily(MissingList).FamilyMaps.IsReadOnly).IsTrue();
    }

    /// <summary>A change of the maps of a system composite font is a change of the font, and the fallback results it kept are forgotten.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheMapsOfASystemCompositeFontChangesItsFallback()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular(EbrimaFile, "Ebrima");
        scope.WriteRegular(DejaVuFile, DejaVu);
        scope.Activate();
        var maps = new FontFamily(UserInterfaceName).FamilyMaps;
        var added = new FontFamilyMap { Target = DejaVu };

        await Assert.That(maps.IsReadOnly).IsFalse();
        await Assert.That(Resolve(LatinA)!.FontUri.LocalPath.EndsWith(EbrimaFile, StringComparison.Ordinal)).IsTrue();
        maps.Insert(0, added);
        try
        {
            await Assert.That(maps.Count).IsEqualTo(UserInterfaceMaps + 1);
            await Assert.That(ReferenceEquals(SystemCompositeFont.All[0].FindMap(LatinA, null), added)).IsTrue();
            await Assert.That(Resolve(LatinA)!.FontUri.LocalPath.EndsWith(DejaVuFile, StringComparison.Ordinal)).IsTrue();
        }
        finally
        {
            await Assert.That(maps.Remove(added)).IsTrue();
        }

        await Assert.That(maps.Count).IsEqualTo(UserInterfaceMaps);
        await Assert.That(Resolve(LatinA)!.FontUri.LocalPath.EndsWith(EbrimaFile, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>A character takes the family its map names when that family is installed and covers it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackUsesTheFamiliesTheMapNames()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular(EbrimaFile, "Ebrima");
        scope.WriteRegular(DejaVuFile, DejaVu);
        scope.Activate();

        var face = Resolve(LatinA);

        await Assert.That(face).IsNotNull();
        await Assert.That(face!.FontUri.LocalPath.EndsWith(EbrimaFile, StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>When no named family is installed the ordered list for the script decides, and an earlier entry wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackSubstitutesFromTheOrderedListOfTheScript()
    {
        using var scope = SystemFontScope.CreateEmpty();
        scope.WriteRegular("noto.ttf", "Noto Sans");
        scope.WriteRegular(DejaVuFile, DejaVu);
        scope.Activate();
        await Assert.That(Resolve(LatinA)!.FontUri.LocalPath.EndsWith(DejaVuFile, StringComparison.Ordinal)).IsTrue();

        scope.WriteRegular("liberation.ttf", "Liberation Sans");
        scope.Activate();
        await Assert.That(Resolve(LatinA)!.FontUri.LocalPath.EndsWith("liberation.ttf", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>When neither the named nor the listed families cover a character any installed family that does is used, and none yields no face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackFallsBackToAnyCoveringFamily()
    {
        using var scope = SystemFontScope.CreateSample();

        var face = Resolve(LatinA);

        await Assert.That(face).IsNotNull();
        await Assert.That(face!.FontUri.LocalPath.EndsWith("alpha.ttf", StringComparison.Ordinal)).IsTrue();
        await Assert.That(Resolve(Ideograph)).IsNull();
    }

    /// <summary>Resolves a character through the Global User Interface composite font and the active collection.</summary>
    /// <param name="codePoint">The Unicode scalar value.</param>
    /// <returns>The face, or null when no installed face covers the character.</returns>
    private static GlyphTypeface? Resolve(int codePoint) =>
        SystemFontCatalog.Instance.TryResolveFallbackFace(SystemCompositeFont.All[0], codePoint, null, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, out var face)
            ? face
            : null;
}
