// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the independent coordinate space used to size relative masks.</summary>
public sealed class DrawingMaskRangeBoundsTests
{
    /// <summary>The unrelated enclosing translation.</summary>
    private const int OuterOffset = 100;

    /// <summary>The enclosed translation.</summary>
    private const int InnerOffset = 4;

    /// <summary>The enclosed rectangle extent.</summary>
    private const int Extent = 16;

    /// <summary>The first command inside the mask.</summary>
    private const int ContentStart = 3;

    /// <summary>The enclosed transform, rectangle and pop.</summary>
    private const int ContentCount = 3;

    /// <summary>Range measurement inherits inner state and excludes enclosing transform and clip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MeasuresOnlyEnclosedStateAndReadsLiveTransform()
    {
        TranslateTransform transform = new(InnerOffset, 0);
        using DrawingRecorder context = new();
        context.PushTransform(new TranslateTransform(OuterOffset, 0));
        context.PushClip(new RectangleGeometry(new Rect(0, 0, 1, 1)));
        context.PushOpacityMask(Brushes.Black);
        context.PushTransform(transform);
        context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        context.Pop();
        context.Close();
        var initial = DrawingCommandBounds.Measure(context.Commands, ContentStart, ContentCount);
        transform.X = Extent;
        var changed = DrawingCommandBounds.Measure(context.Commands, ContentStart, ContentCount);
        Rect expectedInitial = new(InnerOffset, 0, Extent, Extent);
        Rect expectedChanged = new(Extent, 0, Extent, Extent);
        await Assert.That(initial).IsEqualTo(expectedInitial);
        await Assert.That(changed).IsEqualTo(expectedChanged);
        await Assert.That(DrawingCommandBounds.Measure(context.Commands, 0, 0)).IsEqualTo(Rect.Empty);
    }
}
