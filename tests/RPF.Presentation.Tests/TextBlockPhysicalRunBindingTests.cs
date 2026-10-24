// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using FontRun = RPF.Presentation.Tests.TextBlockFontEarlyFailureEditTests.FontRun;

namespace RPF.Presentation.Tests;

/// <summary>Checks genuine expression ownership while physical characters diverge during interrupted editing.</summary>
public sealed class TextBlockPhysicalRunBindingTests
{
    /// <summary>The inherited paragraph font used to interrupt the split.</summary>
    private const double ParagraphFont = 40;

    /// <summary>The selected end boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>Preserves the actual binding and its later source-transfer authority.</summary>
    /// <param name="cached">Whether the expression's effective value was read before editing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BoundRunRetainsExpressionWhilePhysicalChildChanges(bool cached)
    {
        var data = new Source();
        var run = new FontRun();
        var binding = BindingOperations.SetBinding(run, Run.TextProperty, new Binding(nameof(Source.Value)) { Source = data, Mode = BindingMode.OneWay });
        var document = new FlowDocument(new Paragraph(run) { FontSize = ParagraphFont });
        if (cached)
        {
            await Assert.That(run.Text).IsEqualTo("abcd");
        }

        FontRun? child = null;
        FontRun.Record.Value = (owner, args) =>
        {
            if (ReferenceEquals(owner, run) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            child = owner;
            throw new InvalidOperationException("initial font");
        };
        try
        {
            _ = await Assert.That(() => new Bold(run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        child!.ContentStart.InsertTextInRun("!");
        await Assert.That(run.ReadLocalValue(Run.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(BindingOperations.GetBindingExpression(run, Run.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(run.Text).IsEqualTo("abcd");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("a!bcd\r\n");
        var forward = child.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;
        var backward = child.ContentStart.GetPositionAtOffset(1, LogicalDirection.Backward)!;
        data.Value = "WXYZ";
        await Assert.That(run.Text).IsEqualTo("WXYZ");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("WXYZ\r\n");
        await Assert.That(BindingOperations.GetBindingExpression(run, Run.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(run.ContentStart.GetOffsetToPosition(forward)).IsEqualTo(data.Value.Length);
        await Assert.That(run.ContentStart.GetOffsetToPosition(backward)).IsEqualTo(0);
    }

    /// <summary>Supplies a genuine live expression source.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the actual bound source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = "abcd";
    }
}
