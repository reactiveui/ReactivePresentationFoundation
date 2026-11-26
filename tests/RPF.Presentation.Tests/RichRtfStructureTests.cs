// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies RTF tables, lists, code pages, pictures and objects through the public text range contract.</summary>
public sealed class RichRtfStructureTests
{
    /// <summary>A one-pixel PNG header that the bounded PNG reader accepts.</summary>
    private const string OnePixelPngHex = "89504E470D0A1A0A0000000D49484452000000010000000108060000001F15C489";

    /// <summary>A one-pixel 24-bit device-independent bitmap.</summary>
    private const string OnePixelDibHex = "28000000" + "01000000" + "01000000" + "0100" + "1800" + "00000000" + "04000000" + "00000000" + "00000000" + "00000000" + "00000000" + "0000FF00";

    /// <summary>The paragraph end that closes the grammar of most fixtures.</summary>
    private const string ParagraphEnd = @"\par}";

    /// <summary>A list marker text group of a bullet.</summary>
    private const string BulletText = @"{\listtext\u" + @"8226?\tab}";

    /// <summary>The number of twips in one device-independent pixel.</summary>
    private const double TwipsPerPixel = 15;

    /// <summary>The count of items in a pair.</summary>
    private const int Pair = 2;

    /// <summary>The count of items in a triple.</summary>
    private const int Triple = 3;

    /// <summary>A column boundary in twips.</summary>
    private const int WideColumnTwips = 3000;

    /// <summary>The length of the text around one embedded picture and its paragraph separator.</summary>
    private const int BeforeAfterLength = 14;

    /// <summary>The thickness in pixels of a 30 twip border.</summary>
    private const double ThinBorder = 2;

    /// <summary>The green component of a fixture color.</summary>
    private const byte MidGreen = 128;

    /// <summary>The left indent in twips.</summary>
    private const int LeftTwips = 720;

    /// <summary>The right indent in twips.</summary>
    private const int RightTwips = 300;

    /// <summary>The space before in twips.</summary>
    private const int BeforeTwips = 150;

    /// <summary>The space after in twips.</summary>
    private const int AfterTwips = 75;

    /// <summary>The first-line indent in twips.</summary>
    private const int HangingTwips = -360;

    /// <summary>The cell gap in twips.</summary>
    private const int GapTwips = 108;

    /// <summary>The goal width of a picture in twips.</summary>
    private const int PictureTwips = 300;

    /// <summary>The goal height of a tall picture in twips.</summary>
    private const int TallPictureTwips = 600;

    /// <summary>The horizontal picture scale.</summary>
    private const double HalfScale = 0.5;

    /// <summary>The vertical picture scale.</summary>
    private const double QuarterScale = 0.25;

    /// <summary>The first column width in pixels of the round-trip fixture.</summary>
    private const double FirstColumnWidth = 100;

    /// <summary>The second column width in pixels of the round-trip fixture.</summary>
    private const double SecondColumnWidth = 50;

    /// <summary>The third column width in pixels of the round-trip fixture.</summary>
    private const double ThirdColumnWidth = 70;

    /// <summary>The start number of the nested list.</summary>
    private const int NestedStart = 3;

    /// <summary>The start number of the round-trip nested list.</summary>
    private const int RoundTripStart = 2;

    /// <summary>The start of the old-style list.</summary>
    private const int OldStart = 4;

    /// <summary>The numbering format code of upper case roman numerals.</summary>
    private const int UpperRomanFormat = 1;

    /// <summary>The numbering format code of lower case roman numerals.</summary>
    private const int LowerRomanFormat = 2;

    /// <summary>The numbering format code of upper case letters.</summary>
    private const int UpperLetterFormat = 3;

    /// <summary>The numbering format code of lower case letters.</summary>
    private const int LowerLetterFormat = 4;

    /// <summary>The numbering format code of ordinal numbers.</summary>
    private const int OrdinalFormat = 5;

    /// <summary>The numbering format code of bullets.</summary>
    private const int BulletFormat = 23;

    /// <summary>The numbering format code of lists without a marker.</summary>
    private const int NoNumberFormat = 255;

