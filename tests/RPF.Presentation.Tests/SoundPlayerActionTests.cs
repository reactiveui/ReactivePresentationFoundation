// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the sound player action surface.</summary>
public sealed class SoundPlayerActionTests
{
    /// <summary>Verifies the source round-trips and disposal is safe.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SourceRoundTripsAndDisposes()
    {
        using var action = new SoundPlayerAction();
        await Assert.That(action.Source).IsNull();
        var source = new Uri("file:///sound.wav");
        action.Source = source;
        await Assert.That(action.GetValue(SoundPlayerAction.SourceProperty)).IsSameReferenceAs(source);
        action.Dispose();
    }
}
