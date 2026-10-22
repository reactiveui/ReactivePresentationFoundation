using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using RPF.Wpf.Skia;
using SkiaSharp;

const int frames = 500;
PathGeometry geometry = new();
for (var row = 0; row < 8; row++)
{
    var y = row * 8 + 0.25;
    PathFigure figure = new() { StartPoint = new(1.25, y), IsFilled = false };
    figure.Segments.Add(new BezierSegment(new(15.5, y - 12.75), new(47.25, y + 12.5), new(62.75, y), true));
    geometry.Figures.Add(figure);
}

DrawingVisual visual = new();
using (var context = visual.RenderOpen())
{
    context.DrawGeometry(null, new Pen(Brushes.Blue, 1.25), geometry);
}

using SKBitmap bitmap = new(64, 64);
using SKCanvas canvas = new(bitmap);
SkiaVisualRenderer renderer = new();
for (var warmup = 0; warmup < 50; warmup++)
{
    renderer.Render(visual, canvas);
}

GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();
var before = GC.GetAllocatedBytesForCurrentThread();
var watch = Stopwatch.StartNew();
for (var frame = 0; frame < frames; frame++)
{
    canvas.Clear(SKColors.White);
    renderer.Render(visual, canvas);
}

watch.Stop();
var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
var nativeCurves = typeof(SkiaVisualRenderer).GetMethod("GetRenderingPathGeometry", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic) is not null;
Console.WriteLine(JsonSerializer.Serialize(new { frames, nativeCurves, elapsedMilliseconds = watch.Elapsed.TotalMilliseconds, allocatedBytes = allocated, bytesPerFrame = allocated / frames, runtime = Environment.Version.ToString(), scope = "Linux CPU Skia rendering; eight open cubic contours; managed current-thread allocation only; not WPF performance comparison" }, new JsonSerializerOptions { WriteIndented = true }));
