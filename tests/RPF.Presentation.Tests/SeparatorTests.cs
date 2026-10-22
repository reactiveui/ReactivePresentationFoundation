// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the default separator behavior and explicit template handling.</summary>
public sealed class SeparatorTests
{
    /// <summary>The finite width offered during layout.</summary>
    private const double AvailableWidth = 120;

    /// <summary>The finite height offered during measurement.</summary>
    private const double AvailableHeight = 24;

    /// <summary>The arranged height used for the centered line check.</summary>
    private const double ArrangeHeight = 8;

    /// <summary>The expected top coordinate for the centered line.</summary>
    private const double ExpectedLineY = 3.5;

    /// <summary>The default line thickness.</summary>
    private const double LineThickness = 1;

    /// <summary>Separators inherit control behavior but default to disabled and nonfocusable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultsAreDisabledAndNonFocusable()
    {
        var separator = new Separator();
        await Assert.That(separator.IsEnabled).IsFalse();
        await Assert.That(separator.Focusable).IsFalse();
        await Assert.That(separator is Control).IsTrue();
    }

    /// <summary>The untemplated separator has no intrinsic length and stretches its centered line during arrange.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultLayoutAndRenderingUseHorizontalLine()
    {
        var separator = new Separator();
        separator.Measure(new(AvailableWidth, AvailableHeight));
        separator.Arrange(new(0, 0, AvailableWidth, ArrangeHeight));

        using var drawing = new DrawingRecorder();
        separator.RenderDrawing(drawing);

        await Assert.That(separator.DesiredSize).IsEqualTo(new(0, LineThickness));
        await Assert.That(drawing.Commands.Count).IsEqualTo(1);
        var line = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        await Assert.That(line.Brush).IsSameReferenceAs(separator.Foreground);
        await Assert.That(line.Rect).IsEqualTo(new(0, ExpectedLineY, AvailableWidth, LineThickness));
        await Assert.That(line.Pen).IsNull();
    }

    /// <summary>An explicit width still determines measurement and the centered line's actual arranged length.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitWidthStillDeterminesDesiredAndRenderedLength()
    {
        const int SlotWidth = 240;
        var separator = new Separator { Width = AvailableWidth };
        separator.Measure(new(SlotWidth, AvailableHeight));
        separator.Arrange(new(0, 0, SlotWidth, ArrangeHeight));
        using var drawing = new DrawingRecorder();
        separator.RenderDrawing(drawing);
        await Assert.That(separator.DesiredSize).IsEqualTo(new(AvailableWidth, LineThickness));
        var line = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        await Assert.That(line.Rect).IsEqualTo(new(0, ExpectedLineY, AvailableWidth, LineThickness));
    }

    /// <summary>An explicit template supplies measurement and suppresses the fallback line.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTemplateControlsLayoutAndSuppressesDefaultLine()
    {
        const double TemplateWidth = 24;
        const double TemplateHeight = 7;
        const double TemplateOffsetX = 48;
        const double TemplateOffsetY = 8.5;
        var separator = new Separator
        {
            Template = new ControlTemplate { Factory = static _ => new Border { Width = TemplateWidth, Height = TemplateHeight } },
        };

        separator.Measure(new(AvailableWidth, AvailableHeight));
        separator.Arrange(new(0, 0, AvailableWidth, AvailableHeight));
        using var drawing = new DrawingRecorder();
        separator.RenderDrawing(drawing);

        await Assert.That(separator.DesiredSize).IsEqualTo(new(TemplateWidth, TemplateHeight));
        await Assert.That(separator.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(separator.VisualChildren[0].Bounds).IsEqualTo(new(TemplateOffsetX, TemplateOffsetY, TemplateWidth, TemplateHeight));
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Checks that a drawing command has the requested concrete type.</summary>
    /// <typeparam name="T">The expected command type.</typeparam>
    /// <param name="value">The drawing command.</param>
    /// <returns>The command cast to the requested type.</returns>
    private static async Task<T> RequireType<T>(object value)
    {
        await Assert.That(value).IsTypeOf<T>();
        return (T)value;
    }
}
