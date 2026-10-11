// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the decode option properties of <see cref="BitmapImage"/>.</summary>
public sealed class BitmapImageParityTests
{
    /// <summary>Stores the decode width used by the test.</summary>
    private const int DecodeWidth = 8;

    /// <summary>Decode options are settable only during initialization and are exposed as dependency properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecodeOptionsAreInitializationOnlyDependencyProperties()
    {
        var image = new BitmapImage();
        await Assert.That(() => image.DecodePixelWidth = DecodeWidth).Throws<InvalidOperationException>();

        image.BeginInit();
        image.DecodePixelWidth = DecodeWidth;
        image.Rotation = Rotation.Rotate90;
        image.SourceRect = new(0, 0, 1, 1);

        await Assert.That(image.GetValue(BitmapImage.DecodePixelWidthProperty)).IsEqualTo(DecodeWidth);
        await Assert.That(image.Rotation).IsEqualTo(Rotation.Rotate90);
        await Assert.That(image.SourceRect.Width).IsEqualTo(1);
    }
}
