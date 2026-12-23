// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks that the named instances of a variable font are faces of its family, as DirectWrite lists them.</summary>
[NotInParallel]
public sealed class SystemFontVariableInstanceTests
{
    /// <summary>Number of upright and oblique styles for each physical face.</summary>
    private const int StyleCount = 2;

    /// <summary>The name of the family of the variable font.</summary>
    private const string Family = "Rpf Variable";

    /// <summary>The number of named instances of the font.</summary>
    private const int InstanceCount = 4;

    /// <summary>The divisor that gives one half.</summary>
    private const double Half = 2.0;

    /// <summary>The tolerance of a coordinate, in design units.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The design units per em as a double.</summary>
    private const double Em = VariableFontFixture.UnitsPerEm;

    /// <summary>The family of a variable font lists one face for each named instance, with the weight of the axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyListsTheNamedInstances()
    {
        using var scope = CreateScope();

        var typefaces = new FontFamily(Family).GetTypefaces();
        var weights = new List<int>();
        foreach (var typeface in typefaces)
        {
            weights.Add(typeface.Weight.ToOpenTypeWeight());
        }

        await Assert.That(weights.Count).IsEqualTo(InstanceCount * StyleCount);
        await Assert.That(weights.Contains(VariableFontFixture.LightWeight)).IsTrue();
        await Assert.That(weights.Contains(VariableFontFixture.RegularWeight)).IsTrue();
        await Assert.That(weights.Contains(VariableFontFixture.SemiWeight)).IsTrue();
        await Assert.That(weights.Contains(VariableFontFixture.HeavyWeight)).IsTrue();
        await Assert.That(new FontFamily(Family).FamilyTypefaces.Count).IsEqualTo(InstanceCount * StyleCount);
    }

    /// <summary>The system typefaces list the instances and the face names come from the subfamily names of the instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemTypefacesListTheInstances()
    {
        using var scope = CreateScope();

        var count = 0;
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            count += typeface.FaceNames.Count > 0 && typeface.FontFamily.Source == Family ? 1 : 0;
        }

        var names = new List<string>();
        foreach (var typeface in new FontFamily(Family).GetTypefaces())
        {
            names.Add(GetFirst(typeface.FaceNames));
        }

        await Assert.That(count).IsEqualTo(InstanceCount * StyleCount);
        foreach (var name in (string[])[VariableFontFixture.LightFaceName, VariableFontFixture.RegularFaceName, VariableFontFixture.SemiFaceName, VariableFontFixture.HeavyFaceName])
        {
            await Assert.That(names.Contains(name)).IsTrue();
        }
    }

    /// <summary>A request picks the nearest instance by the matching rule and opens it, with the outlines of the instance and without simulation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RequestOpensTheNearestInstance()
    {
        using var scope = CreateScope();

        var typeface = new Typeface(new(Family), FontStyles.Normal, FontWeight.FromOpenTypeWeight(VariableFontFixture.HeavyWeight), FontStretches.Normal);

        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsTrue();
        await Assert.That(face.StyleSimulations).IsEqualTo(StyleSimulations.None);
        await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(VariableFontFixture.HeavyWeight);
        await Assert.That(face.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds.Width).IsEqualTo(VariableFontFixture.SquareWidth + VariableFontFixture.SquareWidening).Within(Tolerance);
        await Assert.That(typeface.IsBoldSimulated).IsFalse();

        var semi = new Typeface(new(Family), FontStyles.Normal, FontWeight.FromOpenTypeWeight(VariableFontFixture.SemiWeight), FontStretches.Normal);
        await Assert.That(semi.TryGetGlyphTypeface(out var semiFace)).IsTrue();
        var semiWidth = semiFace.GetGlyphOutline(VariableFontFixture.SquareGlyph, Em, 0).Bounds.Width;
        await Assert.That(semiWidth).IsEqualTo(VariableFontFixture.SquareWidth + (VariableFontFixture.SquareWidening / Half)).Within(Tolerance);
    }

    /// <summary>A font file with named instances is listed with its instances when it is an explicit location.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitLocationListsTheInstances()
    {
        using var scope = CreateScope();

        var location = new Uri(Path.Combine(scope.Folder, "variable.ttf")).AbsoluteUri;

        await Assert.That(Fonts.GetTypefaces(location).Count).IsEqualTo(InstanceCount * StyleCount);
    }

    /// <summary>Gets the first text of a localized dictionary.</summary>
    /// <param name="names">The names.</param>
    /// <returns>The first name.</returns>
    private static string GetFirst(LanguageSpecificStringDictionary names)
    {
        using var enumerator = names.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current.Value : string.Empty;
    }

    /// <summary>Creates a scope with the variable font as the only installed font.</summary>
    /// <returns>The active scope.</returns>
    private static SystemFontScope CreateScope()
    {
        var scope = SystemFontScope.CreateEmpty();
        scope.Write("variable.ttf", VariableFontFixture.Create(Family));
        SystemFontCatalog.UseDirectories([scope.Folder]);
        return scope;
    }
}
