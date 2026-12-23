// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Text;

namespace RPF.Media.Tests;

/// <summary>Checks canonical font family identity for names and file locations.</summary>
public sealed class FontFamilyIdentityTests
{
    /// <summary>The maximum number of references used by WPF.</summary>
    private const int MaximumFamilies = 32;

    /// <summary>The WPF hash for an identifier with no family references.</summary>
    private const int EmptyIdentityHash = 314_159_269;

    /// <summary>A relative family reference used by the URI tests.</summary>
    private const string RelativeFamily = "./#Example";

    /// <summary>A named family used in the identity and map tests.</summary>
    private const string ArialName = "Arial";

    /// <summary>A second named family used in the map tests.</summary>
    private const string TahomaName = "Tahoma";

    /// <summary>An empty composite family uses WPF's default composite metrics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyCompositeTypefaceUsesDefaultMetrics()
    {
        const double underlinePosition = -0.15625;
        const double decorationThickness = 0.078125;
        const double strikethroughPosition = 0.3125;
        const double expectedXHeight = 0.671875;
        var typeface = new Typeface(new FontFamily(), FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
        await Assert.That(typeface.TryGetGlyphTypeface(out var face)).IsFalse();
        await Assert.That(face).IsNull();
        await Assert.That(typeface.UnderlinePosition).IsEqualTo(underlinePosition);
        await Assert.That(typeface.UnderlineThickness).IsEqualTo(decorationThickness);
        await Assert.That(typeface.StrikethroughPosition).IsEqualTo(strikethroughPosition);
        await Assert.That(typeface.StrikethroughThickness).IsEqualTo(decorationThickness);
        await Assert.That(typeface.CapsHeight).IsEqualTo(1);
        await Assert.That(typeface.XHeight).IsEqualTo(expectedXHeight);
        await Assert.That(typeface.FaceNames[XmlLanguage.GetLanguage("en-US")]).IsEqualTo("Regular");
    }

    /// <summary>Composite matching uses WPF's vector distance and projection tie breaker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositeTypefaceSelectsNearestDefinition()
    {
        const int halfwayWeight = 550;
        const double regularHeight = 0.5;
        const double boldHeight = 0.8;
        const double changedHeight = 0.9;
        var family = new FontFamily();
        family.FamilyTypefaces.Add(new() { Weight = FontWeights.Normal, CapsHeight = regularHeight });
        var bold = new FamilyTypeface { Weight = FontWeights.Bold, CapsHeight = boldHeight };
        family.FamilyTypefaces.Add(bold);
        var typeface = new Typeface(family, FontStyles.Normal, FontWeight.FromOpenTypeWeight(halfwayWeight), FontStretches.Normal);
        await Assert.That(typeface.CapsHeight).IsEqualTo(boldHeight);
        bold.CapsHeight = changedHeight;
        await Assert.That(typeface.CapsHeight).IsEqualTo(changedHeight);
        await Assert.That(typeface.TryGetGlyphTypeface(out _)).IsFalse();
    }

    /// <summary>Equal-distance composite matches use WPF's component tie breaker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositeTypefaceUsesComponentTieBreaker()
    {
        const double lightHeight = 0.5;
        const double mediumHeight = 0.7;
        var family = new FontFamily();
        family.FamilyTypefaces.Add(new() { Weight = FontWeights.Light, CapsHeight = lightHeight });
        family.FamilyTypefaces.Add(new() { Weight = FontWeights.Medium, CapsHeight = mediumHeight });
        var typeface = new Typeface(family, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        await Assert.That(typeface.CapsHeight).IsEqualTo(mediumHeight);
    }

    /// <summary>Anonymous family metrics validate and clamp explicit em values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnonymousFamilyMetricsValidateExplicitValues()
    {
        const double baseline = 0.75;
        const double lineSpacing = 1.5;
        const double maximum = 100;
        var family = new FontFamily { Baseline = baseline, LineSpacing = lineSpacing };
        await Assert.That(family.Baseline).IsEqualTo(baseline);
        await Assert.That(family.LineSpacing).IsEqualTo(lineSpacing);
        family.Baseline = double.PositiveInfinity;
        family.LineSpacing = double.PositiveInfinity;
        await Assert.That(family.Baseline).IsEqualTo(maximum);
        await Assert.That(family.LineSpacing).IsEqualTo(maximum);
        await Assert.That(() => family.Baseline = double.NaN).ThrowsExactly<ArgumentException>();
        await Assert.That(() => family.Baseline = -1).ThrowsExactly<ArgumentException>();
        family.Baseline = 0;
        await Assert.That(() => family.LineSpacing = 0).ThrowsExactly<ArgumentException>();
        await Assert.That(() => family.LineSpacing = double.NaN).ThrowsExactly<ArgumentException>();
        var error = string.Empty;
        var originalCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            try
            {
                family.Baseline = double.NaN;
            }
            catch (ArgumentException exception)
            {
                error = exception.Message;
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }

        await Assert.That(error).IsEqualTo("'Baseline' property value cannot be NaN.");
        var named = new FontFamily(ArialName);
        await Assert.That(() => named.Baseline = double.NaN).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => named.LineSpacing = double.NaN).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Anonymous typeface enumeration reflects changes to the family typeface list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnonymousTypefacesAreALiveReadOnlyView()
    {
        var family = new FontFamily();
        var definitions = family.FamilyTypefaces;
        var typefaces = family.GetTypefaces();
        await Assert.That(typefaces.IsReadOnly).IsTrue();
        await Assert.That(typefaces.Count).IsEqualTo(0);
        definitions.Add(new() { Style = FontStyles.Italic, Weight = FontWeights.Bold });
        await Assert.That(typefaces.Count).IsEqualTo(1);
        using var enumerator = typefaces.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Style).IsEqualTo(FontStyles.Italic);
        await Assert.That(enumerator.Current.Weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(enumerator.Current.FontFamily.Source).IsNull();
        await Assert.That(enumerator.Current.TryGetGlyphTypeface(out var compositeFace)).IsFalse();
        await Assert.That(compositeFace).IsNull();
        await Assert.That(() => typefaces.Clear()).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Anonymous families retain an editable language-name dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnonymousFamilyNamesAreMutable()
    {
        var family = new FontFamily();
        var names = family.FamilyNames;
        var language = XmlLanguage.GetLanguage("en-US");
        await Assert.That(names.IsReadOnly).IsFalse();
        await Assert.That(ReferenceEquals(names, family.FamilyNames)).IsTrue();
        names.Add(language, ArialName);
        await Assert.That(family.FamilyNames[language]).IsEqualTo(ArialName);
    }

    /// <summary>Anonymous family maps are mutable, while named family maps are read-only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnonymousFamilyMapsCanBeEdited()
    {
        var family = new FontFamily();
        var maps = family.FamilyMaps;
        const int expectedCount = 2;
        var first = new FontFamilyMap { Target = ArialName };
        var second = new FontFamilyMap { Target = TahomaName };
        await Assert.That(maps.IsReadOnly).IsFalse();
        await Assert.That(ReferenceEquals(maps, family.FamilyMaps)).IsTrue();
        await Assert.That(() => maps.Add(new())).ThrowsExactly<ArgumentException>();
        maps.Add(first);
        maps.Insert(0, second);
        await Assert.That(maps.Count).IsEqualTo(expectedCount);
        await Assert.That(ReferenceEquals(maps[0], second)).IsTrue();
        await Assert.That(maps.Remove(first)).IsTrue();
        await Assert.That(maps.Remove(first)).IsFalse();
        maps.Clear();
        await Assert.That(maps.Count).IsEqualTo(0);
        var namedMaps = new FontFamily(ArialName).FamilyMaps;
        await Assert.That(namedMaps.IsReadOnly).IsTrue();
        await Assert.That(ReferenceEquals(namedMaps, new FontFamily(TahomaName).FamilyMaps)).IsTrue();
        await Assert.That(() => namedMaps.Remove(first)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Map enumerators retain WPF's captured array and item count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyMapEnumerationCapturesCount()
    {
        var maps = new FontFamily().FamilyMaps;
        var first = new FontFamilyMap { Target = ArialName };
        maps.Add(first);
        using var enumerator = maps.GetEnumerator();
        maps.Add(new FontFamilyMap { Target = TahomaName });
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(ReferenceEquals(enumerator.Current, first)).IsTrue();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(enumerator.Current).IsNull();
    }

    /// <summary>Non-generic map copying follows WPF's element type checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FamilyMapNonGenericCopyUsesWpfTypeCheck()
    {
        var maps = new FontFamily().FamilyMaps;
        var map = new FontFamilyMap { Target = "Example" };
        maps.Add(map);
        var collection = (System.Collections.ICollection)maps;
        await Assert.That(() => collection.CopyTo(new FontFamilyMap[1], 0)).ThrowsExactly<ArgumentException>();
        var destination = new object[1];
        collection.CopyTo(destination, 0);
        await Assert.That(ReferenceEquals(destination[0], map)).IsTrue();
    }

    /// <summary>Anonymous families have no source and compare by object identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnonymousFamiliesUseObjectIdentity()
    {
        var first = new FontFamily();
        var second = new FontFamily();
        var named = new FontFamily(string.Empty);
        await Assert.That(first.Source).IsNull();
        await Assert.That(first.BaseUri).IsNull();
        await Assert.That(first.ToString()).IsEqualTo(string.Empty);
        await Assert.That(first.Equals(first)).IsTrue();
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.Equals(named)).IsFalse();
        await Assert.That(named.Equals(first)).IsTrue();
        await Assert.That(new FontFamily(ArialName).Equals(first)).IsFalse();
        await Assert.That(first.GetHashCode()).IsEqualTo(first.GetHashCode());
    }

    /// <summary>Simple names, escaped commas and whitespace canonicalize as WPF references.</summary>
    /// <param name="left">The first source.</param>
    /// <param name="right">The equivalent source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ArialName, "#ARIAL")]
    [Arguments(" Arial , Times New Roman ", "#arial,#TIMES NEW ROMAN")]
    [Arguments("Example,, Family", "#EXAMPLE,, FAMILY")]
    [Arguments("#Family%23Name", "#family%23name")]
    public async Task EquivalentNamesHaveEqualHashes(string left, string right)
    {
        var first = new FontFamily(left);
        var second = new FontFamily(right);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(second.Equals(first)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Relative locations resolve against the base URI when comparing families.</summary>
    /// <param name="source">The relative family reference.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(RelativeFamily)]
    [Arguments("./nested/../#Example")]
    public async Task RelativeLocationsUseBaseUri(string source)
    {
        var first = new FontFamily(new Uri("file:///first/document.xaml"), source);
        var equivalent = new FontFamily("file:///first/#example");
        var different = new FontFamily(new Uri("file:///second/document.xaml"), source);
        await Assert.That(first.Equals(equivalent)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
        await Assert.That(first.Equals(different)).IsFalse();
    }

    /// <summary>Filename-only references use the default font location, independently of base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFontFileNamesIgnoreBaseUri()
    {
        var first = new FontFamily(new Uri("file:///first/"), "example.ttf#Example");
        var second = new FontFamily(new Uri("file:///second/"), "example.ttf#EXAMPLE");
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Escaped path separators make a location relative to its base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedPathSeparatorUsesBaseUri()
    {
        var first = new FontFamily(new Uri("file:///first/"), "font%2Fsub.ttf#Example");
        var second = new FontFamily(new Uri("file:///second/"), "font%2Fsub.ttf#Example");
        await Assert.That(first.Equals(second)).IsFalse();
    }

    /// <summary>Unresolvable references share WPF's unresolved identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnresolvableReferencesHaveEqualHashes()
    {
        var first = new FontFamily("relative/path/#Example");
        var second = new FontFamily("https://example.test/fonts/#Other");
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Application package references resolve relative to the package part directory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationPackageLocationsUseBaseUri()
    {
        var package = new Uri("application://");
        var firstBase = PackUriHelper.Create(package, new("/first/document.xaml", UriKind.Relative));
        var secondBase = PackUriHelper.Create(package, new("/second/document.xaml", UriKind.Relative));
        var first = new FontFamily(firstBase, RelativeFamily);
        var equivalent = new FontFamily(firstBase, "./#EXAMPLE");
        var different = new FontFamily(secondBase, RelativeFamily);
        await Assert.That(first.Equals(equivalent)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
        await Assert.That(first.Equals(different)).IsFalse();
    }

    /// <summary>References after WPF's limit do not participate in family identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferencesAfterLimitAreIgnored()
    {
        var builder = new StringBuilder();
        for (var index = 0; index < MaximumFamilies; index++)
        {
            _ = builder.Append("Family").Append(index).Append(',');
        }

        var names = builder.ToString();
        var first = new FontFamily($"{names}FirstExtra");
        var second = new FontFamily($"{names}SecondExtra");
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Empty family lists compare equal and retain WPF's identifier hash.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyFamilyListsHaveWpfIdentity()
    {
        var empty = new FontFamily(string.Empty);
        var separators = new FontFamily(" , , ");
        await Assert.That(empty.Equals(separators)).IsTrue();
        await Assert.That(empty.GetHashCode()).IsEqualTo(EmptyIdentityHash);
        await Assert.That(separators.GetHashCode()).IsEqualTo(EmptyIdentityHash);
    }
}
