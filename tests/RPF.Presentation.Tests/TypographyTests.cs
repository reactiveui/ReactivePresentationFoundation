// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies shared text formatting and styled line layout.</summary>
[NotInParallel]
public sealed class TypographyTests
{
    /// <summary>Stores WrappedTextHeight.</summary>
    private const double WrappedTextHeight = 2;

    /// <summary>Propagates editor formatting without assigning document local values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentFormattingInheritsEditorAndPreservesLocalOverrides()
    {
        const double FirstSize = 18;
        const double SecondSize = 24;
        const double LocalSize = 30;
        var run = new System.Windows.Documents.Run("styled");
        var document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(run));
        var editor = new RichTextBox(document)
        {
            FontSize = FirstSize,
            FontWeight = FontWeights.Bold
        };
        var inherited = run.FontSize;
        var weight = run.FontWeight;
        var formattingCreatedUndo = editor.CanUndo;
        document.FontSize = LocalSize;
        editor.FontSize = SecondSize;
        var local = run.FontSize;
        document.ClearValue(System.Windows.Documents.TextElement.FontSizeProperty);
        var restored = run.FontSize;
        await Assert.That(inherited).IsEqualTo(FirstSize);
        await Assert.That(weight).IsEqualTo(FontWeights.Bold);
        await Assert.That(local).IsEqualTo(LocalSize);
        await Assert.That(restored).IsEqualTo(SecondSize);
        await Assert.That(formattingCreatedUndo).IsFalse();
    }

    /// <summary>Uses inherited font faces for measurement and wraps complete words.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontChangesInvalidateWrappedTextLayout()
    {
        const double AvailableWidth = 5;
        var previous = TextServices.Measurer;
        var measurer = new StyledMeasurer();
        TextServices.Measurer = measurer;
        try
        {
            var text = new TextBlock
            {
                Text = "ab cd",
                TextWrapping = TextWrapping.Wrap
            };
            var owner = new UserControl
            {
                Content = text
            };
            text.Measure(new(AvailableWidth, double.PositiveInfinity));
            var initialHeight = text.DesiredSize.Height;
            owner.FontWeight = FontWeights.Bold;
            var invalidated = !text.IsMeasureValid;
            text.Measure(new(AvailableWidth, double.PositiveInfinity));
            var wrappedHeight = text.DesiredSize.Height;
            var measuredWeight = measurer.LastWeight;
            await Assert.That(initialHeight).IsEqualTo(1);
            await Assert.That(invalidated).IsTrue();
            await Assert.That(wrappedHeight).IsEqualTo(WrappedTextHeight);
            await Assert.That(measuredWeight).IsEqualTo(FontWeights.Bold);
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(previous);
        }
    }

    /// <summary>Shares the native formatting identities across text owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormattingPropertiesShareIdentity()
    {
        await Assert.That(Control.FontFamilyProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.FontFamilyProperty);
        await Assert.That(TextBlock.FontFamilyProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.FontFamilyProperty);
        await Assert.That(Control.FontSizeProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.FontSizeProperty);
        await Assert.That(TextBlock.ForegroundProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.ForegroundProperty);
        await Assert.That(Control.FontWeightProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.FontWeightProperty);
        await Assert.That(TextBlock.FontStretchProperty).IsSameReferenceAs(System.Windows.Documents.TextElement.FontStretchProperty);
    }

    /// <summary>Associates the supplied document before exposing its selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionFormattingUsesEditorAfterConstruction()
    {
        var run = new System.Windows.Documents.Run("styled");
        var document = new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(run));
        var editor = new RichTextBox(document);
        var selection = editor.Selection;
        editor.FontStyle = FontStyles.Italic;
        await Assert.That(selection.GetPropertyValue(System.Windows.Documents.TextElement.FontStyleProperty)).IsEqualTo(FontStyles.Italic);
        await Assert.That(run.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(editor.CanUndo).IsFalse();
    }

    /// <summary>Supplies deterministic widths that change with requested font weight.</summary>
    private sealed class StyledMeasurer : IFormattedTextMeasurer
    {
        /// <summary>The width multiplier for bold text.</summary>
        private const double BoldTextWidthMultiplier = 2;

        /// <summary>Gets the last measured weight.</summary>
        public FontWeight LastWeight { get; private set; }

        /// <summary>Measures default text.</summary>
        /// <param name = "text">The text.</param>
        /// <param name = "fontSize">The font size.</param>
        /// <returns>The text dimensions.</returns>
        public Size Measure(string text, double fontSize) => new(text.Length, 1);

        /// <summary>Measures a styled font face.</summary>
        /// <param name = "text">The text.</param>
        /// <param name = "fontSize">The font size.</param>
        /// <param name = "typeface">The requested face.</param>
        /// <returns>The styled text dimensions.</returns>
        public Size Measure(string text, double fontSize, Typeface typeface)
        {
            LastWeight = typeface.Weight;
            return new(text.Length * (typeface.Weight == FontWeights.Bold ? BoldTextWidthMultiplier : 1), 1);
        }
    }
}
