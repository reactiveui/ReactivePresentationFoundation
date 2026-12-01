// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that pasting HTML and XAML from other applications never throws and falls back to text.</summary>
[NotInParallel]
public sealed class RichHtmlPasteTests
{
    /// <summary>The fallback text of the data objects that carry a rich format that cannot be read.</summary>
    private const string FallbackText = "fallback text";

    /// <summary>A PNG of one pixel.</summary>
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";

    /// <summary>The number of elements of the deep nesting test.</summary>
    private const int NestingDepth = 20_000;

    /// <summary>The number of items of the outer list.</summary>
    private const int OuterItems = 2;

    /// <summary>The start index of the nested list.</summary>
    private const int NestedStart = 3;

    /// <summary>The number of columns and of row groups of the table.</summary>
    private const int TableSize = 2;

    /// <summary>A span of two cells.</summary>
    private const int SpanTwo = 2;

    /// <summary>The font size of a level one heading is above this size.</summary>
    private const double HeadingFloor = 24D;

    /// <summary>The font size that 18pt and the legacy font size level five are.</summary>
    private const double ExpectedFontSize = 24D;

    /// <summary>The width of the imported image.</summary>
    private const double ImageWidth = 12D;

    /// <summary>The maximum value of a color channel.</summary>
    private const byte FullChannel = 255;

    /// <summary>The format of the offsets of the clipboard HTML header.</summary>
    private const string OffsetFormat = "D10";

    /// <summary>The hostile markup that must never throw.</summary>
    private static readonly string[] HostileMarkup =
    [
        "<<<>>>&&&;;;<a href=>",
        "<table><tr><td><table><tr><td>x</td></tr></table></td></tr></table>",
        "<table></table><ul></ul><ol><li></li></ol><tr><td>stray</td></tr>",
        "<td>orphan</td><li>orphan</li><caption>c</caption>",
        "<span style=\"font-size:99999999999999999999px;color:#12;font-weight:banana;font-family:;;;\">x</span>",
        "<a href=\"http://exa mple.org\\\\\">x</a><a href=\"\u0001\">y</a>",
        "text with a control \u0001 \u0000 character and a lone surrogate \ud800",
        "<img src=\"data:image/png;base64,!!!notbase64\"><img src=\"\"><img>",
        "<svg><script>1</script></svg><math><mi>x</mi></math><iframe src=\"x\"></iframe>",
        "<font size=\"+999\" color=\"#zzz\" face=\"a;b\">x</font>",
        "<body style=\"white-space:pre\">  keep  \n  spacing  </body>",
    ];

    /// <summary>Gets the hostile markup.</summary>
    /// <returns>The markup of each case.</returns>
    public static IEnumerable<string> HostileCases() => HostileMarkup;

    /// <summary>Pastes real-world browser HTML with classes, unknown attributes and unknown elements.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ForeignBrowserHtmlPastesItsText()
    {
        var box = Paste(Html(
            "<div class=\"x\" data-a=\"1\" onclick=\"evil()\"><custom-tag><span class=\"y\" lang=\"en\" tabindex=\"3\">Hello</span></custom-tag>"
            + " &amp; &lt;world&gt;&nbsp;!</div>"));
        await Assert.That(Text(box)).Contains("Hello & <world>");
    }

