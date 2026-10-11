// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies inherited font transitions during physical Run lifting.</summary>
public sealed class TextBlockFontDetachTests
{
    /// <summary>Defines the paragraph font used by the native fixture.</summary>
    private const double ParagraphFont = 40;

    /// <summary>Defines the selected end character boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>Defines the unchanged physical document text.</summary>
    private const string DocumentText = "abcd\r\n";

    /// <summary>Checks native callback order and independent logical and physical ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeSplitPublishesInheritedFontDetachPhases()
    {
        FontRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source) { FontSize = ParagraphFont };
        FlowDocument document = new(paragraph);
        List<string> events = [];
        FontRun.Record.Value = (run, args) => events.Add($"{args.Property.Name}:{args.OldValue}>{args.NewValue}:{run.Parent?.GetType().Name ?? "null"}:{run.Text}");
        try
        {
            _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!);
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        await Assert.That(string.Join("|", events)).IsEqualTo("FontSize:12>40:FontRun:|Text:>bcd:FontRun:bcd" +
            "|FontSize:40>12:null:abcd" +
            "|FontSize:40>12:FontRun:bcd" +
            "|FontSize:12>40:Paragraph:bcd" +
            "|FontSize:12>40:Paragraph:abcd|Text:abcd>a:Paragraph:a" +
            "|FontSize:12>40:FontRun:|Text:>d:FontRun:d" +
            "|FontSize:40>12:null:bcd" +
            "|FontSize:40>12:FontRun:d" +
            "|FontSize:12>40:Paragraph:d" +
            "|FontSize:12>40:Paragraph:bcd|Text:bcd>bc:Paragraph:bc" +
            "|FontSize:40>12:null:bc" +
            "|FontSize:12>40:Bold:bc");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(DocumentText);
    }

    /// <summary>Retains transferred physical characters before the clone's cached Text value initializes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialCloneFontFailureRetainsTransferredCharacters()
    {
        FontRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source) { FontSize = ParagraphFont };
        FlowDocument document = new(paragraph);
        FontRun? clone = null;
        InvalidOperationException failure = new("clone-font");
        FontRun.Record.Value = (run, args) =>
        {
            if (ReferenceEquals(run, source) || args.Property != TextElement.FontSizeProperty)
            {
                return;
            }

            clone = run;
            throw failure;
        };
        try
        {
            var actual = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        await Assert.That(clone).IsNotNull();
        await Assert.That(clone!.Parent).IsSameReferenceAs(source);
        await Assert.That(clone.FontSize).IsEqualTo(ParagraphFont);
        await Assert.That(clone.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(clone.ContentStart, clone.ContentEnd).Text).IsEqualTo("bcd");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(DocumentText);
    }

    /// <summary>Retains physical containment when the source's logical detach callback throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontDetachFailureRetainsPhysicalContainerAndStopsDescendantPublication()
    {
        FontRun source = new() { Text = "abcd" };
        Paragraph paragraph = new(source) { FontSize = ParagraphFont };
        FlowDocument document = new(paragraph);
        var retained = source.ContentStart;
        FontRun? clone = null;
        List<string> events = [];
        InvalidOperationException failure = new("font-detach");
        FontRun.Record.Value = (run, args) =>
        {
            if (!ReferenceEquals(run, source))
            {
                clone = run;
            }

            events.Add($"{args.Property.Name}:{args.OldValue}>{args.NewValue}");
            if (!ReferenceEquals(run, source) || args.Property != TextElement.FontSizeProperty || run.Parent is not null)
            {
                return;
            }

            throw failure;
        };
        try
        {
            var actual = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        await Assert.That(string.Join("|", events)).IsEqualTo("FontSize:12>40|Text:>bcd" +
            "|FontSize:40>12");
        await Assert.That(source.Parent).IsNull();
        await Assert.That(clone).IsNotNull();
        await Assert.That(clone!.FontSize).IsEqualTo(ParagraphFont);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(source);
        await Assert.That(retained.IsInSameDocument(document.ContentStart)).IsTrue();
        await Assert.That(retained.Paragraph).IsNull();
        await Assert.That(source.ContentStart.IsInSameDocument(retained)).IsTrue();
        await Assert.That(source.ContentStart.IsInSameDocument(document.ContentStart)).IsTrue();
        await Assert.That(source.ContentStart.Paragraph).IsNull();
        await Assert.That(source.Text).IsEqualTo("abcd");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo(DocumentText);
    }

    /// <summary>Records native-compatible metadata callbacks for custom Run shells.</summary>
    public sealed class FontRun : Run
    {
        /// <summary>Stores the callback for the current test execution context.</summary>
        internal static readonly AsyncLocal<Action<FontRun, DependencyPropertyChangedEventArgs>?> Record = new();

        /// <summary>Initializes the native-compatible metadata callbacks.</summary>
        static FontRun()
        {
            TextProperty.OverrideMetadata(typeof(FontRun), new FrameworkPropertyMetadata(string.Empty, static (d, e) => Record.Value?.Invoke((FontRun)d, e)));
            FontSizeProperty.OverrideMetadata(typeof(FontRun), new FrameworkPropertyMetadata(
                FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,
                FrameworkPropertyMetadataOptions.Inherits,
                static (d, e) => Record.Value?.Invoke((FontRun)d, e)));
        }
    }
}
