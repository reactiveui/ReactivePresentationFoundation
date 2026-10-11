// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks compiled inline changes invalidate layout and reach retained text drawing.</summary>
public sealed partial class CompiledBindingRuntimeTests
{
    /// <summary>Checks live Run transfers change measured width and the visible retained draw command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [NotInParallel]
    public async Task TextBlockCompiledRunInvalidatesMeasureAndDrawsLatestText()
    {
        const double FontSize = 10;
        const double AvailableExtent = 1000;
        var previous = TextServices.Measurer;
        TextServices.Measurer = new CompiledInlineTextMeasurer();
        try
        {
            var source = new Model { Text = InitialText };
            var target = new TextBlock { DataContext = source, FontSize = FontSize };
            var run = new Run();
            target.Inlines.Add(run);
            using var expression = BindingOperations.SetBinding(run, Run.TextProperty, CreateDefinition());
            target.Measure(new(AvailableExtent, AvailableExtent));
            target.Arrange(new(0, 0, AvailableExtent, FontSize));
            var initiallyValid = target.IsMeasureValid;
            var initialWidth = target.DesiredSize.Width;
            using var initialDrawing = new DrawingRecorder();
            target.RenderDrawing(initialDrawing);
            var initialText = ((FormattedTextDrawCommand)initialDrawing.Commands[0]).Text.Text;
            source.Text = ReplacementText;
            var invalidated = !target.IsMeasureValid;
            target.Measure(new(AvailableExtent, AvailableExtent));
            target.Arrange(new(0, 0, AvailableExtent, FontSize));
            var changedWidth = target.DesiredSize.Width;
            using var changedDrawing = new DrawingRecorder();
            target.RenderDrawing(changedDrawing);
            var changedText = ((FormattedTextDrawCommand)changedDrawing.Commands[0]).Text.Text;
            await Assert.That(initiallyValid).IsTrue();
            await Assert.That(invalidated).IsTrue();
            await Assert.That(initialWidth).IsEqualTo(InitialText.Length * FontSize);
            await Assert.That(changedWidth).IsEqualTo(ReplacementText.Length * FontSize);
            await Assert.That(initialText).IsEqualTo(InitialText);
            await Assert.That(changedText).IsEqualTo(ReplacementText);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Provides deterministic inline measurement independently of native font services.</summary>
    private sealed class CompiledInlineTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
