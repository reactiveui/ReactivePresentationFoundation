// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks edits against a physically retained Run after an inherited font callback fails.</summary>
public sealed class TextBlockFontEarlyFailureEditTests
{
    /// <summary>The inherited paragraph font size.</summary>
    private const double ParagraphFont = 40;

    /// <summary>The selected end boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>Verifies pointer insertion edits the retained physical characters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerInsertionEditsPhysicalTextAfterFontFailure()
    {
        var fixture = await CreateFailedSplit();
        var cachedSource = fixture.Source.Text;
        await Assert.That(cachedSource).IsEqualTo("abcd");
        RecordEdit(fixture, () => fixture.Trailing.ContentStart.InsertTextInRun("!"));

        await Assert.That(fixture.Trailing.Text).IsEqualTo("!bcd");
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo("!bcd");
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("a!bcd");
        await Assert.That(fixture.Source.Text).IsEqualTo(cachedSource);
        await Assert.That(string.Join("|", fixture.Events)).Contains("Text:>!bcd");
    }

    /// <summary>Verifies CLR text assignment replaces the retained physical text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClrAssignmentEditsPhysicalTextAfterFontFailure()
    {
        var fixture = await CreateFailedSplit();
        RecordEdit(fixture, () => fixture.Trailing.Text = "XYZ");

        await Assert.That(fixture.Trailing.Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("aXYZ");
    }

    /// <summary>Verifies direct dependency property assignment replaces the retained physical text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectSetValueEditsPhysicalTextAfterFontFailure()
    {
        var fixture = await CreateFailedSplit();
        RecordEdit(fixture, () => fixture.Trailing.SetValue(Run.TextProperty, "XYZ"));

        await Assert.That(fixture.Trailing.Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("aXYZ");
    }

    /// <summary>Verifies current-value assignment replaces the retained physical text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetCurrentValueEditsPhysicalTextAfterFontFailure()
    {
        var fixture = await CreateFailedSplit();
        RecordEdit(fixture, () => fixture.Trailing.SetCurrentValue(Run.TextProperty, "XYZ"));

        await Assert.That(fixture.Trailing.Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo("XYZ");
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("aXYZ");
    }

    /// <summary>Verifies empty assignment preserves the native physical characters while clearing the cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyAssignmentPreservesRetainedPhysicalTextAfterFontFailure()
    {
        var fixture = await CreateFailedSplit();
        RecordEdit(fixture, () => fixture.Trailing.Text = string.Empty);

        await Assert.That(fixture.Trailing.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo("bcd");
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("abcd");
    }

    /// <summary>Verifies empty value and pointer operations clear physical text after an earlier nonempty edit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyReplacementOperationsClearPhysicalTextAfterNonemptyEdit()
    {
        var setter = await CreateFailedSplit();
        RecordEdit(setter, () => setter.Trailing.Text = "XYZ");
        RecordEdit(setter, () => setter.Trailing.Text = string.Empty);
        await AssertPhysicalEmpty(setter);

        var currentValue = await CreateFailedSplit();
        RecordEdit(currentValue, () => currentValue.Trailing.Text = "XYZ");
        RecordEdit(currentValue, () => currentValue.Trailing.SetCurrentValue(Run.TextProperty, string.Empty));
        await AssertPhysicalEmpty(currentValue);

        var clearValue = await CreateFailedSplit();
        RecordEdit(clearValue, () => clearValue.Trailing.Text = "XYZ");
        RecordEdit(clearValue, () => clearValue.Trailing.ClearValue(Run.TextProperty));
        await AssertPhysicalEmpty(clearValue);

        var pointer = await CreateFailedSplit();
        RecordEdit(pointer, () => pointer.Trailing.Text = "XYZ");
        await Assert.That(pointer.Trailing.ContentStart.DeleteTextInRun(SelectionEnd)).IsEqualTo(SelectionEnd);
        await AssertPhysicalEmpty(pointer);
    }

    /// <summary>Verifies a retained child and its containing paragraph both expose the cleared physical data.</summary>
    /// <param name="fixture">The failed split fixture.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertPhysicalEmpty(Fixture fixture)
    {
        await Assert.That(fixture.Trailing.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(fixture.Trailing.ContentStart, fixture.Trailing.ContentEnd).Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(fixture.Paragraph.ContentStart, fixture.Paragraph.ContentEnd).Text).IsEqualTo("a");
    }

    /// <summary>Creates a clone whose initial inherited font callback aborts the split.</summary>
    /// <returns>The failed split fixture.</returns>
    private static async Task<Fixture> CreateFailedSplit()
    {
        FontRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source) { FontSize = ParagraphFont };
        FlowDocument document = new(paragraph);
        FontRun? clone = null;
        List<string> events = [];
        FontRun.Record.Value = (run, args) =>
        {
            if (ReferenceEquals(run, source) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            clone = run;
            throw new InvalidOperationException("clone-font");
        };
        try
        {
            _ = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        return new(source, paragraph, document, clone!, events);
    }

    /// <summary>Captures the raw property callback sequence for one retained-run edit.</summary>
    /// <param name="fixture">The failed split fixture.</param>
    /// <param name="edit">The edit operation.</param>
    private static void RecordEdit(Fixture fixture, Action edit)
    {
        FontRun.Record.Value = (_, args) => fixture.Events.Add($"{args.Property.Name}:{args.OldValue}>{args.NewValue}");
        try
        {
            edit();
        }
        finally
        {
            FontRun.Record.Value = null;
        }
    }

    /// <summary>Provides native-compatible callbacks on custom Run shells.</summary>
    public sealed class FontRun : Run
    {
        /// <summary>Stores the callback for the current test execution context.</summary>
        internal static readonly AsyncLocal<Action<FontRun, DependencyPropertyChangedEventArgs>?> Record = new();

        /// <summary>Registers observable text and inherited font metadata.</summary>
        static FontRun()
        {
            TextProperty.OverrideMetadata(typeof(FontRun), new FrameworkPropertyMetadata(string.Empty, static (d, e) => Record.Value?.Invoke((FontRun)d, e)));
            FontSizeProperty.OverrideMetadata(typeof(FontRun), new FrameworkPropertyMetadata(
                FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,
                FrameworkPropertyMetadataOptions.Inherits,
                static (d, e) => Record.Value?.Invoke((FontRun)d, e)));
        }
    }

    /// <summary>Stores the failed split objects needed by each operation.</summary>
    /// <param name="Source">The original run.</param>
    /// <param name="Paragraph">The containing paragraph.</param>
    /// <param name="Document">The containing document.</param>
    /// <param name="Trailing">The physically retained trailing run.</param>
    /// <param name="Events">The text property callback log.</param>
    private sealed record Fixture(FontRun Source, Paragraph Paragraph, FlowDocument Document, FontRun Trailing, List<string> Events);
}
