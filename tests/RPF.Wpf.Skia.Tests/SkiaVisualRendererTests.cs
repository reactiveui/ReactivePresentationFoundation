namespace RPF.Wpf.Skia.Tests;

public sealed class SkiaVisualRendererTests
{
    [Test]
    public async Task RenderRetainedRectangleUsesFillColor()
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(24, 32, 42)), null, new Rect(0, 0, 40, 40));
        }

        using var bitmap = new SKBitmap(40, 40);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(20, 20)).IsEqualTo(new SKColor(24, 32, 42));
    }

    [Test]
    public async Task RenderChildBoundsOffsetsDrawing()
    {
        var root = new System.Windows.Controls.Grid { Background = Brushes.Black };
        var child = new System.Windows.Controls.Border { Background = Brushes.Red, Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10) };
        root.Children.Add(child);
        root.Measure(new Size(60, 60));
        root.Arrange(new Rect(0, 0, 60, 60));
        using var bitmap = new SKBitmap(60, 60);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(root, canvas);
        await Assert.That(bitmap.GetPixel(15, 15)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(5, 5)).IsEqualTo(SKColors.Black);
    }

    [Test]
    public async Task HitTestChildBoundsReturnsChildAndRejectsOutside()
    {
        var root = new System.Windows.Controls.Grid();
        var child = new System.Windows.Controls.Button { Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10) };
        root.Children.Add(child);
        root.Measure(new Size(60, 60));
        root.Arrange(new Rect(0, 0, 60, 60));
        await Assert.That(VisualHitTester.HitTest(root, new Point(15, 15))).IsEqualTo(child);
        await Assert.That(VisualHitTester.HitTest(root, new Point(60, 60))).IsNull();
    }
}

