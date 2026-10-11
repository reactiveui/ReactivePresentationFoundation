// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using RPF.FontOracle;
using InformationNameId = RPF.FontOracle.ControlledTrueTypeFont.InformationNameId;

namespace RPF.Media.Tests;

/// <summary>Checks the names of the informational records whose language depends on the host.</summary>
public sealed class GlyphTypefaceInformationNamesUnsupportedTests
{
    /// <summary>A record whose language is the user default is reported once, under the host locale.</summary>
    /// <param name="nameId">The informational OpenType name identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(7)]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(10)]
    [Arguments(11)]
    [Arguments(12)]
    [Arguments(13)]
    [Arguments(19)]
    public async Task UserDefaultLanguageResolvesToTheHostLocale(int nameId)
    {
        var bytes = ControlledTrueTypeFont.CreateFamilyNames([new(nameId, "Name", Language: 0)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        var names = GetNames(face, nameId);
        await Assert.That(names.Count).IsEqualTo(1);
        await Assert.That(GlyphTypefaceHostLocale.GetFirstText(names)).IsEqualTo("Name");
        await Assert.That(names.ContainsKey(GlyphTypefaceHostLocale.GetUserDefaultCulture())).IsTrue();
    }

    /// <summary>Chooses the WPF property corresponding to the independent name identifier.</summary>
    /// <param name="face">The initialized font face.</param>
    /// <param name="nameId">The OpenType name identifier.</param>
    /// <returns>The localized dictionary.</returns>
    private static IDictionary<CultureInfo, string> GetNames(GlyphTypeface face, int nameId) => (InformationNameId)nameId switch
    {
        InformationNameId.Copyright => face.Copyrights,
        InformationNameId.Trademark => face.Trademarks,
        InformationNameId.Manufacturer => face.ManufacturerNames,
        InformationNameId.Designer => face.DesignerNames,
        InformationNameId.Description => face.Descriptions,
        InformationNameId.VendorUrl => face.VendorUrls,
        InformationNameId.DesignerUrl => face.DesignerUrls,
        InformationNameId.LicenseDescription => face.LicenseDescriptions,
        InformationNameId.SampleText => face.SampleTexts,
        _ => throw new ArgumentOutOfRangeException(nameof(nameId)),
    };
}
