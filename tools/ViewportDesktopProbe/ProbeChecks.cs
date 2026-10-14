// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace ViewportDesktopProbe;

/// <summary>Checks independently observable pixels, geometry and composed desktop images.</summary>
internal static class ProbeChecks
{
    /// <summary>Rejects an unmet runtime observation.</summary>
    /// <param name="condition">The actual observation.</param>
    /// <param name="message">The failure explanation.</param>
    internal static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Reads a premultiplied BGRA pixel from genuine independently leased native memory.</summary>
    /// <param name="frame">The retained native frame.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="expected">The expected opaque or transparent color.</param>
    /// <returns>Whether all four observed bytes match.</returns>
    internal static bool PixelMatches(IViewportFrameLease frame, int x, int y, Color expected)
    {
        var offset = checked((y * frame.RowBytes) + (x * ProbeScene.PixelBytes));
        var address = frame.PixelAddress;
        return Marshal.ReadByte(address, offset) == expected.B
            && Marshal.ReadByte(address, offset + 1) == expected.G
            && Marshal.ReadByte(address, offset + ProbeScene.RedOffset) == expected.R
            && Marshal.ReadByte(address, offset + ProbeScene.AlphaOffset) == expected.A;
    }

    /// <summary>Checks depth, the exposed farther surface and native transparent background.</summary>
    /// <param name="frame">The actual baseline image.</param>
    internal static void Baseline(IViewportFrameLease frame)
    {
        Dimensions(frame);
        Require(PixelMatches(frame, ProbeScene.Center, ProbeScene.Center, new(byte.MaxValue, byte.MaxValue, 0, 0)), "Near red quad did not win native depth.");
        Require(PixelMatches(frame, ProbeScene.FarSampleX, ProbeScene.Center, new(byte.MaxValue, 0, byte.MaxValue, 0)), "Exposed far green quad is missing.");
        Require(PixelMatches(frame, 0, 0, default), "Native viewport corner is not transparent.");
    }

    /// <summary>Checks camera movement against two independent native pixel locations.</summary>
    /// <param name="frame">The actual camera-shift image.</param>
    internal static void Moved(IViewportFrameLease frame)
    {
        Dimensions(frame);
        Require(PixelMatches(frame, ProbeScene.Center, ProbeScene.Center, default), "Camera shift did not clear native center.");
        Require(PixelMatches(frame, ProbeScene.MovedSampleX, ProbeScene.Center, new(byte.MaxValue, byte.MaxValue, 0, 0)), "Camera shift did not move near geometry left.");
    }

    /// <summary>Checks both camera-projected control picking and an independent managed world ray.</summary>
    /// <param name="scene">The displayed control and models.</param>
    internal static void Picking(ProbeScene scene)
    {
        RayMeshGeometry3DHitTestResult? projected = null;
        VisualTreeHelper.HitTest(
            scene.Control,
            null,
            result =>
            {
                if (result is RayMeshGeometry3DHitTestResult mesh)
                {
                    projected = mesh;
                    return HitTestResultBehavior.Stop;
                }

                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new(ProbeScene.Center, ProbeScene.Center)));
        Require(ReferenceEquals(projected?.ModelHit, scene.NearModel), "Displayed control's projected CPU pick did not hit its nearer model.");
        RayMeshGeometry3DHitTestResult? world = null;
        VisualTreeHelper.HitTest(
            scene.ModelVisual,
            null,
            result =>
            {
                world = result as RayMeshGeometry3DHitTestResult;
                return HitTestResultBehavior.Stop;
            },
            new RayHitTestParameters(new(0, 0, ProbeScene.CameraDistance), new(0, 0, -1)));
        Require(ReferenceEquals(world?.ModelHit, scene.NearModel), "Independent world ray did not hit its nearer model.");
        Require(world is not null && Math.Abs(world.DistanceToRayOrigin - ProbeScene.CameraDistance) < ProbeScene.SpatialTolerance, "Independent world-ray distance differs from two world units.");
    }

    /// <summary>Encodes the actual displayed tree through the same public Skia renderer used by the native host.</summary>
    /// <param name="renderer">The renderer retained for the full window lifetime.</param>
    /// <param name="scene">The real window tree.</param>
    /// <param name="path">The PNG output path.</param>
    /// <param name="moved">Whether camera movement has completed.</param>
    internal static void Capture(SkiaVisualRenderer renderer, ProbeScene scene, string path, bool moved)
    {
        scene.Window.UpdateLayout();
        Require(
            Math.Abs(scene.Window.ActualWidth - ProbeScene.ClientSize) < ProbeScene.SpatialTolerance
                && Math.Abs(scene.Window.ActualHeight - ProbeScene.ClientSize) < ProbeScene.SpatialTolerance,
            "Actual desktop client is not 320 by 320 logical units.");
        using var bitmap = new SKBitmap(ProbeScene.ClientSize, ProbeScene.ClientSize, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        renderer.Render(scene.Window, canvas);
        canvas.Flush();
        var bounds = scene.Control.Bounds;
        Require(
            Math.Abs(bounds.Width - ProbeScene.TargetSize) < ProbeScene.SpatialTolerance
                && Math.Abs(bounds.Height - ProbeScene.TargetSize) < ProbeScene.SpatialTolerance,
            "Displayed control has unexpected dimensions.");
        var left = checked((int)bounds.X);
        var top = checked((int)bounds.Y);
        var red = new SKColor(byte.MaxValue, 0, 0, byte.MaxValue);
        var background = new SKColor(ProbeScene.Background.R, ProbeScene.Background.G, ProbeScene.Background.B, byte.MaxValue);
        Require(bitmap.GetPixel(0, 0) == background, "Actual tree PNG did not paint its desktop background.");
        Require(bitmap.GetPixel(left + ProbeScene.Center, top + ProbeScene.Center) == (moved ? background : red), "Actual tree PNG center differs from expected viewport composition.");
        Require(bitmap.GetPixel(left + (moved ? ProbeScene.MovedSampleX : ProbeScene.Center), top + ProbeScene.Center) == red, "Actual tree PNG omitted near native pixels.");
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, ProbeScene.PngQuality);
        using var output = File.Create(path);
        data.SaveTo(output);
    }

    /// <summary>Checks that an actual image lease has a complete bounded native target.</summary>
    /// <param name="frame">The actual image lease.</param>
    private static void Dimensions(IViewportFrameLease frame)
    {
        Require(frame.PixelWidth == ProbeScene.TargetSize && frame.PixelHeight == ProbeScene.TargetSize, "Native target is not 64 by 64.");
        Require(
            frame.RowBytes >= checked(frame.PixelWidth * ProbeScene.PixelBytes) && frame.ByteLength >= checked((long)frame.RowBytes * frame.PixelHeight),
            "Native image does not cover every expected pixel.");
    }
}
