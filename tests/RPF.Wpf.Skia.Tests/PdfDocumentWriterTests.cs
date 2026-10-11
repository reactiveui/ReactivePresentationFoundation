// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies visuals are written as the pages of a PDF document, which is what a printer that takes no XPS gets.</summary>
public sealed class PdfDocumentWriterTests
{
    /// <summary>The width of Letter media in device-independent units.</summary>
    private const double LetterWidth = 816;

    /// <summary>The height of Letter media in device-independent units.</summary>
    private const double LetterHeight = 1056;

    /// <summary>The width of a small page in device-independent units.</summary>
    private const double SmallWidth = 400;

    /// <summary>The height of a small page in device-independent units.</summary>
    private const double SmallHeight = 200;

    /// <summary>The width of the element that is drawn.</summary>
    private const double ElementWidth = 100;

    /// <summary>The height of the element that is drawn.</summary>
    private const double ElementHeight = 50;

    /// <summary>The mark a complete PDF document ends with.</summary>
    private const string EndOfFile = "%%EOF";

    /// <summary>Verifies each visual becomes a page of its own size in PDF units, and a page without a visual is empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualsBecomeThePagesOfAPdfDocument()
    {
        var border = new Controls.Border { Width = ElementWidth, Height = ElementHeight, Background = Brushes.Red };
        border.Measure(new(ElementWidth, ElementHeight));
        border.Arrange(new(0, 0, ElementWidth, ElementHeight));
        await using var output = new MemoryStream();
        var writer = new SkiaVisualDocumentWriterFactory().CreatePdf(output);
        try
        {
            writer.AddPage(border, new(LetterWidth, LetterHeight));
            writer.AddPage(null, new(SmallWidth, SmallHeight));

            // Closing completes the document; disposing alone would give it up.
            writer.Close();
        }
        finally
        {
            writer.Dispose();
        }

        var text = Encoding.Latin1.GetString(output.ToArray());

        await Assert.That(text).StartsWith("%PDF-");
        await Assert.That(text.TrimEnd()).EndsWith(EndOfFile);
        await Assert.That(Count(text, "/MediaBox [0 0 612 792]")).IsEqualTo(1);
        await Assert.That(Count(text, "/MediaBox [0 0 300 150]")).IsEqualTo(1);
        await Assert.That(output.CanWrite).IsTrue();
    }

    /// <summary>Verifies a writer that is disposed before it is closed leaves no complete document, and a closed writer takes no page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GivenUpDocumentIsNotCompleted()
    {
        await using var output = new MemoryStream();
        var writer = new SkiaVisualDocumentWriterFactory().CreatePdf(output);
        writer.AddPage(null, new(SmallWidth, SmallHeight));
        writer.Dispose();
        var text = Encoding.Latin1.GetString(output.ToArray());
        await using var closedOutput = new MemoryStream();
        using var closed = new SkiaVisualDocumentWriterFactory().CreatePdf(closedOutput);
        closed.Close();

        await Assert.That(text.Contains(EndOfFile, StringComparison.Ordinal)).IsFalse();
        await Assert.That(() => closed.AddPage(null, new(SmallWidth, SmallHeight))).Throws<ObjectDisposedException>();
        await Assert.That(static () => new SkiaVisualDocumentWriterFactory().CreatePdf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies an XPS writer is offered on Windows only, where the platform writes the document, and writes a package there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task XpsWriterIsOfferedWhereThePlatformWritesXps()
    {
        await using var output = new MemoryStream();
        var factory = new SkiaVisualDocumentWriterFactory();
        using var writer = factory.CreateXps(output);
        writer?.AddPage(null, new(SmallWidth, SmallHeight));
        writer?.Close();
        var bytes = output.ToArray();
        var isPackage = bytes is [(byte)'P', (byte)'K', ..];

        await Assert.That(writer is not null).IsEqualTo(OperatingSystem.IsWindows());
        await Assert.That(isPackage).IsEqualTo(OperatingSystem.IsWindows());
        await Assert.That(() => factory.CreateXps(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Counts how often a text occurs in another.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="value">The text to count.</param>
    /// <returns>The number of occurrences.</returns>
    private static int Count(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
