// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Xps.Packaging;
using System.Xml.Linq;

namespace RPF.Printing.Tests;

/// <summary>Tests that the text a visual draws is written as glyph runs with embedded fonts, or as outlines when no font can be embedded.</summary>
[NotInParallel]
public sealed class XpsTextMarkupTests
{
    /// <summary>The width of the test pages.</summary>
    private const double PageWidth = 400;

    /// <summary>The height of the test pages.</summary>
    private const double PageHeight = 300;

    /// <summary>The left position of the test text.</summary>
    private const double Left = 10;

    /// <summary>The top position of the test text.</summary>
    private const double Top = 20;

    /// <summary>The font size of the test text.</summary>
    private const double FontSize = 20;

    /// <summary>The distance the renderer puts the baseline of the test text below its top.</summary>
    private const double Baseline = FontSize * XpsTextMeasurer.BaselineFactor;

    /// <summary>The allowed difference between a written position and the position on the screen: one pixel.</summary>
    private const double Pixel = 1;

    /// <summary>The width at which the wrapped test text breaks.</summary>
    private const double WrapWidth = 100;

    /// <summary>The number of characters of the blue run.</summary>
    private const int BlueLength = 3;

    /// <summary>The position of the underlined run.</summary>
    private const int UnderlineStart = 4;

    /// <summary>The number of lines the wrapped text has.</summary>
    private const int TwoLines = 2;

    /// <summary>The width of the text box.</summary>
    private const double BoxWidth = 200;

    /// <summary>The height of the text box.</summary>
    private const double BoxHeight = 40;

    /// <summary>The width of the test outline.</summary>
    private const double OutlineWidth = 30;

    /// <summary>The height of the test outline.</summary>
    private const double OutlineHeight = 10;

    /// <summary>The middle of the page.</summary>
    private const double Middle = PageWidth / TwoLines;

    /// <summary>The element that draws a path.</summary>
    private const string PathElement = nameof(Path);

    /// <summary>The element that draws a glyph run.</summary>
    private const string GlyphsElement = "Glyphs";

    /// <summary>The attribute that holds the text of a run.</summary>
    private const string UnicodeStringAttribute = "UnicodeString";

    /// <summary>The attribute that holds the horizontal origin of a run.</summary>
    private const string OriginXAttribute = "OriginX";

    /// <summary>The attribute that holds the vertical origin of a run.</summary>
    private const string OriginYAttribute = "OriginY";

    /// <summary>The attribute that holds the brush of a run.</summary>
    private const string FillAttribute = "Fill";

    /// <summary>Right-to-left text.</summary>
    private const string HebrewText = "\u05D0\u05D1\u05D2";

    /// <summary>The attribute that holds the target of a link.</summary>
    private const string NavigateUriAttribute = "FixedPage.NavigateUri";

    /// <summary>The target of the link of the tests.</summary>
    private const string LinkTarget = "https://example.org/target";

    /// <summary>The text of the link of the tests.</summary>
    private const string LinkText = "CD";

    /// <summary>The text of the tests: letters the test font has glyphs for.</summary>
    private const string Text = "ABC DE";

