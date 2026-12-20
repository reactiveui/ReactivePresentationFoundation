// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the metadata of the brushes and the border thickness of a border against WPF's border.</summary>
public sealed class BorderBrushMetadataTests
{
    /// <summary>The width and height of the border.</summary>
    private const double Extent = 10;

    /// <summary>The background and the border brush affect rendering when they are replaced, but not through their subproperties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrushesDoNotAffectRenderingThroughTheirSubproperties()
    {
        var background = (FrameworkPropertyMetadata)Border.BackgroundProperty.GetMetadata(typeof(Border));
        var brush = (FrameworkPropertyMetadata)Border.BorderBrushProperty.GetMetadata(typeof(Border));
        await Assert.That(background.AffectsRender).IsTrue();
        await Assert.That(background.SubPropertiesDoNotAffectRender).IsTrue();
        await Assert.That(brush.AffectsRender).IsTrue();
        await Assert.That(brush.SubPropertiesDoNotAffectRender).IsTrue();
    }

    /// <summary>The border brush and the border thickness have a property changed callback, which clears the pens of the border in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheBorderBrushAndThicknessClearThePensOfTheBorder()
    {
        var brush = Border.BorderBrushProperty.GetMetadata(typeof(Border));
        var thickness = Border.BorderThicknessProperty.GetMetadata(typeof(Border));
        var background = Border.BackgroundProperty.GetMetadata(typeof(Border));
        await Assert.That(brush.PropertyChangedCallback).IsNotNull();
        await Assert.That(thickness.PropertyChangedCallback).IsNotNull();
        await Assert.That(background.PropertyChangedCallback).IsNull();
    }

    /// <summary>A brush whose color changes asks for a repaint of the border without invalidating its arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AChangedBrushColorRepaintsWithoutInvalidatingTheArrangement()
    {
        var background = new SolidColorBrush(Colors.Red);
        var border = new Border { Background = background };
        border.Measure(new(Extent, Extent));
        border.Arrange(new(0, 0, Extent, Extent));
        var repaints = 0;
        border.Invalidated += (_, _) => repaints++;
        background.Color = Colors.Blue;
        await Assert.That(repaints).IsGreaterThan(0);
        await Assert.That(border.IsArrangeValid).IsTrue();
        border.Background = Brushes.Green;
        await Assert.That(border.IsArrangeValid).IsFalse();
    }
}