    /// <summary>Verifies rows and cells become a table whose column widths come from the cell boundaries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsTableRowsCellsAndColumnWidths()
    {
        var document = Load(@"{\rtf1\ansi\deff0{\fonttbl{\f0 Arial;}}\trowd\trgaph108\cellx3000\cellx6000\pard\intbl A\cell B\cell\row"
            + @"\trowd\trgaph108\cellx3000\cellx6000\pard\intbl C\cell D\cell\row\pard After" + ParagraphEnd);
        var table = (Table)document.Blocks[0];
        var rows = table.RowGroups[0].Rows;
        await Assert.That(document.Blocks.Count).IsEqualTo(Pair);
        await Assert.That(rows.Count).IsEqualTo(Pair);
        await Assert.That(rows[0].Cells.Count).IsEqualTo(Pair);
        await Assert.That(table.Columns.Count).IsEqualTo(Pair);
        await Assert.That(table.Columns[0].Width.Value).IsEqualTo(WideColumnTwips / TwipsPerPixel);
        await Assert.That(CellText(rows[1].Cells[1])).IsEqualTo("D");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("A\r\nB\r\nC\r\nD\r\nAfter\r\n");
        await Assert.That(document.Blocks[1]).IsTypeOf<Paragraph>();
    }

    /// <summary>Verifies cell borders, shading, padding and horizontal merges.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsCellBordersShadingAndHorizontalMerge()
    {
        var document = Load(@"{\rtf1\ansi{\colortbl;\red255\green0\blue0;\red0\green128\blue0;}\trowd\trgaph108"
            + @"\clbrdrb\brdrs\brdrw30\brdrcf1\clcbpat2\cellx2000\clmgf\cellx4000\clmrg\cellx6000"
            + @"\pard\intbl One\cell Two\cell\cell\row"
            + @"\trowd\cellx2000\cellx4000\cellx6000\pard\intbl a\cell b\cell c\cell\row}");
        var table = (Table)document.Blocks[0];
        var cells = table.RowGroups[0].Rows[0].Cells;
        await Assert.That(cells.Count).IsEqualTo(Pair);
        Thickness bottomBorder = new(0, 0, 0, ThinBorder);
        await Assert.That(cells[0].BorderThickness).IsEqualTo(bottomBorder);
        await Assert.That(((SolidColorBrush)cells[0].BorderBrush!).Color).IsEqualTo(Colors.Red);
        await Assert.That(((SolidColorBrush)cells[0].Background!).Color).IsEqualTo(Color.FromRgb(0, MidGreen, 0));
        Thickness gap = new(GapTwips / TwipsPerPixel);
        await Assert.That(cells[0].Padding).IsEqualTo(gap);
        await Assert.That(cells[1].ColumnSpan).IsEqualTo(Pair);
        await Assert.That(table.Columns.Count).IsEqualTo(Triple);
    }

    /// <summary>Verifies a vertical merge continues the cell of the row above.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsVerticalMerge()
    {
        var document = Load(@"{\rtf1\ansi\trowd\clvmgf\cellx2000\cellx4000\pard\intbl Top\cell Right\cell\row"
            + @"\trowd\clvmrg\cellx2000\cellx4000\pard\intbl\cell Below\cell\row}");
        var rows = ((Table)document.Blocks[0]).RowGroups[0].Rows;
        await Assert.That(rows[0].Cells[0].RowSpan).IsEqualTo(Pair);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(1);
        await Assert.That(CellText(rows[1].Cells[0])).IsEqualTo("Below");
    }

    /// <summary>Verifies nested tables use the nested table properties that follow the nested cells.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsNestedTable()
    {
        var document = Load(@"{\rtf1\ansi\trowd\cellx6000\pard\intbl\itap2 Inner\nestcell{\*\nesttableprops\trowd\cellx3000\nestrow}"
            + @"\pard\intbl\itap1 Outer\cell\row}");
        var outer = (Table)document.Blocks[0];
        var cell = outer.RowGroups[0].Rows[0].Cells[0];
        var inner = (Table)cell.Blocks[0];
        await Assert.That(CellText(inner.RowGroups[0].Rows[0].Cells[0])).IsEqualTo("Inner");
        await Assert.That(inner.Columns[0].Width.Value).IsEqualTo(WideColumnTwips / TwipsPerPixel);
        await Assert.That(cell.Blocks.Count).IsEqualTo(Pair);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("Inner\r\nOuter\r\n");
    }

