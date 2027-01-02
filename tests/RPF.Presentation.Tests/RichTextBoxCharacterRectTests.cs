// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Checks that retained caret geometry follows the inputs that shaped it.</summary>
[NotInParallel]
public sealed class RichTextBoxCharacterRectTests
{
    /// <summary>The number of queries used to warm up and measure allocation.</summary>
    private const int Queries = 256;

    /// <summary>The number of offsets cycled through in the allocation test.</summary>
    private const int QueryOffsets = 8;

    /// <summary>The font size after changing formatting.</summary>
    private const double LargerFont = 20;

    /// <summary>The width of the editor after narrowing the viewport.</summary>
    private const double NarrowWidth = 80;

    /// <summary>The device scale after changing DPI.</summary>
    private const double HigherDpi = 1.5;

    /// <summary>The width of the embedded visual.</summary>
    private const double ChildWidth = 10;

    /// <summary>The original height of the embedded visual.</summary>
    private const double ChildHeight = 20;

    /// <summary>The height of the embedded visual after the edit.</summary>
    private const double TallerChildHeight = 35;

    /// <summary>The width of the page with two columns.</summary>
    private const double TwoColumnWidth = 240;

    /// <summary>The gap between the two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>Enough lines to fill two columns of the test page.</summary>
    private const int TwoColumnLines = 8;

    /// <summary>The measurement service active before the test.</summary>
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

    /// <summary>Queries the same editor before and after changing a layout input.</summary>
    /// <param name="input">The changed input.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("text")]
    [Arguments("element")]
    [Arguments("local font")]
    [Arguments("inherited font")]
    [Arguments("implicit style")]
    [Arguments("dynamic resource")]
    [Arguments("flow direction")]
    [Arguments("width")]
    [Arguments("DPI")]
    public async Task CharacterRectFollowsLayoutInput(string input)
    {
        const int offset = 12;
        var run = new Run("abcd efgh ijkl mnop qrst");
        var paragraph = new Paragraph(run) { Margin = default };
        var editor = Create(new(paragraph));
        editor.FontSize = FontSize;
        if (input == "dynamic resource")
        {
            editor.Resources["size"] = FontSize;
            run.SetResourceReference(TextElement.FontSizeProperty, "size");
        }

        var before = editor.GetCharacterRect(offset);
        var builds = FlowInternals.LayoutBuildCount;
        ChangeLayoutInput(editor, paragraph, run, input);

        var after = editor.GetCharacterRect(offset);
        var rebuilt = FlowInternals.LayoutBuildCount - builds;
        var repeated = editor.GetCharacterRect(offset);
        var extraBuilds = FlowInternals.LayoutBuildCount - builds - rebuilt;
        await Assert.That(rebuilt).IsGreaterThan(0);
        if (input != "DPI")
        {
            await Assert.That(after).IsNotEqualTo(before);
        }

        await Assert.That(repeated).IsEqualTo(after);
        await Assert.That(extraBuilds).IsEqualTo(0);
    }

    /// <summary>Checks reuse and size invalidation for real children and for pagination stand-ins.</summary>
    /// <param name="inline">Whether the visual sits inside a line.</param>
    /// <param name="paginated">Whether to query a column of a paginated document.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task CharacterRectFollowsEmbeddedChildMeasurement(bool inline, bool paginated)
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        Block container = inline ? new Paragraph(new InlineUIContainer(child)) : new BlockUIContainer(child);
        var document = Document(container, TextParagraph("Text following the embedded visual."));
        using var page = paginated ? Paginate(document, HundredWide, EditorHeight).GetPage(0) : null;
        var editor = page is null ? Create(document) : HostOf(ColumnsOf(page)[0]);
        if (page is not null)
        {
            var standIn = editor.Document.Blocks.FirstBlock is BlockUIContainer block
                ? block.Child
                : ((InlineUIContainer)((Paragraph)editor.Document.Blocks.FirstBlock!).Inlines.FirstInline!).Child;
            standIn!.InvalidateMeasure();
        }

        var before = editor.GetCharacterRect(0);
        var builds = FlowInternals.LayoutBuildCount;
        var repeated = editor.GetCharacterRect(0);
        var unchanged = FlowInternals.LayoutBuildCount - builds;

