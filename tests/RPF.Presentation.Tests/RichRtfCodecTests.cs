// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies RTF parsing through the public text range contract.</summary>
public sealed class RichRtfCodecTests
{
    /// <summary>Verifies fields preserve passive navigation and skip unknown destinations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsHyperlinkAndSkipsUnknownDestination()
    {
        var document = Load("""{\rtf1 before{\*\private ignored}{\field{\*\fldinst { HYPERLINK "https://example.com" }}{\fldrslt {\b link}}}after\par}""");
        var link = (Hyperlink)((Paragraph)document.Blocks[0]).Inlines[1];
        await Assert.That(link.NavigateUri!.AbsoluteUri).IsEqualTo("https://example.com/");
        await Assert.That(((Run)link.Inlines[0]).FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("beforelinkafter\r\n");
    }

    /// <summary>Verifies the grammar emitted by native WPF preserves character properties.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsNativeWpfParagraphGrammar()
    {
        const string rtf = @"{\rtf1\ansi\ansicpg1252\uc1\htmautsp\deff2{\fonttbl{\f0\fcharset0 Times New Roman;}{\f2\fcharset0 Arial;}}"
            + @"{\colortbl\red0\green0\blue0;\red255\green255\blue255;\red65\green105\blue225;\red255\green255\blue0;}"
            + @"\loch\hich\dbch\pard\plain\ltrpar\itap0{\lang1033\fs27\f2\cf0\qj{\f2{\ltrch Plain caf\'e9 \u-10179?\u-8704? }"
            + @"{\b\ltrch bold}{\ltrch  plus }{\i\ltrch italic}{\ul\cf2\highlight3\ltrch  underline}\li0\ri0\sa0\sb0\fi0\qc\par}}}";
        var document = Load(rtf);
        const double expectedFontSize = 18;
        const byte royalBlueRed = 65;
        const byte royalBlueGreen = 105;
        const byte royalBlueBlue = 225;
        var paragraph = (Paragraph)document.Blocks[0];
        var runs = GetRuns(paragraph);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("Plain café 😀 bold plus italic underline\r\n");
        await Assert.That(runs[0].FontFamily.Source).IsEqualTo("Arial");
        await Assert.That(runs[0].FontSize).IsEqualTo(expectedFontSize);
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
        var underline = runs[^1];
        await Assert.That(((SolidColorBrush)underline.Foreground).Color).IsEqualTo(Color.FromRgb(royalBlueRed, royalBlueGreen, royalBlueBlue));
        await Assert.That(((SolidColorBrush)underline.Background!).Color).IsEqualTo(Color.FromRgb(byte.MaxValue, byte.MaxValue, 0));
    }

    /// <summary>Verifies scoped formatting, Unicode fallback, escapes, and CP1252.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadsNestedFormattingAndUnicode()
    {
        var document = Load(@"{\rtf1\ansi\ansicpg1252\uc1{\fonttbl{\f0 Arial;}}{\colortbl;\red255\green0\blue0;}\qc\f0 A{\b\cf1 B}C\'80\u233?\{\}\\\par}");
        var paragraph = (Paragraph)document.Blocks[0];
        var runs = GetRuns(paragraph);
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("ABC€é{}\\\r\n");
        await Assert.That(runs[1].FontWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(((SolidColorBrush)runs[1].Foreground).Color).IsEqualTo(Colors.Red);
        await Assert.That(runs[2].FontWeight).IsEqualTo(FontWeights.Normal);
        await Assert.That(paragraph.TextAlignment).IsEqualTo(TextAlignment.Center);
    }

    /// <summary>Verifies active navigation is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsActiveHyperlink()
    {
        await Assert.That(static () => Load("""{\rtf1{\field{\*\fldinst HYPERLINK "javascript:alert(1)"}{\fldrslt bad}}}""")).Throws<FormatException>();
    }

    /// <summary>Verifies deeply nested groups fail before recursive traversal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsExcessiveNesting()
    {
        const int excessiveDepth = 130;
        var text = @"{\rtf1 " + new string ('{', excessiveDepth) + "text" + new string ('}', excessiveDepth) + "}";
        await Assert.That(() => Load(text)).Throws<FormatException>();
    }

    /// <summary>Verifies small control words cannot bypass the allocation limit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsExcessiveTokens()
    {
        const int maximumTokens = 2_000_000;
        var text = new StringBuilder(@"{\rtf1 ");
        for (var index = 0; index < maximumTokens; index++)
        {
            _ = text.Append(@"\b ");
        }

        _ = text.Append('}');
        await Assert.That(() => Load(text.ToString())).Throws<FormatException>();
    }

    /// <summary>Verifies malformed control payloads are rejected atomically.</summary>
    /// <param name = "text">The malformed RTF input.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(@"{\rtf1\bin-1 x}")]
    [Arguments(@"{\rtf1\bin99 x}")]
    [Arguments(@"{\rtf1\'gg}")]
    [Arguments(@"{\rtf1\uc-1 x}")]
    [Arguments(@"{\rtf1\u999999 x}")]
    public async Task RejectsMalformedControl(string text)
    {
        await Assert.That(() => Load(text)).Throws<FormatException>();
    }

    /// <summary>Verifies unbalanced groups are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsUnclosedGroup()
    {
        await Assert.That(static () => Load(@"{\rtf1 broken")).Throws<FormatException>();
    }

    /// <summary>Verifies selected styled text does not acquire a paragraph separator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedRunRoundTripsWithoutAddingParagraphBreak()
    {
        const int selectionLength = 3;
        var source = new FlowDocument(new Paragraph(new Bold(new Run("abcdef"))));
        var start = DocumentTextPositions.AtTextOffset(source, 1);
        var selected = new TextRange(start, DocumentTextPositions.AtTextOffset(source, 1 + selectionLength));
        await using var stream = new MemoryStream();
        selected.Save(stream, DataFormats.Rtf);
        stream.Position = 0;
        var destination = new FlowDocument(new Paragraph(new Run("XY")));
        var caret = DocumentTextPositions.AtTextOffset(destination, 1);
        new TextRange(caret, caret).Load(stream, DataFormats.Rtf);
        await Assert.That(new TextRange(destination.ContentStart, destination.ContentEnd).Text).IsEqualTo("XbcdY\r\n");
    }

    /// <summary>Reads an actual WPF export with an embedded PNG and preserves its displayed size.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NativeWpfImageSurvivesRtfRoundTrip()
    {
        const double DisplaySize = 48;
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "RichDocuments", "native-full.Rtf");
        var document = new FlowDocument();
        await using var source = File.OpenRead(path);
        var range = new TextRange(document.ContentStart, document.ContentEnd);
        range.Load(source, DataFormats.Rtf);
        var image = FindImage(document);
        await Assert.That(image.Width).IsEqualTo(DisplaySize);
        await Assert.That(image.Height).IsEqualTo(DisplaySize);
        var bitmap = (System.Windows.Media.Imaging.BitmapSource)image.Source!;
        await Assert.That(bitmap.PixelWidth).IsGreaterThan(0);
        await Assert.That(bitmap.PixelHeight).IsGreaterThan(0);
        await using var serialized = new MemoryStream();
        range.Save(serialized, DataFormats.Rtf);
        serialized.Position = 0;
        var restored = new FlowDocument();
        new TextRange(restored.ContentStart, restored.ContentEnd).Load(serialized, DataFormats.Rtf);
        var restoredImage = FindImage(restored);
        var restoredBitmap = (System.Windows.Media.Imaging.BitmapSource)restoredImage.Source!;
        await Assert.That(restoredBitmap.GetEncodedBytes().AsSpan().SequenceEqual(bitmap.GetEncodedBytes())).IsTrue();
        await Assert.That(restoredImage.Width).IsEqualTo(DisplaySize);
        await Assert.That(restoredImage.Height).IsEqualTo(DisplaySize);
    }

    /// <summary>Finds the embedded image in the exported document.</summary>
    /// <param name="document">The loaded document.</param>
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

        throw new InvalidOperationException("The WPF export did not preserve its embedded image.");
    }

    /// <summary>Collects text runs in paragraph order.</summary>
    /// <param name = "paragraph">The decoded paragraph.</param>
    /// <returns>The text runs.</returns>
    private static List<Run> GetRuns(Paragraph paragraph)
    {
        var runs = new List<Run>();
        foreach (var inline in paragraph.Inlines)
        {
            if (inline is Run run)
            {
                runs.Add(run);
            }
        }

        return runs;
    }

    /// <summary>Loads ASCII grammar through the public contract.</summary>
    /// <param name = "text">The text to process.</param>
    /// <returns>The decoded flow fragment.</returns>
    private static FlowDocument Load(string text)
    {
        var document = new FlowDocument();
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(text));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Rtf);
        return document;
    }
}
