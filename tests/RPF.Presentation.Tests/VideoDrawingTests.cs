// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies retained video destinations and managed player resource graphs.</summary>
public sealed class VideoDrawingTests
{
    /// <summary>The destination's horizontal origin.</summary>
    private const double Left = 1;

    /// <summary>The destination's vertical origin.</summary>
    private const double Top = 2;

    /// <summary>The destination width.</summary>
    private const double Width = 3;

    /// <summary>The destination height.</summary>
    private const double Height = 4;

    /// <summary>Verifies defaults, absent players, and live destination bounds without playback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsTrackDestinationWhenPlayerExists()
    {
        VideoDrawing drawing = new();
        await Assert.That(drawing.Player).IsNull();
        await Assert.That(drawing.Rect.IsEmpty).IsTrue();
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        Rect destination = new(Left, Top, Width, Height);
        drawing.Rect = destination;
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        drawing.Player = new();
        await Assert.That(drawing.Player!.HasVideo).IsFalse();
        await Assert.That(drawing.Bounds).IsEqualTo(destination);
        var moved = destination;
        moved.Offset(Left, Top);
        drawing.SetValue(VideoDrawing.RectProperty, moved);
        await Assert.That(drawing.Bounds).IsEqualTo(drawing.Rect);
        drawing.Rect = Rect.Empty;
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
        drawing.Rect = destination;
        drawing.Player = null;
        await Assert.That(drawing.Bounds.IsEmpty).IsTrue();
    }

    /// <summary>Verifies typed clones copy closed player settings and freeze the complete graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesAndFreezesClosedPlayerGraph()
    {
        MediaPlayer player = new() { IsMuted = true, ScrubbingEnabled = true };
        VideoDrawing drawing = new() { Player = player, Rect = new(Left, Top, Width, Height) };
        var clone = drawing.Clone();
        var current = drawing.CloneCurrentValue();
        await Assert.That(ReferenceEquals(player, clone.Player)).IsFalse();
        await Assert.That(ReferenceEquals(player, current.Player)).IsFalse();
        await Assert.That(clone.Player!.IsMuted).IsTrue();
        await Assert.That(current.Player!.ScrubbingEnabled).IsTrue();
        player.IsMuted = false;
        await Assert.That(clone.Player!.IsMuted).IsTrue();
        await Assert.That(clone.Rect).IsEqualTo(drawing.Rect);
        drawing.Freeze();
        await Assert.That(drawing.IsFrozen).IsTrue();
        await Assert.That(player.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(clone.Player!.IsFrozen).IsFalse();
        await Assert.That(() => drawing.Rect = Rect.Empty).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies drawing context recording retains the player and destination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextRecordingRetainsVideoIdentity()
    {
        MediaPlayer player = new();
        Rect destination = new(Left, Top, Width, Height);
        DrawingGroup group = new();
        using (var context = group.Open())
        {
            context.DrawVideo(player, destination);
        }

        var video = (VideoDrawing)group.Children[0];
        await Assert.That(ReferenceEquals(video.Player, player)).IsTrue();
        await Assert.That(video.Rect).IsEqualTo(destination);
        await Assert.That(group.Bounds).IsEqualTo(destination);
    }
}