        child.Height = TallerChildHeight;
        var after = editor.GetCharacterRect(0);
        var refreshed = FlowInternals.LayoutBuildCount - builds - unchanged;
        await Assert.That(repeated).IsEqualTo(before);
        await Assert.That(unchanged).IsEqualTo(0);
        await Assert.That(refreshed).IsGreaterThan(0);
        await Assert.That(after.Height).IsGreaterThan(before.Height);
    }

    /// <summary>Checks that a column gets updated geometry from the editor it shares with other columns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColumnCharacterRectFollowsSharedSourceEdit()
    {
        const int offset = 2;
        var document = Document(TextParagraph("First paragraph"), LinesParagraph(TwoColumnLines));
        document.ColumnWidth = HundredWide;
        document.ColumnGap = ColumnGap;
        using var page = Paginate(document, TwoColumnWidth, FourLinePage).GetPage(0);
        var columns = ColumnsOf(page);
        var left = HostOf(columns[0]);
        var right = HostOf(columns[1]);
        var before = left.GetCharacterRect(offset);
        var run = (Run)ParagraphAt(left.Document, 0).Inlines.FirstInline!;
        run.Text = "\nFirst paragraph";
        var after = left.GetCharacterRect(offset);
        var builds = FlowInternals.LayoutBuildCount;
        var other = right.GetCharacterRect(offset);
        var repeated = FlowInternals.LayoutBuildCount - builds;
        await Assert.That(ReferenceEquals(left.Document, right.Document)).IsTrue();
        await Assert.That(after.Y).IsGreaterThan(before.Y);
        await Assert.That(other).IsEqualTo(after);
        await Assert.That(repeated).IsEqualTo(0);
    }

    /// <summary>Checks allocation on stable editor and paginated layouts.</summary>
    /// <param name="paginated">Whether to query a paginated column containing a stand-in.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedCharacterRectsDoNotAllocate(bool paginated)
    {
        var paragraph = TextParagraph("Caret rectangles");
        var document = paginated
            ? Document(new BlockUIContainer(new Border { Width = ChildWidth, Height = ChildHeight }), paragraph)
            : Document(paragraph);
        using var page = paginated ? Paginate(document, HundredWide, EditorHeight).GetPage(0) : null;
        var editor = page is null ? Create(document) : HostOf(ColumnsOf(page)[0]);
        for (var index = 0; index < Queries; index++)
        {
            _ = editor.GetCharacterRect(index % QueryOffsets);
        }

        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Queries; index++)
        {
            _ = editor.GetCharacterRect(index % QueryOffsets);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Changes one layout input after the first query.</summary>
    /// <param name="editor">The editor that owns the document.</param>
    /// <param name="paragraph">The paragraph that contains the queried text.</param>
    /// <param name="run">The run that contains the queried text.</param>
    /// <param name="input">The input to change.</param>
    private static void ChangeLayoutInput(RichTextBox editor, Paragraph paragraph, Run run, string input)
    {
        if (input == "text")
        {
            run.Text = "abcd\nefgh ijkl mnop qrst";
            return;
        }

        if (input == "element")
        {
            paragraph.Inlines.InsertBefore(run, new LineBreak());
            return;
        }

        if (input == "local font")
        {
            run.FontSize = LargerFont;
            return;
        }

        if (input == "inherited font")
        {
            editor.FontSize = LargerFont;
            return;
        }

        if (input == "implicit style")
        {
            var style = new Style(typeof(Run));
            style.Setters.Add(new Setter(TextElement.FontSizeProperty, LargerFont));
            editor.Resources[typeof(Run)] = style;
            return;
        }

        if (input == "dynamic resource")
        {
            editor.Resources["size"] = LargerFont;
            return;
        }

        if (input == "flow direction")
        {
            editor.FlowDirection = FlowDirection.RightToLeft;
            return;
        }

        if (input == "width")
        {
            var narrow = new Size(NarrowWidth, EditorHeight);
            editor.Measure(narrow);
            editor.Arrange(new(narrow));
            return;
        }

        VisualTreeHelper.SetRootDpi(editor, new(HigherDpi, HigherDpi));
    }
}