    /// <summary>Verifies list table paragraphs become nested lists with the marker styles WPF maps.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsListTableAsNestedLists()
    {
        var document = Load(@"{\rtf1\ansi{\*\listtable{\list\listtemplateid1{\listlevel\levelnfc23\levelstartat1}{\listlevel\levelnfc4\levelstartat3}\listid7}}"
            + @"{\*\listoverridetable{\listoverride\listid7\listoverridecount0\ls1}}"
            + @"\pard\ls1\ilvl0" + BulletText + @"First\par"
            + @"\pard\ls1\ilvl1{\listtext a.\tab}Nested\par"
            + @"\pard\ls1\ilvl0" + BulletText + @"Second\par\pard Plain" + ParagraphEnd);
        var list = (List)document.Blocks[0];
        await Assert.That(document.Blocks.Count).IsEqualTo(Pair);
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.Disc);
        await Assert.That(list.ListItems.Count).IsEqualTo(Pair);
        var nested = (List)list.ListItems[0].Blocks[1];
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.LowerLatin);
        await Assert.That(nested.StartIndex).IsEqualTo(NestedStart);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("First\r\nNested\r\nSecond\r\nPlain\r\n");
    }

    /// <summary>Verifies each numbering format code maps to the marker style of WPF.</summary>
    /// <param name="format">The level number format code.</param>
    /// <param name="expected">The expected marker style.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, TextMarkerStyle.Decimal)]
    [Arguments(UpperRomanFormat, TextMarkerStyle.UpperRoman)]
    [Arguments(LowerRomanFormat, TextMarkerStyle.LowerRoman)]
    [Arguments(UpperLetterFormat, TextMarkerStyle.UpperLatin)]
    [Arguments(LowerLetterFormat, TextMarkerStyle.LowerLatin)]
    [Arguments(OrdinalFormat, TextMarkerStyle.Decimal)]
    [Arguments(BulletFormat, TextMarkerStyle.Disc)]
    [Arguments(NoNumberFormat, TextMarkerStyle.None)]
    public async Task MapsNumberingFormats(int format, TextMarkerStyle expected)
    {
        var document = Load(@"{\rtf1\ansi{\*\listtable{\list{\listlevel\levelnfc" + format + @"}\listid3}}{\*\listoverridetable{\listoverride\listid3\ls2}}\pard\ls2\ilvl0 Item" + ParagraphEnd);
        await Assert.That(((List)document.Blocks[0]).MarkerStyle).IsEqualTo(expected);
    }

    /// <summary>Verifies old-style paragraph numbering becomes a list with its start number.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsOldStyleParagraphNumbering()
    {
        var document = Load(@"{\rtf1\ansi\pard{\*\pn\pnlvlbody\pnucrm\pnstart4{\pntxta .}}{\pntext IV.\tab}One\par"
            + @"\pard{\*\pn\pnlvlbody\pnucrm\pnstart4{\pntxta .}}{\pntext V.\tab}Two" + ParagraphEnd);
        var list = (List)document.Blocks[0];
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.UpperRoman);
        await Assert.That(list.StartIndex).IsEqualTo(OldStart);
        await Assert.That(list.ListItems.Count).IsEqualTo(Pair);
    }

    /// <summary>Verifies multi-byte code pages decode escaped lead and trail bytes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecodesShiftJisEscapes()
    {
        var document = Load(@"{\rtf1\ansi\ansicpg932{\fonttbl{\f0\fcharset128 MS Gothic;}}\f0 \'93\'fa\'96\'7b\'82\'a0" + ParagraphEnd);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("日本あ\r\n");
    }

    /// <summary>Verifies the font character set selects the code page of its escapes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecodesCyrillicFontCharset()
    {
        var document = Load(@"{\rtf1\ansi\ansicpg1252{\fonttbl{\f0 Arial;}{\f1\fcharset204 Arial;}}\f1 \'cf\'f0\'e8\'e2\'e5\'f2\f0  caf\'e9" + ParagraphEnd);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("Привет café\r\n");
    }

    /// <summary>Verifies Unicode escapes consume the bytes that follow them for the declared fallback length.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipsEscapedFallbackBytesAfterUnicode()
    {
        var document = Load(@"{\rtf1\ansi\ansicpg932\uc2\" + "u26085" + @"\'93\'fa X" + ParagraphEnd);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("日 X\r\n");
    }

    /// <summary>Verifies a device-independent bitmap becomes an image.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsDeviceIndependentBitmap()
    {
        var document = Load(@"{\rtf1\ansi{\pict\dibitmap0\picw1\pich1\picwgoal300\pichgoal300 " + OnePixelDibHex + "}" + ParagraphEnd);
        var image = FindImage(document);
        await Assert.That(((BitmapSource)image.Source!).PixelWidth).IsEqualTo(1);
        await Assert.That(image.Width).IsEqualTo(PictureTwips / TwipsPerPixel);
    }

    /// <summary>Verifies picture scale percentages change the displayed size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AppliesPictureScale()
    {
        var document = Load(@"{\rtf1\ansi{\pict\pngblip\picwgoal300\pichgoal600\picscalex50\picscaley25 " + OnePixelPngHex + "}" + ParagraphEnd);
        var image = FindImage(document);
        await Assert.That(image.Width).IsEqualTo(PictureTwips / TwipsPerPixel * HalfScale);
        await Assert.That(image.Height).IsEqualTo(TallPictureTwips / TwipsPerPixel * QuarterScale);
    }

    /// <summary>Verifies the picture of an embedded object is kept and its native data is dropped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeepsOnlyThePictureOfAnEmbeddedObject()
    {
        var document = Load(@"{\rtf1\ansi Before{\object\objemb{\*\objclass Package}{\*\objdata 0102030405}{\result{\pict\pngblip " + OnePixelPngHex + "}}}After" + ParagraphEnd);
        await Assert.That(FindImage(document)).IsNotNull();
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;
        await Assert.That(text).StartsWith("Before");
        await Assert.That(text).EndsWith("After\r\n");
        await Assert.That(text.Length).IsEqualTo(BeforeAfterLength);
    }

    /// <summary>Verifies pictures without a decoder are dropped instead of failing the load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DropsMetafilePictures()
    {
        var document = Load(@"{\rtf1\ansi A{\pict\wmetafile8\picw10\pich10 0102030405060708}B" + ParagraphEnd);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("AB\r\n");
    }

    /// <summary>Verifies indentation, spacing, scripts and hidden text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsParagraphSpacingScriptsAndHiddenText()
    {
        var document = Load(@"{\rtf1\ansi\pard\li720\ri300\sb150\sa75\fi-360 x{\super up}{\sub dn}{\v hidden}" + ParagraphEnd);
        var paragraph = (Paragraph)document.Blocks[0];
        Thickness expectedMargin = new(LeftTwips / TwipsPerPixel, BeforeTwips / TwipsPerPixel, RightTwips / TwipsPerPixel, AfterTwips / TwipsPerPixel);
        await Assert.That(paragraph.Margin).IsEqualTo(expectedMargin);
        await Assert.That(paragraph.TextIndent).IsEqualTo(HangingTwips / TwipsPerPixel);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("xupdn\r\n");
        await Assert.That(RunAt(paragraph, 1).BaselineAlignment).IsEqualTo(BaselineAlignment.Superscript);
    }

    /// <summary>Verifies a table survives a write and read round trip with spans and borders.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TableSurvivesRtfRoundTrip()
    {
        Table table = new() { CellSpacing = 0 };
        table.Columns.Add(new() { Width = new(FirstColumnWidth) });
        table.Columns.Add(new() { Width = new(SecondColumnWidth) });
        table.Columns.Add(new() { Width = new(ThirdColumnWidth) });
        TableRowGroup group = new();
        table.RowGroups.Add(group);
        TableRow first = new();
        var tall = Cell("Tall");
        tall.RowSpan = Pair;
        tall.BorderThickness = new(1);
        tall.BorderBrush = Brushes.Blue;
        var wide = Cell("Wide");
        wide.ColumnSpan = Pair;
        wide.Background = Brushes.Yellow;
        first.Cells.Add(tall);
        first.Cells.Add(wide);
        TableRow second = new();
        second.Cells.Add(Cell("B1"));
        second.Cells.Add(Cell("B2"));
        group.Rows.Add(first);
        group.Rows.Add(second);
        var restored = RoundTrip(Document(table, new Paragraph(new Run("Tail"))));
        var copy = (Table)restored.Blocks[0];
        var rows = copy.RowGroups[0].Rows;
        await Assert.That(rows.Count).IsEqualTo(Pair);
        await Assert.That(rows[0].Cells.Count).IsEqualTo(Pair);
        await Assert.That(rows[0].Cells[0].RowSpan).IsEqualTo(Pair);
        await Assert.That(rows[0].Cells[1].ColumnSpan).IsEqualTo(Pair);
        await Assert.That(rows[1].Cells.Count).IsEqualTo(Pair);
        await Assert.That(copy.Columns.Count).IsEqualTo(Triple);
        await Assert.That(copy.Columns[0].Width.Value).IsEqualTo(FirstColumnWidth);
        Thickness unit = new(1);
        await Assert.That(rows[0].Cells[0].BorderThickness).IsEqualTo(unit);
        await Assert.That(((SolidColorBrush)rows[0].Cells[0].BorderBrush!).Color).IsEqualTo(Colors.Blue);
        await Assert.That(((SolidColorBrush)rows[0].Cells[1].Background!).Color).IsEqualTo(Colors.Yellow);
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("Tall\r\nWide\r\nB1\r\nB2\r\nTail\r\n");
    }

    /// <summary>Verifies a nested table survives a write and read round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedTableSurvivesRtfRoundTrip()
    {
        Table inner = new() { CellSpacing = 0 };
        TableRowGroup innerGroup = new();
        inner.RowGroups.Add(innerGroup);
        TableRow innerRow = new();
        innerRow.Cells.Add(Cell("In"));
        innerGroup.Rows.Add(innerRow);
        TableCell outerCell = new();
        outerCell.Blocks.Add(inner);
        outerCell.Blocks.Add(new Paragraph(new Run("Out")));
        Table outer = new() { CellSpacing = 0 };
        TableRowGroup outerGroup = new();
        outer.RowGroups.Add(outerGroup);
        TableRow outerRow = new();
        outerRow.Cells.Add(outerCell);
        outerGroup.Rows.Add(outerRow);
        var restored = RoundTrip(Document(outer));
        var cell = ((Table)restored.Blocks[0]).RowGroups[0].Rows[0].Cells[0];
        await Assert.That(CellText(((Table)cell.Blocks[0]).RowGroups[0].Rows[0].Cells[0])).IsEqualTo("In");
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("In\r\nOut\r\n");
    }

    /// <summary>Verifies nested lists with marker styles and start numbers survive a round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListsSurviveRtfRoundTrip()
    {
        List inner = new(new ListItem(new Paragraph(new Run("Sub")))) { MarkerStyle = TextMarkerStyle.LowerRoman, StartIndex = RoundTripStart };
        ListItem firstItem = new(new Paragraph(new Run("One")));
        firstItem.Blocks.Add(inner);
        List outer = new(firstItem) { MarkerStyle = TextMarkerStyle.UpperLatin };
        outer.ListItems.Add(new(new Paragraph(new Run("Two"))));
        var restored = RoundTrip(Document(outer, new Paragraph(new Run("Plain"))));
        var list = (List)restored.Blocks[0];
        await Assert.That(list.MarkerStyle).IsEqualTo(TextMarkerStyle.UpperLatin);
        await Assert.That(list.ListItems.Count).IsEqualTo(Pair);
        var nested = (List)list.ListItems[0].Blocks[1];
        await Assert.That(nested.MarkerStyle).IsEqualTo(TextMarkerStyle.LowerRoman);
        await Assert.That(nested.StartIndex).IsEqualTo(RoundTripStart);
        await Assert.That(new TextRange(restored.ContentStart, restored.ContentEnd).Text).IsEqualTo("One\r\nSub\r\nTwo\r\nPlain\r\n");
    }

    /// <summary>Verifies the written list table carries the list level numbering formats.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WritesListTableAndOverrides()
    {
        List list = new(new ListItem(new Paragraph(new Run("A")))) { MarkerStyle = TextMarkerStyle.Disc };
        var rtf = SaveRtf(Document(list));
        await Assert.That(rtf).Contains(@"{\*\listtable{\list\listtemplateid1");
        await Assert.That(rtf).Contains(@"\levelnfc23");
        await Assert.That(rtf).Contains(@"{\listoverride\listid1\listoverridecount0\ls1}");
        await Assert.That(rtf).Contains(@"\ls1\ilvl0");
    }

    /// <summary>Verifies a device-independent bitmap picture is read, written again without a registered PNG encoder as a device-independent bitmap, and read back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeviceIndependentBitmapSurvivesRoundTrip()
    {
        var source = Load(@"{\rtf1\ansi{\pict\dibitmap0\picw1\pich1 " + OnePixelDibHex + "}" + ParagraphEnd);
        var rtf = SaveRtf(source);
        await Assert.That(rtf).Contains(@"\dibitmap0");
        var restored = RoundTrip(source);
        await Assert.That(((BitmapSource)FindImage(restored).Source!).PixelWidth).IsEqualTo(1);
    }

    /// <summary>Creates a cell with one paragraph.</summary>
    /// <param name="content">The paragraph text.</param>
    /// <returns>The cell.</returns>
    private static TableCell Cell(string content) => new(new Paragraph(new Run(content)));

    /// <summary>Creates a document from blocks.</summary>
    /// <param name="first">The first block.</param>
    /// <param name="second">The optional second block.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Document(Block first, Block? second = null)
    {
        FlowDocument document = new();
        document.Blocks.Add(first);
        if (second is null)
        {
            return document;
        }

        document.Blocks.Add(second);
        return document;
    }

    /// <summary>Gets a run of a paragraph by position.</summary>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="index">The zero-based position among the inlines.</param>
    /// <returns>The run.</returns>
    private static Run RunAt(Paragraph paragraph, int index)
    {
        var position = 0;
        foreach (var inline in paragraph.Inlines)
        {
            if (position == index)
            {
                return (Run)inline;
            }

            position++;
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>Gets the plain text of a table cell without paragraph separators.</summary>
    /// <param name="cell">The cell.</param>
    /// <returns>The text of its first paragraph.</returns>
    private static string CellText(TableCell cell)
    {
        var builder = new StringBuilder();
        foreach (var block in cell.Blocks)
        {
            if (block is not Paragraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is Run run)
                {
                    _ = builder.Append(run.Text);
                }
            }

            break;
        }

        return builder.ToString();
    }

    /// <summary>Finds the first image of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The image.</returns>
    private static Image FindImage(FlowDocument document)
    {
        foreach (var block in document.Blocks)
        {
            if (block is not Paragraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                if (inline is InlineUIContainer { Child: Image image })
                {
                    return image;
                }
            }
        }

        throw new InvalidOperationException("The document has no image.");
    }

    /// <summary>Serializes a complete document as RTF text.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The RTF text.</returns>
    private static string SaveRtf(FlowDocument document)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Rtf);
        return Encoding.ASCII.GetString(stream.ToArray());
    }

    /// <summary>Writes a document as RTF and reads the result into a new document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The restored document.</returns>
    private static FlowDocument RoundTrip(FlowDocument document)
    {
        using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Rtf);
        stream.Position = 0;
        FlowDocument restored = new();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(stream, DataFormats.Rtf);
        return restored;
    }

    /// <summary>Loads RTF grammar through the public contract.</summary>
    /// <param name="rtf">The RTF text.</param>
    /// <returns>The loaded document.</returns>
    private static FlowDocument Load(string rtf)
    {
        FlowDocument document = new();
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(rtf));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Rtf);
        return document;
    }
}