    /// <summary>Skips scripts and styles but keeps the rest of the document.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ScriptsStylesAndHiddenContentAreSkipped()
    {
        var box = Paste(Html("<style>p{color:red}</style><script>alert(1)</script><p>kept</p><p style=\"display:none\">hidden</p><noscript>no</noscript>"));
        var text = Text(box);
        await Assert.That(text).Contains("kept");
        await Assert.That(text.Contains("alert", StringComparison.Ordinal)).IsFalse();
        await Assert.That(text.Contains("color", StringComparison.Ordinal)).IsFalse();
        await Assert.That(text.Contains("hidden", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Checks styled blocks and the pasted inline tail keep their distinct formatting.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ClipboardHtmlKeepsAncestorAlignmentAndInlineFormatting()
    {
        var box = Paste(Html("<div style='text-align:right'><p><em>first</em></p></div><p>second</p>tail"));
        var section = First<Section>(box);
        var paragraph = (Paragraph)section.Blocks.FirstBlock!;
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Right);
        await Assert.That(paragraph.Inlines.FirstInline).IsTypeOf<Italic>();
        await Assert.That(Text(box)).Contains("tail");
    }

    /// <summary>Converts ordered and unordered lists with nested lists.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ListsPasteAsLists()
    {
        var box = Paste(Html("<ul><li>one</li><li>two<ol start=\"3\"><li>deep</li></ol></li></ul>"));
        var list = First<List>(box);
        await Assert.That(list.ListItems.Count).IsEqualTo(OuterItems);
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        var nested = (List)list.ListItems[1].Blocks[1];
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.Decimal);
        await Assert.That(nested.StartIndex).IsEqualTo(NestedStart);
    }

    /// <summary>Converts tables with spans, header cells and borders.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TablesPasteAsTables()
    {
        var box = Paste(Html(
            "<table border=\"1\"><thead><tr><th colspan=\"2\">Head</th></tr></thead>"
            + "<tbody><tr><td rowspan=\"2\">a</td><td>b</td></tr><tr><td>c</td></tr></tbody></table>"));
        var table = First<Table>(box);
        await Assert.That(table.Columns.Count).IsEqualTo(TableSize);
        await Assert.That(table.RowGroups.Count).IsEqualTo(TableSize);
        await Assert.That(table.RowGroups[1].Rows[0].Cells[0].RowSpan).IsEqualTo(SpanTwo);
        await Assert.That(table.RowGroups[0].Rows[0].Cells[0].ColumnSpan).IsEqualTo(SpanTwo);
        await Assert.That(table.RowGroups[1].Rows[1].Cells.Count).IsEqualTo(1);
        await Assert.That(Text(box)).Contains("Head");
    }

    /// <summary>Gives headings their size and weight, and preformatted text a monospace family.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task HeadingsAndPreformattedTextKeepTheirLook()
    {
        var box = Paste(Html("<h1>Title</h1><pre>a  b\nc</pre><blockquote>quote</blockquote><hr>"));
        var heading = ParagraphWith(box, "Title");
        await Assert.That(heading.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(heading.FontSize > HeadingFloor).IsTrue();
        var pre = ParagraphWith(box, "a  b");
        await Assert.That(pre.FontFamily.Source).IsEqualTo("Consolas");
        await Assert.That(new TextRange(pre.ContentStart, pre.ContentEnd).Text).Contains("a  b");
        await Assert.That(Text(box)).Contains("quote");
    }

    /// <summary>Imports sub and superscripts, links and line breaks.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task InlineElementsKeepTheirMeaning()
    {
        var box = Paste(Html("<p>x<sub>2</sub>y<sup>3</sup><br>z <a href=\"https://example.org/a\">link</a> <a href=\"javascript:alert(1)\">bad</a></p>"));
        var inlines = AllInlines(box);
        Span? subscript = null;
        Span? superscript = null;
        Hyperlink? link = null;
        var hyperlinks = 0;
        foreach (var inline in inlines)
        {
            if (inline is Span { BaselineAlignment: BaselineAlignment.Subscript } sub)
            {
                subscript = sub;
            }

            if (inline is Span { BaselineAlignment: BaselineAlignment.Superscript } sup)
            {
                superscript = sup;
            }

            if (inline is not Hyperlink found)
            {
                continue;
            }

            link = found;
            hyperlinks++;
        }

        await Assert.That(subscript).IsNotNull();
        await Assert.That(superscript).IsNotNull();
        await Assert.That(hyperlinks).IsEqualTo(1);
        await Assert.That(link!.NavigateUri!.OriginalString).IsEqualTo("https://example.org/a");
        await Assert.That(Text(box)).Contains("bad");
    }

    /// <summary>Reads colors, family, size, weight, style, decoration and alignment from style attributes and font elements.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task StyleDeclarationsAreRead()
    {
        const string declarations = "color:rgb(255, 0, 0);background-color:#00ff00;font-family:'Segoe UI', sans-serif;font-size:18pt;"
            + "font-weight:700;font-style:italic;text-decoration:underline;unknown:1";
        var box = Paste(Html($"<p style=\"text-align:center\"><span style=\"{declarations}\">styled</span><font color=\"blue\" face=\"Arial\" size=\"5\">old</font></p>"));
        var paragraph = ParagraphWith(box, "styled");
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        var run = RunWith(box, "styled");
        await Assert.That(((SolidColorBrush)run.Foreground).Color).IsEqualTo(Color.FromRgb(FullChannel, 0, 0));
        await Assert.That(((SolidColorBrush)run.Background!).Color).IsEqualTo(Color.FromRgb(0, FullChannel, 0));
        await Assert.That(run.FontFamily.Source).IsEqualTo("Segoe UI");
        await Assert.That(run.FontSize).IsEqualTo(ExpectedFontSize);
        await Assert.That(run.FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(run.FontStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(run.TextDecorations.Count).IsEqualTo(1);
        var old = RunWith(box, "old");
        await Assert.That(old.FontFamily.Source).IsEqualTo("Arial");
        await Assert.That(old.FontSize).IsEqualTo(ExpectedFontSize);
    }

    /// <summary>Honours the byte offsets of the clipboard HTML header and ignores the markup around the fragment.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ClipboardHtmlHeaderOffsetsSelectTheFragment()
    {
        const string prefix = "<html><body>outside <!--StartFragment-->";
        const string fragment = "<b>inside</b>";
        const string suffix = "<!--EndFragment--></body></html>";
        const string blank = "Version:0.9\r\nStartHTML:0000000000\r\nEndHTML:0000000000\r\nStartFragment:0000000000\r\nEndFragment:0000000000\r\n";
        var invariant = CultureInfo.InvariantCulture;
        var start = blank.Length + prefix.Length;
        var end = start + fragment.Length;
        var total = end + suffix.Length;
        var header = $"Version:0.9\r\nStartHTML:{blank.Length.ToString(OffsetFormat, invariant)}\r\nEndHTML:{total.ToString(OffsetFormat, invariant)}\r\n"
            + $"StartFragment:{start.ToString(OffsetFormat, invariant)}\r\nEndFragment:{end.ToString(OffsetFormat, invariant)}\r\n";
        var box = Paste(Html(header + prefix + fragment + suffix));
        await Assert.That(Text(box)).Contains("inside");
        await Assert.That(Text(box).Contains("outside", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Falls back to the fragment comments and to the markup after a header with unusable offsets.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task FragmentCommentsAndBrokenHeadersAreHonoured()
    {
        var comments = Paste(Html("junk<!--StartFragment--><i>marked</i><!--EndFragment-->tail"));
        await Assert.That(Text(comments)).Contains("marked");
        await Assert.That(Text(comments).Contains("junk", StringComparison.Ordinal)).IsFalse();
        var broken = Paste(Html("Version:0.9\r\nStartFragment:99999\r\nEndFragment:1\r\n<p>after header</p>"));
        await Assert.That(Text(broken)).Contains("after header");
    }

    /// <summary>Skips images that are not embedded PNG or JPEG data and keeps embedded ones.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ImagesAreSkippedUnlessEmbedded()
    {
        var skipped = Paste(Html("<p>a<img src=\"https://example.org/x.png\">b<img src=\"data:image/gif;base64,AAAA\"></p>"));
        await Assert.That(Text(skipped)).Contains("ab");
        var kept = Paste(Html($"<p><img src=\"data:image/png;base64,{PngBase64}\" width=\"12\" height=\"9\"></p>"));
        InlineUIContainer? container = null;
        foreach (var inline in AllInlines(kept))
        {
            container = inline as InlineUIContainer ?? container;
        }

        await Assert.That(((Image)container!.Child!).Width).IsEqualTo(ImageWidth);
    }

    /// <summary>Never throws for hostile markup.</summary>
    /// <param name="html">The markup.</param>
    /// <returns>The test task.</returns>
    [Test]
    [MethodDataSource(nameof(HostileCases))]
    public async Task HostileMarkupNeverThrows(string html)
    {
        var box = Paste(Html(html));
        await Assert.That(box.Document).IsNotNull();
    }

    /// <summary>Never throws or overflows the stack for very deep nesting.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task DeepNestingNeverThrows()
    {
        var builder = new StringBuilder();
        for (var index = 0; index < NestingDepth; index++)
        {
            _ = builder.Append("<div><span>");
        }

        _ = builder.Append("core");
        var box = Paste(Html(builder.ToString()));
        await Assert.That(Text(box)).Contains("core");
    }

    /// <summary>Falls back to the Unicode text when the HTML holds nothing the editor can show.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task EmptyHtmlFallsBackToText()
    {
        var data = Html("<script>1</script><style>a{}</style>");
        data.SetData(DataFormats.UnicodeText, FallbackText);
        var box = Paste(data);
        await Assert.That(Text(box)).Contains(FallbackText);
    }

    /// <summary>Falls back through unreadable XAML, RTF and HTML to the plain text.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnreadableRichFormatsFallBackToText()
    {
        var data = new DataObject();
        data.SetData(DataFormats.XamlPackage, "not a package"u8.ToArray(), false);
        data.SetData(DataFormats.Xaml, "<Section xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Button/></Section>", false);
        data.SetData(DataFormats.Rtf, "{\\rtf1 \\unknown{{{", false);
        data.SetData(DataFormats.UnicodeText, FallbackText, false);
        var box = Paste(data);
        await Assert.That(Text(box)).Contains(FallbackText);
    }

    /// <summary>Falls back from unparseable XAML to the next rich format.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnreadableXamlFallsBackToTheNextRichFormat()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Xaml, "<not xml", false);
        data.SetData(DataFormats.Html, "<p>from html</p>", false);
        data.SetData(DataFormats.UnicodeText, FallbackText, false);
        var box = Paste(data);
        await Assert.That(Text(box)).Contains("from html");
    }

    /// <summary>Starts at the format the Pasting event chose and does not try the richer ones before it.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task PastingEventCanChooseTheFirstFormat()
    {
        var data = new DataObject();
        data.SetData(DataFormats.Html, "<p>from html</p>", false);
        data.SetData(DataFormats.UnicodeText, FallbackText, false);
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetDataObject(data);
        var box = new RichTextBox();
        string? offered = null;
        DataObject.AddPastingHandler(box, (_, e) =>
        {
            offered = e.FormatToApply;
            e.FormatToApply = DataFormats.UnicodeText;
        });
        box.Paste();
        await Assert.That(offered).IsEqualTo(DataFormats.Html);
        await Assert.That(Text(box)).Contains(FallbackText);
        await Assert.That(Text(box).Contains("from html", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Finds the first top-level block of a type.</summary>
    /// <typeparam name="T">The block type.</typeparam>
    /// <param name="box">The editor.</param>
    /// <returns>The block.</returns>
    private static T First<T>(RichTextBox box)
        where T : Block
    {
        foreach (var block in box.Document.Blocks)
        {
            if (block is T match)
            {
                return match;
            }
        }

        throw new InvalidOperationException($"The document holds no {typeof(T).Name}.");
    }

    /// <summary>Finds the first top-level paragraph whose text contains a string.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The text to look for.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph ParagraphWith(RichTextBox box, string text)
    {
        foreach (var block in box.Document.Blocks)
        {
            if (block is Paragraph paragraph && new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.Contains(text, StringComparison.Ordinal))
            {
                return paragraph;
            }
        }

        throw new InvalidOperationException($"No paragraph holds '{text}'.");
    }

    /// <summary>Lists every inline of the top-level paragraphs, descending into spans.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The inlines in document order.</returns>
    private static List<Inline> AllInlines(RichTextBox box)
    {
        var result = new List<Inline>();
        foreach (var block in box.Document.Blocks)
        {
            if (block is Paragraph paragraph)
            {
                Collect(paragraph.Inlines, result);
            }
        }

        return result;
    }

    /// <summary>Finds the run whose text is exactly a string.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The run text.</param>
    /// <returns>The run.</returns>
    private static Run RunWith(RichTextBox box, string text)
    {
        foreach (var inline in AllInlines(box))
        {
            if (inline is Run run && run.Text == text)
            {
                return run;
            }
        }

        throw new InvalidOperationException($"No run holds '{text}'.");
    }

    /// <summary>Adds inlines and the inlines of their spans.</summary>
    /// <param name="source">The inlines to add.</param>
    /// <param name="target">The destination list.</param>
    private static void Collect(InlineCollection source, List<Inline> target)
    {
        foreach (var inline in source)
        {
            target.Add(inline);
            if (inline is Span span)
            {
                Collect(span.Inlines, target);
            }
        }
    }

    /// <summary>Creates a data object holding HTML.</summary>
    /// <param name="html">The markup.</param>
    /// <returns>The data object.</returns>
    private static DataObject Html(string html)
    {
        var data = new DataObject();
        data.SetData(DataFormats.Html, html, false);
        return data;
    }

    /// <summary>Pastes a data object into a new rich text box.</summary>
    /// <param name="data">The clipboard content.</param>
    /// <returns>The box.</returns>
    private static RichTextBox Paste(IDataObject data)
    {
        _ = InMemoryClipboardBackend.Install();
        Clipboard.SetDataObject(data);
        var box = new RichTextBox();
        box.SelectAll();
        box.Paste();
        return box;
    }

    /// <summary>Reads the document text.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The text.</returns>
    private static string Text(RichTextBox box) => new TextRange(box.Document.ContentStart, box.Document.ContentEnd).Text;
}
