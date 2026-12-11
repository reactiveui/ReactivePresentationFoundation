// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CustomPlaceConfigurationOracle;

/// <summary>Checks rooted drive custom-place spellings through genuine WPF.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks rooted drive separator and later-colon behavior.</summary>
    /// <param name="input">The supplied place.</param>
    /// <param name="rejected">Whether WPF rejects the place.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("C:\\a:first", true)]
    [Arguments("C:/", true)]
    [Arguments("C:/Windows", true)]
    [Arguments("C:\\Windows/System32", true)]
    [Arguments("C:\\nonexistent-rpf/child", true)]
    [Arguments("C:\\nonexistent-rpf\\child", false)]
    public async Task RootedDriveSeparatorObservation(string input, bool rejected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RootedDriveSeparatorObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var observed = await ObserveBoundary(input);
        if (rejected)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
        }
    }
}
