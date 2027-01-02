// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using TUnit.Core.Executors;

namespace RPF.FontOracle;

/// <summary>Checks how WPF chooses a version name across OpenType locales.</summary>
public sealed class GlyphTypefaceVersionLocaleContractTests
{
    /// <summary>Gets the localized version-name scenarios for native WPF.</summary>
    /// <returns>The descriptions, font factories, and expected versions.</returns>
    public static IEnumerable<(string Description, Func<byte[]> CreateFont, double Expected)> Cases()
    {
        foreach (var (description, records, expected) in ControlledTrueTypeFont.VersionLocaleCases())
        {
            yield return (description, () => ControlledTrueTypeFont.CreateVersion(0x00010000, records), expected);
        }
    }

    /// <summary>Checks the selected version under an ambient culture that differs from other candidates.</summary>
    /// <param name="description">The locale-selection behavior under test.</param>
    /// <param name="createFont">Creates the font containing localized name ID 5 records.</param>
    /// <param name="expected">The version parsed from the selected localized record.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Culture("fr-FR")]
    [MethodDataSource(nameof(Cases))]
    public async Task VersionSelectsExpectedLocalizedName(string description, Func<byte[]> createFont, double expected)
    {
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(createFont()).Uri);
        await Assert.That(face.Version).IsEqualTo(expected).Because(description);
    }
}
