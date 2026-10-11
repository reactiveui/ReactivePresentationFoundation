// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the blocks of a rich text box take the flow direction they inherit from the box, as the inherited WPF property.</summary>
[NotInParallel]
public sealed class RichTextBoxInheritedFlowDirectionTests
{
    /// <summary>The width of the rich text box that is drawn.</summary>
    private const double Width = 300;

    /// <summary>The height of the rich text box that is drawn.</summary>
    private const double Height = 100;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The document and its paragraphs inherit the flow direction of the box, and a local value of a paragraph wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlocksInheritTheFlowDirectionOfTheBox()
    {
        var first = new Paragraph(new Run("ab"));
        var second = new Paragraph(new Run("cd")) { FlowDirection = FlowDirection.LeftToRight };
        var box = new RichTextBox(new FlowDocument(first)) { FlowDirection = FlowDirection.RightToLeft };
        box.Document.Blocks.Add(second);

        await Assert.That(box.Document.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(first.FlowDirection).IsEqualTo(FlowDirection.RightToLeft);
        await Assert.That(second.FlowDirection).IsEqualTo(FlowDirection.LeftToRight);
    }

    /// <summary>A paragraph of a right-to-left box is laid out from the right, and a paragraph that sets left to right stays at the left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphsOfARightToLeftBoxStartAtTheRight()
    {
        var leftToRight = Create(FlowDirection.LeftToRight);
        var rightToLeft = Create(FlowDirection.RightToLeft);

        var plain = Origins(leftToRight);
        var mirrored = Origins(rightToLeft);

        await Assert.That(plain.Count).IsEqualTo(mirrored.Count);
        await Assert.That(mirrored[0]).IsGreaterThan(plain[0]);
        await Assert.That(mirrored[1]).IsEqualTo(plain[1]);
    }

    /// <summary>Creates a laid out rich text box whose first paragraph inherits its direction and whose second sets left to right.</summary>
    /// <param name="direction">The flow direction of the box.</param>
    /// <returns>The rich text box.</returns>
    private static RichTextBox Create(FlowDirection direction)
    {
        var box = new RichTextBox(new FlowDocument(new Paragraph(new Run("ab")))) { FlowDirection = direction };
        box.Document.Blocks.Add(new Paragraph(new Run("cd")) { FlowDirection = FlowDirection.LeftToRight });
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
        return box;
    }

    /// <summary>Records the horizontal origins of the text that the rich text box draws.</summary>
    /// <param name="box">The rich text box.</param>
    /// <returns>The origins in drawing order.</returns>
    private static List<double> Origins(RichTextBox box)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderView(box, drawing);
        var origins = new List<double>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                origins.Add(text.Origin.X);
            }
        }

        return origins;
    }
}