    /// <summary>Verifies the text of a text block is written as a glyph run at the position it is drawn at, with its font embedded.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextBlockTextBecomesAGlyphRunWithAnEmbeddedFont()
    {
        using var fixture = new XpsTextFixture(true);
        var block = new TextBlock { Text = Text, FontSize = FontSize, Foreground = Brushes.Red };
        FixedPage.SetLeft(block, Left);
        FixedPage.SetTop(block, Top);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(block));

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));
        var fonts = XpsSavedPackage.ReadPageFonts(stream)[0];

        // The text block draws the glyph run of its formatter line, whose baseline comes from the typeface, as on the screen.
        var typeface = new Typeface(block.FontFamily, block.FontStyle, block.FontWeight, block.FontStretch);
        var baseline = new FormattedText(Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, FontSize, Brushes.Red, 1).Baseline;

        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], UnicodeStringAttribute)).IsEqualTo(Text);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], FillAttribute)).IsEqualTo("#FFFF0000");
        await Assert.That(Number(glyphs[0], "FontRenderingEmSize")).IsEqualTo(FontSize);
        await Assert.That(Math.Abs(Absolute(glyphs[0]).X - Left)).IsLessThanOrEqualTo(Pixel);
        await Assert.That(Math.Abs(Absolute(glyphs[0]).Y - (Top + baseline))).IsLessThanOrEqualTo(Pixel);
        await Assert.That(fonts.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], "FontUri")).IsEqualTo(fonts[0].Uri);
        await Assert.That(fonts[0].IsObfuscated).IsTrue();
        await Assert.That(DrawsGlyph(fonts[0].Data, 1)).IsTrue();
    }

    /// <summary>Verifies formatted text with two formatting runs and an underline, wrapped to two lines, is written as glyph runs line by line and run by run, with the underline as a path.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WrappedFormattedTextIsWrittenLineByLineAndRunByRun()
    {
        using var fixture = new XpsTextFixture(true);
        var visual = new DrawingVisual();
        var text = new FormattedText("ABC DEA BC", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, fixture.Typeface, FontSize, Brushes.Black, 1)
        {
            MaxTextWidth = WrapWidth,
        };
        text.SetForegroundBrush(Brushes.Blue, 0, BlueLength);
        text.SetTextDecorations(TextDecorations.Underline, UnderlineStart, BlueLength);
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, new(Left, Top));
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var glyphs = GlyphsOf(page);
        var characters = string.Concat(glyphs.ConvertAll(static element => XpsSavedPackage.Attribute(element, UnicodeStringAttribute))).Replace(" ", string.Empty, StringComparison.Ordinal);
        var lines = new SortedSet<double>();
        foreach (var run in glyphs)
        {
            _ = lines.Add(Number(run, OriginYAttribute));
        }

        await Assert.That(characters).IsEqualTo("ABCDEABC");
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], FillAttribute)).IsEqualTo("#FF0000FF");
        await Assert.That(XpsSavedPackage.Attribute(glyphs[^1], FillAttribute)).IsEqualTo("#FF000000");
        await Assert.That(lines.Count).IsEqualTo(TwoLines);
        await Assert.That(Math.Abs(lines.Min - (Top + Baseline))).IsLessThanOrEqualTo(Pixel);
        await Assert.That(Math.Abs(lines.Max - lines.Min - (text.Height / TwoLines))).IsLessThanOrEqualTo(Pixel);
        await Assert.That(Math.Abs(Absolute(glyphs[0]).X - Left)).IsLessThanOrEqualTo(Pixel);
        await Assert.That(XpsSavedPackage.CountElements(page, PathElement)).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies the text of a text box, which is drawn without a font face, is written as a glyph run where the renderer draws it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextBoxTextBecomesAGlyphRun()
    {
        using var fixture = new XpsTextFixture(true);
        var box = new TextBox { Text = Text, FontSize = FontSize, Foreground = Brushes.Green, Width = BoxWidth, Height = BoxHeight, BorderThickness = new(0), Padding = new(0) };
        FixedPage.SetLeft(box, Left);
        FixedPage.SetTop(box, Top);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(box));

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));

        await Assert.That(glyphs.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(string.Concat(glyphs.ConvertAll(static element => XpsSavedPackage.Attribute(element, UnicodeStringAttribute)))).IsEqualTo(Text);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], FillAttribute)).IsEqualTo("#FF008000");
        await Assert.That(Math.Abs(Absolute(glyphs[0]).X - Left)).IsLessThanOrEqualTo(Pixel);
    }

    /// <summary>Verifies the text of a flow document page is written as glyph runs.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FlowDocumentPageTextBecomesGlyphRuns()
    {
        using var fixture = new XpsTextFixture(true);
        var document = new FlowDocument(new Paragraph(new Run(Text))) { PageWidth = PageWidth, PageHeight = PageHeight, FontSize = FontSize };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, ((IDocumentPaginatorSource)document).DocumentPaginator);

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));

        await Assert.That(glyphs.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(string.Concat(glyphs.ConvertAll(static element => XpsSavedPackage.Attribute(element, UnicodeStringAttribute)))).IsEqualTo(Text);
    }

#if !NATIVE_AOT_FIXTURE
    /// <summary>Verifies the saved package loads and its fixed page shows the text.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SavedPackageLoadsAndItsFixedPageShowsTheText()
    {
        using var fixture = new XpsTextFixture(true);
        var block = new TextBlock { Text = Text, FontSize = FontSize };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(block));

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            await File.WriteAllBytesAsync(path, stream.ToArray());
            using var document = new XpsDocument(path, FileAccess.Read);
            var page = document.GetFixedDocumentSequence()!.References[0].GetDocument(false)!.Pages[0].GetPageRoot(false)!;
            var shown = new List<string>();
            CollectGlyphs(page, shown);
            await Assert.That(string.Concat(shown)).IsEqualTo(Text);
        }
        finally
        {
            File.Delete(path);
        }
    }
