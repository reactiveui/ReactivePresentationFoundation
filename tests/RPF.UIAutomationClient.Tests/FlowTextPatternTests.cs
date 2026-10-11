// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Reads the text of a text box and of a rich text box through the text pattern of the in-process UI Automation client.</summary>
[NotInParallel]
public sealed class FlowTextPatternTests
{
    /// <summary>The factor from a size to its half.</summary>
    private const double Half = 0.5;

    /// <summary>The font size in pixels.</summary>
    private const double FontPixels = 12;

    /// <summary>The second word of the texts.</summary>
    private const string World = "world";

    /// <summary>Verifies the pattern of a text box: the range, the selection, the rectangles, the word at a point and an attribute.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsATextBoxThroughTheTextPattern()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaContentScene scene = new(new TextBox { Text = "Hello world", FontSize = FontPixels, VerticalAlignment = VerticalAlignment.Top });
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var edit = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Edit));
            var pattern = (TextPattern)edit.GetCurrentPattern(TextPattern.Pattern);
            var word = pattern.DocumentRange.FindText(World, false, false);
            word.Select();
            var rectangles = word.GetBoundingRectangles();
            var inside = new Point(rectangles[0].Left + (rectangles[0].Width * Half), rectangles[0].Top + (rectangles[0].Height * Half));
            var atPoint = pattern.RangeFromPoint(inside);
            atPoint.ExpandToEnclosingUnit(TextUnit.Word);
            return UiaFind.Join(
                pattern.DocumentRange.GetText(-1),
                pattern.SupportedTextSelection,
                pattern.GetSelection()[0].GetText(-1),
                rectangles.Length,
                rectangles[0].Width > 0,
                atPoint.GetText(-1),
                word.GetAttributeValue(TextPattern.FontNameAttribute) is string,
                word.GetAttributeValue(TextPattern.IsReadOnlyAttribute));
        });

        await Assert.That(result).IsEqualTo("Hello world|Single|world|1|True|world|True|False");
    }

    /// <summary>Verifies the pattern of a rich text box: paragraphs, a mixed attribute, the found attribute and the children.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsARichTextBoxThroughTheTextPattern()
    {
        var result = await UiaScene.Run(static () =>
        {
            var first = new Paragraph();
            first.Inlines.Add(new Run("plain "));
            first.Inlines.Add(new Bold(new Run(World)));
            var second = new Paragraph();
            second.Inlines.Add(new Run("Second"));
            var document = new FlowDocument();
            document.Blocks.Add(first);
            document.Blocks.Add(second);
            using UiaContentScene scene = new(new RichTextBox(document) { VerticalAlignment = VerticalAlignment.Top });
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            var element = AutomationElement.FromHandle(scene.Handle).FindFirst(TreeScope.Descendants, UiaFind.OfType(ControlType.Document));
            var pattern = (TextPattern)element.GetCurrentPattern(TextPattern.Pattern);
            var bold = pattern.DocumentRange.GetAttributeValue(TextPattern.FontWeightAttribute);
            var found = pattern.DocumentRange.FindAttribute(TextPattern.FontWeightAttribute, FontWeights.Bold.ToOpenTypeWeight(), false);
            var paragraph = pattern.DocumentRange.FindText("Second", false, false);
            paragraph.ExpandToEnclosingUnit(TextUnit.Paragraph);
            _ = paragraph.Move(TextUnit.Paragraph, -1);
            return UiaFind.Join(
                pattern.DocumentRange.GetText(-1).Replace("\r\n", "/"),
                Equals(bold, TextPattern.MixedAttributeValue),
                found.GetText(-1),
                paragraph.GetText(-1).Replace("\r\n", "/"),
                pattern.GetVisibleRanges().Length);
        });

        await Assert.That(result).IsEqualTo("plain world/Second|True|world|plain world/|1");
    }
}
