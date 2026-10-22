// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Reuses the real asynchronous media provider and independently counted pixel leases.</summary>
public sealed partial class MediaVideoRenderingTests
{
    /// <summary>The number of independently painted cache snapshots.</summary>
    private const int BitmapCacheSnapshotPaints = 2;

    /// <summary>Direct and nested video cache snapshots preserve straight alpha and return every paint lease.</summary>
    /// <param name="nested">Whether video traverses a drawing image.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void BitmapCacheBrushVideoFramesPreserveAlphaAndReleaseLeases(bool nested)
    {
        var provider = new FixtureProvider();
        using var scope = new ProviderScope(provider);
        var player = new MediaPlayer();
        try
        {
            var session = OpenPlayer(player, provider);
            PublishFrame(session);
            var source = new DrawingVisual();
            using (var context = source.RenderOpen())
            {
                Rect rectangle = new(0, 0, FrameExtent, FrameExtent);
                if (nested)
                {
                    context.DrawImage(new DrawingImage(new VideoDrawing { Player = player, Rect = rectangle }), rectangle);
                }
                else
                {
                    context.DrawVideo(player, rectangle);
                }
            }

            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(new BitmapCacheBrush(source), null, new(0, 0, FrameExtent, FrameExtent));
            }

            var pixels = session.Pixels;
            var created = pixels.CreatedLeases;
            var disposed = pixels.DisposedLeases;
            using var bitmap = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(bitmap, 0, LastFramePixel);
            Check(pixels.CreatedLeases == created + 1, "A tile paint must acquire an independent video lease.");
            Check(pixels.DisposedLeases == disposed + 1, "A tile paint must return its video lease before returning.");
            using var secondPaint = Render(visual, FrameExtent, FrameExtent);
            CheckQuadrants(secondPaint, 0, LastFramePixel);
            Check(pixels.CreatedLeases == created + BitmapCacheSnapshotPaints, "Every cache snapshot must acquire a fresh video lease.");
            Check(pixels.DisposedLeases == disposed + BitmapCacheSnapshotPaints, "Every cache snapshot must return its video lease before returning.");
            ClosePlayer(player, provider);
            Check(pixels.Freed, "Closing tiled video must release its native allocation.");
            using var cleared = Render(visual, FrameExtent, FrameExtent);
            CheckWhiteRaster(cleared);
        }
        finally
        {
            ClosePlayer(player, provider);
        }
    }
}
