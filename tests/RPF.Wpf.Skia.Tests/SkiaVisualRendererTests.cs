namespace RPF.Wpf.Skia.Tests;

[NotInParallel]
public sealed class SkiaVisualRendererTests
{
    [Test]
    public async Task RenderRetainedWpfRectangleProducesSkiaPixels()
    {
        AppContext.SetSwitch("ReactiveWpf.UsePortableDispatcher", true);
        PortableWpfRuntime.SelectMediaBackend(PortableWpfMediaBackend.Portable);
        using IDisposable geometry = PortableWpfServiceRegistry.RegisterGeometryOperations(new SkiaGeometryOperations());
        DrawingVisual visual = new();
        using (DrawingContext context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new Rect(2, 3, 6, 7));
        }

        using SKBitmap bitmap = new(16, 16);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);

        await Assert.That(bitmap.GetPixel(5, 5)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(0, 0).Alpha).IsEqualTo((byte)0);
    }

    [Test]
    public async Task RenderChildVisualOffsetArrangesRetainedPixels()
    {
        AppContext.SetSwitch("ReactiveWpf.UsePortableDispatcher", true);
        PortableWpfRuntime.SelectMediaBackend(PortableWpfMediaBackend.Portable);
        using IDisposable geometry = PortableWpfServiceRegistry.RegisterGeometryOperations(new SkiaGeometryOperations());
        ContainerVisual parent = new();
        DrawingVisual child = new() { Offset = new Vector(10, 4) };
        parent.Children.Add(child);
        using (DrawingContext context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Blue, null, new Rect(0, 0, 4, 4));
        }

        using SKBitmap bitmap = new(20, 12);
        using SKCanvas canvas = new(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(parent, canvas);

        await Assert.That(bitmap.GetPixel(11, 5)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(1, 1).Alpha).IsEqualTo((byte)0);
    }
}
