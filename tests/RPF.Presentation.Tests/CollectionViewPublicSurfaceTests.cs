// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public metadata and intended derived-view surface of <see cref="CollectionView"/>.</summary>
public sealed class CollectionViewPublicSurfaceTests
{
    /// <summary>The IETF language tag used to verify conversion.</summary>
    private const string FrenchCanadianLanguageTag = "fr-CA";

    /// <summary>Culture metadata supports IETF language tags and converts them to a specific culture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CulturePropertyConvertsIetfLanguageTags()
    {
        var descriptor = TypeDescriptor.GetProperties(typeof(CollectionView))[nameof(CollectionView.Culture)];
        var converter = descriptor!.Converter;
        var converted = converter.ConvertFrom(null, CultureInfo.InvariantCulture, FrenchCanadianLanguageTag);

        await Assert.That(converter).IsTypeOf<CultureInfoIetfLanguageTagConverter>();
        await Assert.That(((CultureInfo)converted!).Name).IsEqualTo(FrenchCanadianLanguageTag);
    }

    /// <summary>Projection helpers are restricted to same-assembly derived views while canonical hooks remain protected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProjectionHelpersAndCanonicalHooksHaveExpectedAccessibility()
    {
        const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        var viewItems = typeof(CollectionView).GetProperty("ViewItems", NonPublicInstance)!.GetMethod!;
        var publishProjection = typeof(CollectionView).GetMethod("PublishProjection", NonPublicInstance)!;
        var getEnumerator = typeof(CollectionView).GetMethod("GetEnumerator", NonPublicInstance)!;
        var refreshOverride = typeof(CollectionView).GetMethod("RefreshOverride", NonPublicInstance)!;

        await Assert.That(viewItems.Attributes & MethodAttributes.MemberAccessMask).IsEqualTo(MethodAttributes.FamANDAssem);
        await Assert.That(publishProjection.Attributes & MethodAttributes.MemberAccessMask).IsEqualTo(MethodAttributes.FamANDAssem);
        await Assert.That(getEnumerator.Attributes & MethodAttributes.MemberAccessMask).IsEqualTo(MethodAttributes.Family);
        await Assert.That(refreshOverride.Attributes & MethodAttributes.MemberAccessMask).IsEqualTo(MethodAttributes.Family);
    }
}
