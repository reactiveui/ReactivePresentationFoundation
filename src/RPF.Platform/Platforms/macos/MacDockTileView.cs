// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The content view of the dock tile: it draws the icon of the application, the overlay icon and the progress bar.</summary>
[Register("RpfDockTileView")]
internal sealed class MacDockTileView : NSView
{
    /// <summary>The opacity of the track behind the bar.</summary>
    private const double TrackOpacity = 0.6;

    /// <summary>The opacity of the stripes of an indeterminate bar.</summary>
    private const double StripeOpacity = 0.45;

    /// <summary>The corner radius of the track, relative to its height.</summary>
    private const double CornerRatio = 0.5;

    /// <summary>The width of a stripe, relative to the distance between two stripes.</summary>
    private const double StripeWidthRatio = 0.5;

    /// <summary>The moment the stripes started to move.</summary>
    private readonly long _started = Stopwatch.GetTimestamp();

    /// <summary>Initializes a new instance of the <see cref="MacDockTileView"/> class.</summary>
    /// <param name="frame">The frame of the view, which is the size of the dock tile.</param>
    internal MacDockTileView(CGRect frame)
        : base(frame)
    {
    }

    /// <summary>Gets or sets the progress bar.</summary>
    internal MacDockProgress Progress { get; set; } = MacDockProgress.Hidden;

    /// <summary>Gets or sets the image drawn over the icon, or null for none.</summary>
    internal NSImage? Overlay { get; set; }

    /// <inheritdoc />
    public override void DrawRect(CGRect dirtyRect)
    {
        var bounds = Bounds;
        var side = Math.Min(bounds.Width, bounds.Height);
        NSApplication.SharedApplication.ApplicationIconImage?.Draw(bounds);
        Overlay?.Draw(ToCg(MacDockGeometry.Overlay(side)));
        if (!Progress.Visible)
        {
            return;
        }

        DrawBar(MacDockGeometry.Track(side), Progress);
    }

    /// <summary>Converts a rectangle of the geometry rules.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The Core Graphics rectangle.</returns>
    private static CGRect ToCg(in MacDockRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    /// <summary>Gets the colour of a bar.</summary>
    /// <param name="color">The colour name.</param>
    /// <returns>The system colour.</returns>
    private static NSColor ColorOf(MacDockBarColor color) => color switch
    {
        MacDockBarColor.Paused => NSColor.SystemYellow,
        MacDockBarColor.Error => NSColor.SystemRed,
        _ => NSColor.SystemBlue,
    };

    /// <summary>Draws the track, then the filled part or the stripes.</summary>
    /// <param name="track">The track.</param>
    /// <param name="progress">The bar to draw.</param>
    private void DrawBar(in MacDockRect track, in MacDockProgress progress)
    {
        var radius = (nfloat)(track.Height * CornerRatio);
        var trackPath = NSBezierPath.FromRoundedRect(ToCg(track), radius, radius);
        NSColor.Black.ColorWithAlphaComponent((nfloat)TrackOpacity).SetFill();
        trackPath.Fill();

        var fill = MacDockGeometry.Fill(track, progress.Fraction);
        if (fill.Width <= 0)
        {
            return;
        }

        var fillPath = NSBezierPath.FromRoundedRect(ToCg(fill), radius, radius);
        ColorOf(progress.Color).SetFill();
        fillPath.Fill();
        if (!progress.Striped)
        {
            return;
        }

        DrawStripes(fillPath, fill);
    }

    /// <summary>Draws the moving stripes over a filled bar, clipped to it.</summary>
    /// <param name="clip">The outline of the bar.</param>
    /// <param name="track">The bar.</param>
    private void DrawStripes(NSBezierPath clip, in MacDockRect track)
    {
        if (NSGraphicsContext.CurrentContext is not { } context)
        {
            return;
        }

        var period = MacStripes.Period(track.Height);
        var phase = MacStripes.Phase(Stopwatch.GetElapsedTime(_started).TotalSeconds, period);
        var first = MacStripes.First(track, phase);
        var count = MacStripes.Count(track);
        var width = period * StripeWidthRatio;
        context.SaveGraphicsState();
        clip.AddClip();
        NSColor.White.ColorWithAlphaComponent((nfloat)StripeOpacity).SetFill();
        for (var i = 0; i < count; i++)
        {
            var left = first + (i * period);
            using var stripe = new NSBezierPath();
            stripe.MoveTo(new(left, track.Y));
            stripe.LineTo(new(left + width, track.Y));
            stripe.LineTo(new(left + width + track.Height, track.Top));
            stripe.LineTo(new(left + track.Height, track.Top));
            stripe.ClosePath();
            stripe.Fill();
        }

        context.RestoreGraphicsState();
    }
}
