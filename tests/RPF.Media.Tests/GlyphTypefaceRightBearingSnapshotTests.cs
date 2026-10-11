// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks trailing bearings derived from RPF's initialized font snapshot.</summary>
public sealed class GlyphTypefaceRightBearingSnapshotTests
{
    /// <summary>First bearing reads after source replacement still use the initialized font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentFirstRightBearingReadsAfterSourceReplacementUseInitializedFont()
    {
        const double expectedBearing = 0.08;
        const double expectedReplacementBearing = -0.62;
        const int readCount = 32;
        const int replacementVariant = 2;
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateRightBearing(0));
        var replacement = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateRightBearing(replacementVariant));
        var face = new GlyphTypeface(fixture.Uri);
        var original = face.RightSideBearings;

        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath, overwrite: true);

        var reads = new Task<double>[readCount];
        for (var index = 0; index < reads.Length; index++)
        {
            reads[index] = Task.Run(() => face.RightSideBearings[1]);
        }

        foreach (var value in await Task.WhenAll(reads))
        {
            await Assert.That(value).IsEqualTo(expectedBearing);
        }

        await Assert.That(original[1]).IsEqualTo(expectedBearing);
        await Assert.That(new GlyphTypeface(fixture.Uri).RightSideBearings[1]).IsEqualTo(expectedReplacementBearing);
    }
}
