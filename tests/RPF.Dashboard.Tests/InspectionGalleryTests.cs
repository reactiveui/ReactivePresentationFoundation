// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Dashboard.Tests;

/// <summary>Verifies the offline gallery uses repeatable, independent opaque imagery.</summary>
public sealed class InspectionGalleryTests
{
    /// <summary>The BGRA pixel stride.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The alpha component within each pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>Navigation wraps safely for both directions and extreme offsets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigationWrapsBothDirections()
    {
        var gallery = new InspectionGallery();
        gallery.Move(-1);
        await Assert.That(gallery.SelectedIndex).IsEqualTo(InspectionGallery.Count - 1);
        gallery.Move(1);
        await Assert.That(gallery.SelectedIndex).IsEqualTo(0);
        gallery.Move(int.MaxValue);
        gallery.Move(int.MinValue);
        await Assert.That(gallery.SelectedIndex).IsEqualTo(InspectionGallery.Count - 1);
    }

    /// <summary>Each image has correct BGRA dimensions and fully opaque pixels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScenesAreDistinctOpaqueAndRepeatable()
    {
        var gallery = new InspectionGallery();
        var first = gallery.CreatePixels();
        await Assert.That(gallery.Title).IsEqualTo("Thermal survey · pump bearing");
        await Assert.That(first.Length).IsEqualTo(InspectionGallery.Width * InspectionGallery.Height * BytesPerPixel);
        var opaque = true;
        for (var index = AlphaOffset; index < first.Length; index += BytesPerPixel)
        {
            opaque &= first[index] == byte.MaxValue;
        }

        await Assert.That(opaque).IsTrue();
        for (var index = 1; index < InspectionGallery.Count; index++)
        {
            gallery.Move(1);
            await Assert.That(first.SequenceEqual(gallery.CreatePixels())).IsFalse();
            await Assert.That(gallery.Title).IsEqualTo(index == 1 ? "Alignment grid · optical calibration" : "Signal map · network coverage");
        }

        gallery.Move(1);
        await Assert.That(first.SequenceEqual(gallery.CreatePixels())).IsTrue();
        first[0] ^= byte.MaxValue;
        await Assert.That(first.SequenceEqual(gallery.CreatePixels())).IsFalse();
    }
}
