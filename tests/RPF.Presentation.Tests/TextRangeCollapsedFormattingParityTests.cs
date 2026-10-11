// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary collapsed ranges against native WPF formatting behavior.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class TextRangeCollapsedFormattingParityTests
{
    /// <summary>An invalid value for a text property.</summary>
    private const int InvalidText = 42;

    /// <summary>Character formatting does not change the caret, structure, or later inserted text.</summary>
    /// <param name="initialBold">Whether the run starts bold.</param>
    /// <param name="direction">The caret gravity.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, LogicalDirection.Forward)]
    [Arguments(true, LogicalDirection.Forward)]
    [Arguments(false, LogicalDirection.Backward)]
    [Arguments(true, LogicalDirection.Backward)]
    public async Task CharacterFormattingDoesNotCreateTypingOverrides(bool initialBold, LogicalDirection direction)
    {
        var run = new Run("abc") { FontWeight = initialBold ? FontWeights.Bold : FontWeights.Normal };
        var paragraph = new Paragraph(run);
        var document = new FlowDocument(paragraph);
        var caret = run.ContentStart.GetPositionAtOffset(1, direction)!;
        var range = new TextRange(caret, caret);
        var changed = 0;
        range.Changed += (_, _) => changed++;
        var expected = run.FontWeight;
        range.ApplyPropertyValue(TextElement.FontWeightProperty, initialBold ? FontWeights.Normal : FontWeights.Bold);
        await Assert.That(range.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(expected);
        await Assert.That(changed).IsEqualTo(0);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(run);
        range.Text = "X";
        await Assert.That(changed).IsEqualTo(1);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("aXbc\r\n");
        await Assert.That(range.GetPropertyValue(TextElement.FontWeightProperty)).IsEqualTo(expected);
    }

    /// <summary>Invalid properties and typed values are rejected before any formatting changes.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ValidatesPropertyBeforeValue()
    {
        var run = new Run("abc");
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var caret = run.ContentStart.GetPositionAtOffset(1)!;
        var range = new TextRange(caret, caret);
        var changed = 0;
        range.Changed += (_, _) => changed++;
        var missing = await Assert.That(() => range.ApplyPropertyValue(null!, null)).Throws<ArgumentNullException>();
        var unsupported = await Assert.That(() => range.ApplyPropertyValue(Run.TextProperty, InvalidText)).Throws<ArgumentException>();
        var invalid = await Assert.That(() => range.ApplyPropertyValue(TextElement.FontWeightProperty, null)).Throws<ArgumentException>();
        var unset = await Assert.That(() => range.ApplyPropertyValue(TextElement.FontWeightProperty, DependencyProperty.UnsetValue)).Throws<ArgumentException>();
        await Assert.That(missing!.ParamName).IsEqualTo("formattingProperty");
        await Assert.That(unsupported!.ParamName).IsNull();
        await Assert.That(invalid!.ParamName).IsEqualTo("value");
        await Assert.That(unset!.ParamName).IsEqualTo("value");
        await Assert.That(changed).IsEqualTo(0);
        await Assert.That(run.Text).IsEqualTo("abc");
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(run);
    }
}
