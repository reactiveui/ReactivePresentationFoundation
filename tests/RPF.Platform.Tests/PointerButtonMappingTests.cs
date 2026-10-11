// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies the mapping of native button identities to mouse buttons.</summary>
public sealed class PointerButtonMappingTests
{
    /// <summary>Every identity a backend reports maps to its mouse button.</summary>
    /// <param name="host">The host identity.</param>
    /// <param name="expected">The expected button.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1U, MouseButton.Left)]
    [Arguments(2U, MouseButton.Right)]
    [Arguments(3U, MouseButton.Middle)]
    [Arguments(4U, MouseButton.XButton1)]
    [Arguments(5U, MouseButton.XButton2)]
    public async Task KnownIdentitiesMapToTheirButtons(uint host, MouseButton expected)
    {
        var mapped = PointerButtonMapping.TryMap(host, out var button);

        await Assert.That(mapped).IsTrue();
        await Assert.That(button).IsEqualTo(expected);
    }

    /// <summary>Identities that name no button are rejected.</summary>
    /// <param name="host">The host identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(6U)]
    [Arguments(uint.MaxValue)]
    public async Task UnknownIdentitiesAreRejected(uint host) => await Assert.That(PointerButtonMapping.TryMap(host, out _)).IsFalse();
}
