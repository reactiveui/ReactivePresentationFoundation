// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CustomPlaceConfigurationOracle;

/// <summary>Checks additional custom-place prefix boundaries against the Windows Shell.</summary>
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>Checks Shell prefix parsing and the location of the first separator.</summary>
    /// <param name="input">The supplied custom place.</param>
    /// <param name="expected">The observed disposition on this Windows host.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("a%:first", "reject")]
    [Arguments("a@:first", "reject")]
    [Arguments("a :first", "reject")]
    [Arguments("a~:first", "reject")]
    [Arguments("a!:first", "reject")]
    [Arguments("long_:first", "reject")]
    [Arguments("long$:first", "reject")]
    [Arguments("a_:", "reject")]
    [Arguments("a_:/first", "reject")]
    [Arguments("a_:\\first", "reject")]
    [Arguments("parent/a_:first", "reject")]
    [Arguments("parent\\a_:first", "skip")]
    [Arguments("missing-rpf/a:first", "reject")]
    [Arguments("missing-rpf/:first", "reject")]
    [Arguments("missing-rpf/a_:", "reject")]
    [Arguments("missing-rpf/a_:/child", "reject")]
    [Arguments("missing-rpf/a_:\\child", "reject")]
    [Arguments("missing-rpf\\a:first", "skip")]
    [Arguments("missing-rpf\\:first", "skip")]
    [Arguments("missing-rpf\\a_:/child", "skip")]
    [Arguments("missing-rpf/a/b:first", "reject")]
    [Arguments("missing-rpf/a\\b:first", "reject")]
    [Arguments("missing-rpf//a:first", "reject")]
    [Arguments("missing-rpf/\\a:first", "reject")]
    [Arguments("missing-rpf/:", "reject")]
    [Arguments("missing-rpf/a::first", "reject")]
    [Arguments("missing-rpf\\a/b:first", "skip")]
    [Arguments("C:/a:first", "reject")]
    [Arguments("a.:first", "accept")]
    [Arguments("a+:first", "accept")]
    [Arguments("a-:first", "accept")]
    [Arguments("00:first", "accept")]
    [Arguments("-a:first", "accept")]
    public async Task MultiPrefixBoundaryObservation(string input, string expected)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/MultiPrefixBoundaryObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var observed = await ObserveBoundary(input);
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"input={input}; calls={observed.Calls}; error={observed.Error?.GetType().FullName}; hresult={observed.Error?.HResult:X8}");
        if (expected == "reject")
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
        else
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(observed.Calls).IsEqualTo(expected == "skip"
                ? CallsWithSecondPlace
                : $"title|name|options|place:{input}:0|place:second:0");
        }
    }
}
