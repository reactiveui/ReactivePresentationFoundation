// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Tests retained drawing identity and transactional publication.</summary>
public sealed class DrawDrawingTests
{
    /// <summary>The recording rejected by drawing-tree conversion.</summary>
    private const double TextSize = 12;

    /// <summary>The original shape bounds.</summary>
    private static readonly Rect Original = new(2, 3, 8, 9);

    /// <summary>The replacement shape bounds.</summary>
    private static readonly Rect Replacement = new(4, 5, 12, 13);

    /// <summary>Checks null recording and closed-context validation ordering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullIsNoOpButClosedContextStillThrows()
    {
        DrawingRecorder context = new();
        context.DrawDrawing(null);
        await Assert.That(context.Commands.Count).IsEqualTo(0);
        context.Close();
        await Assert.That(() => context.DrawDrawing(null)).Throws<ObjectDisposedException>();
    }

    /// <summary>Checks recording preserves resource identity and follows nested geometry changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsIdentityAndRefreshesMutableBounds()
    {
        RectangleGeometry geometry = new(Original);
        GeometryDrawing drawing = new(Brushes.Red, null, geometry);
        DrawingGroup group = new();
        using (var recording = group.Open())
        {
            recording.DrawDrawing(drawing);
        }

        await Assert.That(ReferenceEquals(group.Children[0], drawing)).IsTrue();
        DrawingVisual visual = new();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(group);
        }

        await Assert.That(visual.ContentBounds).IsEqualTo(geometry.Rect);
        await Assert.That(ReferenceEquals(visual.Drawing!.Children[0], group)).IsTrue();
        geometry.Rect = Replacement;
        await Assert.That(visual.ContentBounds).IsEqualTo(geometry.Rect);
    }

    /// <summary>Checks invalid publication leaves prior content and recording ownership usable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CyclicPublicationRollsBackAndFailedGroupRecordingReopens()
    {
        DrawingVisual visual = new();
        using (var initial = visual.RenderOpen())
        {
            initial.DrawRectangle(Brushes.Red, null, Original);
        }

        var previous = visual.ContentBounds;
        DrawingGroup cycle = new();
        cycle.Children.Add(cycle);
        var rejected = visual.RenderOpen();
        rejected.DrawDrawing(cycle);
        await Assert.That(rejected.Close).Throws<InvalidOperationException>();
        await Assert.That(visual.ContentBounds).IsEqualTo(previous);
        DrawingGroup group = new();
        var invalid = group.Open();
        invalid.DrawText("unsupported", Brushes.Black, TextSize, new());
        await Assert.That(invalid.Close).Throws<NotSupportedException>();
        using var reopened = group.Open();
        reopened.DrawDrawing(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(previous)));
    }
}
