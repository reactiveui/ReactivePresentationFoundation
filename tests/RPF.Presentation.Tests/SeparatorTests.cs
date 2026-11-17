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

    /// <summary>The top and bottom margin of the theme style of a separator.</summary>
    private const double StyleMargins = 4;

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

    /// <summary>An explicit template supplies the measurement inside the margin of the theme style, and nothing else is drawn.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTemplateControlsLayoutAndSuppressesDefaultLine()
    {
        const double TemplateWidth = 24;
        const double TemplateHeight = 7;
        const double TemplateOffsetX = 48;
        const double TemplateOffsetY = 6.5;
        var separator = new Separator
        {
            Template = new ControlTemplate { Factory = static _ => new Border { Width = TemplateWidth, Height = TemplateHeight } },
        };

        separator.Measure(new(AvailableWidth, AvailableHeight));
        separator.Arrange(new(0, 0, AvailableWidth, AvailableHeight));
        using var drawing = new DrawingRecorder();
        separator.RenderDrawing(drawing);

        await Assert.That(separator.DesiredSize).IsEqualTo(new(TemplateWidth, TemplateHeight + StyleMargins));
        await Assert.That(separator.VisualChildren.Count).IsEqualTo(1);
        await Assert.That(separator.VisualChildren[0].Bounds).IsEqualTo(new(TemplateOffsetX, TemplateOffsetY, TemplateWidth, TemplateHeight));
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
    }
}
