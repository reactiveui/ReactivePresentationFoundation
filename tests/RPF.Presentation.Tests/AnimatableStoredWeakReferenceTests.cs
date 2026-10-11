// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="Animatable.ShouldSerializeStoredWeakReference"/>.</summary>
public sealed class AnimatableStoredWeakReferenceTests
{
    /// <summary>Verifies that serialization of the stored weak reference is always suppressed.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task ShouldSerializeIsAlwaysFalse()
    {
        await Assert.That(Animatable.ShouldSerializeStoredWeakReference(new SolidColorBrush())).IsFalse();
        await Assert.That(Animatable.ShouldSerializeStoredWeakReference(new())).IsFalse();
    }
}
