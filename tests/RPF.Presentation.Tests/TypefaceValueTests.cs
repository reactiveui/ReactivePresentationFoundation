// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF typeface constructor and value semantics independently of font loading.</summary>
public sealed class TypefaceValueTests
{
    /// <summary>The primary family used by these value tests.</summary>
    private const string FamilyName = "Example";

    /// <summary>Ordinary constructors use the global UI fallback while explicit null omits it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFallbackParticipatesInEquality()
    {
        Typeface ordinary = new(FamilyName);
        Typeface explicitDefault = new(new FontFamily("example"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, new("#GLOBAL USER INTERFACE"));
        Typeface noFallback = new(new FontFamily(FamilyName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, null!);
        await Assert.That(ordinary.Equals(explicitDefault)).IsTrue();
        await Assert.That(ordinary.GetHashCode()).IsEqualTo(explicitDefault.GetHashCode());
        await Assert.That(ordinary.Equals(noFallback)).IsFalse();
        await Assert.That(noFallback.Equals(new Typeface(new("example"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, null!))).IsTrue();
    }

    /// <summary>Every face component and the fallback family contributes to equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComponentsAndObjectKindControlEquality()
    {
        Typeface face = new(FamilyName);
        Typeface[] different =
        [
            new("Other"),
            new(new FontFamily(FamilyName), FontStyles.Italic, FontWeights.Normal, FontStretches.Normal),
            new(new FontFamily(FamilyName), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            new(new FontFamily(FamilyName), FontStyles.Normal, FontWeights.Normal, FontStretches.Expanded),
            new(new FontFamily(FamilyName), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, new("Other")),
        ];
        foreach (var other in different)
        {
            await Assert.That(face.Equals(other)).IsFalse();
            await Assert.That(other.Equals(face)).IsFalse();
        }

        await Assert.That(EqualsNull(face)).IsFalse();
        await Assert.That(face.Equals(FamilyName)).IsFalse();
        await Assert.That(face.Equals(new DerivedTypeface())).IsTrue();
    }

    /// <summary>The new constructor rejects only the primary family and preserves WPF parameter naming.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndEqualityHaveCanonicalParameters()
    {
        await Assert.That(static () => new Typeface(null!, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal, null!)).Throws<ArgumentNullException>();
        await Assert.That(typeof(Typeface).GetMethod(nameof(Typeface.Equals), [typeof(object)])!.GetParameters()[0].Name).IsEqualTo("o");
        await Assert.That(typeof(Typeface).GetInterfaces().Length).IsEqualTo(0);
    }

    /// <summary>Checks null equality without allowing assertion flow analysis to infer a constant.</summary>
    /// <param name="face">The typeface to compare.</param>
    /// <returns>Whether the typeface considers null equal.</returns>
    private static bool EqualsNull(Typeface face) => face.Equals(null);

    /// <summary>Checks that WPF value equality includes compatible derived instances.</summary>
    private sealed class DerivedTypeface() : Typeface(FamilyName);
}
