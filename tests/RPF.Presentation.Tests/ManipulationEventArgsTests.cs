// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the manipulation delta value type.</summary>
[NotInParallel]
public sealed class ManipulationEventArgsTests
{
    /// <summary>The translation X component used by the delta checks.</summary>
    private const double TranslationX = 1;

    /// <summary>The translation Y component used by the delta checks.</summary>
    private const double TranslationY = 2;

    /// <summary>The rotation used by the delta checks.</summary>
    private const double Rotation = 15;

    /// <summary>The scale X component used by the delta checks.</summary>
    private const double ScaleX = 3;

    /// <summary>The scale Y component used by the delta checks.</summary>
    private const double ScaleY = 4;

    /// <summary>The expansion X component used by the delta checks.</summary>
    private const double ExpansionX = 5;

    /// <summary>The expansion Y component used by the delta checks.</summary>
    private const double ExpansionY = 6;

    /// <summary>The delta exposes the four values it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeltaExposesItsComponents()
    {
        var delta = NewDelta();
        var translation = new Vector(TranslationX, TranslationY);
        var scale = new Vector(ScaleX, ScaleY);
        var expansion = new Vector(ExpansionX, ExpansionY);
        await Assert.That(delta.Translation).IsEqualTo(translation);
        await Assert.That(delta.Rotation).IsEqualTo(Rotation);
        await Assert.That(delta.Scale).IsEqualTo(scale);
        await Assert.That(delta.Expansion).IsEqualTo(expansion);
    }

    /// <summary>Creates a delta with fixed values.</summary>
    /// <returns>The delta.</returns>
    private static ManipulationDelta NewDelta() =>
        new(new Vector(TranslationX, TranslationY), Rotation, new Vector(ScaleX, ScaleY), new Vector(ExpansionX, ExpansionY));
}
