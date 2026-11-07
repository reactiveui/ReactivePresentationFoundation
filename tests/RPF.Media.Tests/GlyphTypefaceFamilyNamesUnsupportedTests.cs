// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the host-dependent locale boundary for family and face names.</summary>
public sealed class GlyphTypefaceFamilyNamesUnsupportedTests
{
    /// <summary>A user-dependent locale is not replaced by an unrelated fixed culture.</summary>
    /// <param name="nameId">The preferred or legacy name identifier.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(16)]
    [Arguments(17)]
    public async Task UserDependentNameLocalesReportUnsupportedSelection(int nameId)
    {
        const int preferredFamilyNameId = 16;
        var bytes = ControlledTrueTypeFont.CreateFamilyNames([new(nameId, "Name", Language: 0)]);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        await Assert.That(() => nameId is 1 or preferredFamilyNameId ? face.FamilyNames : face.FaceNames).ThrowsExactly<NotSupportedException>();
    }
}
