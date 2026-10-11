// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies tiled brushes are constructible through ordinary presentation markup.</summary>
public sealed class TiledBrushXamlTests
{
    /// <summary>The absolute viewport side in the markup fixture.</summary>
    private const double ViewportSize = 8;

    /// <summary>Verifies enums and rectangle values load on an ImageBrush property object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImageBrushLoadsThroughPresentationNamespace()
    {
        const string markup = """
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Border.Background>
                <ImageBrush Viewport="0,0,8,8" ViewportUnits="Absolute" TileMode="Tile" Stretch="Uniform" />
              </Border.Background>
            </Border>
            """;
        var border = (Border)XamlServices.Parse(markup);
        var brush = (ImageBrush)border.Background!;
        await Assert.That(brush.Viewport).IsEqualTo(new(0, 0, ViewportSize, ViewportSize));
        await Assert.That(brush.ViewportUnits).IsEqualTo(BrushMappingMode.Absolute);
        await Assert.That(brush.TileMode).IsEqualTo(TileMode.Tile);
        await Assert.That(brush.Stretch).IsEqualTo(Stretch.Uniform);
        await Assert.That(brush.ImageSource).IsNull();
    }
}
