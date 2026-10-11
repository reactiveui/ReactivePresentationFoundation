namespace RPF.Wpf.Skia.Tests;

[NotInParallel]
[TUnit.Core.Executors.TestExecutor<PortableWpfExecutor>]
public sealed class SkiaTextFormattingTests
{
    /// <summary>Verifies that the actual source TextBlock formats and draws visible text through the portable provider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextBlockMeasureAndRenderProducesTextPixels()
    {
        AppContext.SetSwitch("ReactiveWpf.UsePortableDispatcher", true);
        PortableWpfRuntime.SelectMediaBackend(PortableWpfMediaBackend.Portable);
        using IDisposable geometry = PortableWpfServiceRegistry.RegisterGeometryOperations(new SkiaGeometryOperations());
        using IDisposable text = PortableWpfServiceRegistry.RegisterTextFormatting(new SkiaTextFormatting());
        System.Windows.Controls.TextBlock block = new() { Text = "Portable WPF", FontSize = 24, Foreground = Brushes.Black };
        block.Measure(new Size(300, 60));
        block.Arrange(new Rect(0, 0, 300, 60));
        await Assert.That(block.DesiredSize.Width).IsGreaterThan(50);
        using SKBitmap bitmap = new(300, 60);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(block, canvas);
        int ink = 0;
        int lastInkRow = 0;
        for (int y = 0; y < bitmap.Height; y++)
            for (int x = 0; x < bitmap.Width; x++)
                if (bitmap.GetPixel(x, y).Alpha > 0)
                {
                    ink++;
                    lastInkRow = y;
                }
        await Assert.That(ink).IsGreaterThan(100);
        await Assert.That(lastInkRow).IsLessThan((int)Math.Ceiling(block.DesiredSize.Height));
    }

    /// <summary>Verifies that complex Unicode input is explicitly rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormatUnicodeThrowsUnsupported()
    {
        PortableTextFont font = new(ReadOnlyMemory<byte>.Empty, 0, 1000);
        PortableTextParagraphRequest request = new("\u0639".AsMemory(), font, 12, 16, 200, false, PortableTextAlignment.Left);
        await Assert.That(() => new SkiaTextFormatting().Format(request)).Throws<NotSupportedException>();
    }

    /// <summary>Verifies source caret positions, hard breaks, wrapping and selection against the shaped glyph layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormatRetainsSourceCaretsAndSelection()
    {
        PortableWpfRuntime.SelectMediaBackend(PortableWpfMediaBackend.Portable);
        Typeface face = new("Arial");
        await Assert.That(face.TryGetGlyphTypeface(out GlyphTypeface physical)).IsTrue();
        using Stream stream = physical.GetFontStream();
        using MemoryStream bytes = new();
        await stream.CopyToAsync(bytes);
        PortableTextFont font = new(bytes.ToArray(), 0, 1000);
        PortableTextParagraphRequest request = new("ABC\r\nDEF".AsMemory(), font, 24, 30, 0, false, PortableTextAlignment.Left);
        IPortableTextParagraph paragraph = new SkiaTextFormatting().Format(request);
        await Assert.That(paragraph.Lines.Length).IsEqualTo(2);
        await Assert.That(paragraph.Lines.Span[1].InputStart).IsEqualTo(5);
        float distance = paragraph.GetCaretDistance(0, new(1, false));
        await Assert.That(paragraph.HitTest(0, distance + 0.01f).Position).IsEqualTo(1);
        await Assert.That(paragraph.GetNextLogicalCaret(0, 1, false)).IsEqualTo(2);
        await Assert.That(paragraph.GetNextLogicalCaret(0, 1, true)).IsEqualTo(0);
        PortableRect[] selection = new PortableRect[1];
        await Assert.That(paragraph.GetSelection(0, 0, 2, selection)).IsEqualTo(1);
        await Assert.That(selection[0].Width).IsGreaterThan(0);
        IPortableTextParagraph wrapped = new SkiaTextFormatting().Format(request with { MaximumWidth = 20 });
        await Assert.That(wrapped.Lines.Length).IsGreaterThan(2);
        await Assert.That(paragraph.IntrinsicWidths!.Value.Maximum).IsGreaterThan(20);
    }
}
