// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CustomPlaceConfigurationOracle;

/// <summary>Checks longer initial prefixes against the current Windows Shell.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks a valid or invalid prefix at a representative length.</summary>
    /// <param name="length">The number of ASCII letters before the suffix.</param>
    /// <param name="invalid">Whether the suffix contains an invalid prefix character.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(32, false)]
    [Arguments(32, true)]
    [Arguments(128, false)]
    [Arguments(128, true)]
    [Arguments(512, false)]
    [Arguments(512, true)]
    public async Task LongPrefixLengthObservation(int length, bool invalid)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/LongPrefixLengthObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var input = $"{new string('a', length)}{(invalid ? "_" : string.Empty)}:first";
        var observed = await ObserveBoundary(input);
        if (invalid)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(_firstPlacePath).IsEqualTo(input);
            await Assert.That(observed.Calls).IsEqualTo($"title|name|options|place:{input}:0|place:second:0");
        }
    }
}
