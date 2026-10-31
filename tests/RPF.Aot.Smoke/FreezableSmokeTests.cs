// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Smoke;

/// <summary>Exercises Freezable state transitions after Native AOT publication.</summary>
public sealed class FreezableSmokeTests
{
    /// <summary>The red channel of the brush colour.</summary>
    private const byte RedChannel = 255;

    /// <summary>Checks that freezing and cloning keep the frozen-state contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenBrushCloneBehavesAsFreezable()
    {
        var brush = new SolidColorBrush(Color.FromRgb(RedChannel, 0, 0));
        await Assert.That(brush.IsFrozen).IsFalse();
        brush.Freeze();
        await Assert.That(brush.IsFrozen).IsTrue();

        var clone = brush.Clone();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.Color).IsEqualTo(brush.Color);
        await Assert.That(clone).IsNotSameReferenceAs(brush);
    }
}