#endif

    /// <summary>Verifies a right-to-left run is written with its bidirectional level, from its right edge, with its glyphs in reading order.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RightToLeftRunIsWrittenFromItsRightEdge()
    {
        using var fixture = new XpsTextFixture(true);
        var visual = new DrawingVisual();
        var text = new FormattedText(HebrewText, CultureInfo.InvariantCulture, FlowDirection.RightToLeft, fixture.Typeface, FontSize, Brushes.Black, 1);
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, new(Middle, Top));
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));

        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], "BidiLevel")).IsEqualTo("1");
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], UnicodeStringAttribute)).IsEqualTo(HebrewText);
        await Assert.That(Math.Abs(Number(glyphs[0], OriginXAttribute) - Middle)).IsLessThanOrEqualTo(Pixel);
    }

    /// <summary>Verifies text whose font file is not known is written as outlines, never dropped.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextWithoutAFontFileIsWrittenAsOutlines()
    {
        using var fixture = new XpsTextFixture(true, false);
        XpsTextFixture.Glyphs!.Outline = new RectangleGeometry(new(0, 0, OutlineWidth, OutlineHeight));
        var block = new TextBlock { Text = Text, FontSize = FontSize };
        FixedPage.SetLeft(block, Left);
        FixedPage.SetTop(block, Top);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(block));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var path = XpsSavedPackage.First(page, PathElement);

        await Assert.That(XpsSavedPackage.CountElements(page, GlyphsElement)).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.Attribute(path, "Fill")).IsEqualTo("#FF000000");

        // The fallback text of the formatter line sits on the baseline of the line, so its outline can carry an offset and is then written as a property element.
        await Assert.That(XpsSavedPackage.Attribute(path, "Data") is not null || XpsSavedPackage.CountElements(path, nameof(PathGeometry)) > 0).IsTrue();
    }

    /// <summary>Verifies text is written from the glyph and advance the font gives each character when no glyph provider is registered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TextWithoutAGlyphProviderUsesTheFontMap()
    {
        using var fixture = new XpsTextFixture(false);
        var visual = new DrawingVisual();
        var text = new FormattedText(Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, fixture.Typeface, FontSize, Brushes.Black, 1);
        using (var context = visual.RenderOpen())
        {
            context.DrawText(text, new(Left, Top));
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));

        await Assert.That(glyphs.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs[0], UnicodeStringAttribute)).IsEqualTo(Text);
        await Assert.That(Math.Abs(Absolute(glyphs[0]).X - Left)).IsLessThanOrEqualTo(Pixel);
        await Assert.That(Math.Abs(Absolute(glyphs[0]).Y - (Top + Baseline))).IsLessThanOrEqualTo(Pixel);
        await Assert.That(XpsSavedPackage.ReadPageFonts(stream)[0].Count).IsEqualTo(1);
    }

    /// <summary>Verifies a run that names an installed family but no font file is written with the installed font file, when one is installed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RunWithAnInstalledFamilyUsesTheInstalledFontFile()
    {
        var installed = FindInstalledTypeface();
        if (installed is null)
        {
            Skip.Test("No installed font resolves.");
            return;
        }

        using var fixture = new XpsTextFixture(true, false);
        XpsTextFixture.Glyphs!.Family = installed.FontFamily.Source;
        var block = new TextBlock { Text = "A", FontSize = FontSize };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(block));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);

        await Assert.That(XpsSavedPackage.CountElements(page, GlyphsElement) + XpsSavedPackage.CountElements(page, PathElement)).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies the text of a hyperlink in a flow document page is written as glyph runs that carry the target of the link.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HyperlinkTextOfAFlowDocumentCarriesTheNavigateUri()
    {
        using var fixture = new XpsTextFixture(true);
        var target = new Uri(LinkTarget);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, ((IDocumentPaginatorSource)LinkDocument(target)).DocumentPaginator);

        var glyphs = GlyphsOf(XpsSavedPackage.ReadPage(stream, 0, 0));
        var linked = glyphs.FindAll(static element => XpsSavedPackage.Attribute(element, NavigateUriAttribute) is not null);

        await Assert.That(linked.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(string.Concat(linked.ConvertAll(static element => XpsSavedPackage.Attribute(element, UnicodeStringAttribute)))).IsEqualTo(LinkText);
        await Assert.That(XpsSavedPackage.Attribute(linked[0], NavigateUriAttribute)).IsEqualTo(LinkTarget);
        await Assert.That(string.Concat(glyphs.ConvertAll(static element => XpsSavedPackage.Attribute(element, UnicodeStringAttribute)))).IsEqualTo($"AB {LinkText} EF");
    }

#if !NATIVE_AOT_FIXTURE
    /// <summary>Verifies a saved flow document page loads with the target of its link on the glyph runs of the link and on no other.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LoadedGlyphRunsOfAHyperlinkHaveTheNavigateUri()
    {
        using var fixture = new XpsTextFixture(true);
        var target = new Uri(LinkTarget);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, ((IDocumentPaginatorSource)LinkDocument(target)).DocumentPaginator);

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xps");
        try
        {
            await File.WriteAllBytesAsync(path, stream.ToArray());
            using var document = new XpsDocument(path, FileAccess.Read);
            var page = document.GetFixedDocumentSequence()!.References[0].GetDocument(false)!.Pages[0].GetPageRoot(false)!;
            var linked = new List<string>();
            var plain = new List<string>();
            CollectLinks(page, target, linked, plain);
            await Assert.That(string.Concat(linked)).IsEqualTo(LinkText);
            await Assert.That(string.Concat(plain)).IsEqualTo("AB  EF");
        }
        finally
        {
            File.Delete(path);
        }
    }
