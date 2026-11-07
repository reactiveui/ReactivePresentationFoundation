// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the documented boundary of localized version selection.</summary>
public sealed class GlyphTypefaceVersionUnsupportedTests
{
    /// <summary>The shared localized version text.</summary>
    private const string VersionText = "Version 2.5";

    /// <summary>The number represented by the shared version text.</summary>
    private const double ExpectedVersion = 2.5;

    /// <summary>Distinct localized strings are not silently selected using a platform-dependent locale order.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task DistinctLocalizedVersionsReportUnsupportedSelection()
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(
            0x00010000,
            [new(VersionText), new("Version 3.5", Language: 0x0407)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(() => face.Version).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Identical localized strings have the same value regardless of locale order.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task IdenticalLocalizedVersionsDoNotRequireLocaleSelection()
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(
            0x00010000,
            [new(VersionText), new(VersionText, Language: 0x0407)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(face.Version).IsEqualTo(ExpectedVersion);
    }
}