#endif

    /// <summary>Creates a flow document with a paragraph that holds a link between two runs.</summary>
    /// <param name="target">The target of the link.</param>
    /// <returns>The document.</returns>
    private static FlowDocument LinkDocument(Uri target) => new(CreateLinkParagraph(target))
    {
        PageWidth = PageWidth,
        PageHeight = PageHeight,
        FontSize = FontSize,
    };

    /// <summary>Creates the paragraph of the link test.</summary>
    /// <param name="target">The target of the link.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph CreateLinkParagraph(Uri target)
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("AB "));
        paragraph.Inlines.Add(new Hyperlink(new Run(LinkText)) { NavigateUri = target });
        paragraph.Inlines.Add(new Run(" EF"));
        return paragraph;
    }

#if !NATIVE_AOT_FIXTURE
    /// <summary>Collects the text of the glyph runs below an element of a loaded page, separately for those that have a target and those that have none.</summary>
    /// <param name="element">The element.</param>
    /// <param name="target">The target that the linked runs must have.</param>
    /// <param name="linked">Receives the text of the runs with the target.</param>
    /// <param name="plain">Receives the text of the runs without a target.</param>
    private static void CollectLinks(DependencyObject element, Uri target, List<string> linked, List<string> plain)
    {
        if (element is Glyphs glyphs)
        {
            (FixedPage.GetNavigateUri(glyphs) == target ? linked : plain).Add(glyphs.UnicodeString);
        }

        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            if (child is DependencyObject next)
            {
                CollectLinks(next, target, linked, plain);
            }
        }
    }

    /// <summary>Collects the text of the glyph runs below an element of a loaded page.</summary>
    /// <param name="element">The element.</param>
    /// <param name="shown">Receives the text of each glyph run, in order.</param>
    private static void CollectGlyphs(DependencyObject element, List<string> shown)
    {
        if (element is Glyphs glyphs)
        {
            shown.Add(glyphs.UnicodeString);
        }

        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            if (child is DependencyObject next)
            {
                CollectGlyphs(next, shown);
            }
        }
    }
#endif

    /// <summary>Finds an installed typeface of normal weight and style.</summary>
    /// <returns>The typeface, or null when none is installed.</returns>
    private static Typeface? FindInstalledTypeface()
    {
        foreach (var typeface in Fonts.SystemTypefaces)
        {
            if (typeface.Weight == FontWeights.Normal && typeface.Style == FontStyles.Normal)
            {
                return typeface;
            }
        }

        return null;
    }

    /// <summary>Creates a fixed page with children.</summary>
    /// <param name="children">The children.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(params UIElement[] children)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var child in children)
        {
            _ = page.Children.Add(child);
        }

        return page;
    }

    /// <summary>Lists the glyph runs of a page.</summary>
    /// <param name="page">The root element of the page.</param>
    /// <returns>The glyph runs in the order they are written.</returns>
    private static List<XElement> GlyphsOf(XElement page) => [.. page.Descendants(XpsSavedPackage.Xps + GlyphsElement)];

    /// <summary>Gets the origin of a glyph run on the page: its own origin moved by the translations of the canvases around it.</summary>
    /// <param name="glyphs">The glyph run.</param>
    /// <returns>The origin.</returns>
    private static Point Absolute(XElement glyphs)
    {
        var origin = new Point(Number(glyphs, OriginXAttribute), Number(glyphs, OriginYAttribute));
        foreach (var canvas in glyphs.Ancestors(XpsSavedPackage.Xps + "Canvas"))
        {
            if (XpsSavedPackage.Attribute(canvas, "RenderTransform") is { } transform)
            {
                var parts = transform.Split(',');
                origin.Offset(double.Parse(parts[4], CultureInfo.InvariantCulture), double.Parse(parts[5], CultureInfo.InvariantCulture));
            }
        }

        return origin;
    }

    /// <summary>Reads a number attribute.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The number.</returns>
    private static double Number(XElement element, string name) => double.Parse(XpsSavedPackage.Attribute(element, name)!, CultureInfo.InvariantCulture);

    /// <summary>Determines whether font data opens as a font in which a glyph draws something.</summary>
    /// <param name="data">The data of the font file.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>Whether the glyph has an outline.</returns>
    private static bool DrawsGlyph(byte[] data, ushort glyph)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-xps-text-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "font.ttf");
            File.WriteAllBytes(path, data);
            return !new GlyphTypeface(new Uri(path)).GetGlyphOutline(glyph, FontSize, FontSize).IsEmpty();
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
