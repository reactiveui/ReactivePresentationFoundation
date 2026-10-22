// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks effective arc size coercion without replacing the retained local value.</summary>
public sealed class ArcSizeCoercionTests
{
    /// <summary>A nonempty ellipse size.</summary>
    private static readonly Size NormalSize = new(4, 7);

    /// <summary>The constructor and setter both coerce an empty size while retaining its base value.</summary>
    /// <param name="constructor">Whether to supply the empty size through the constructor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptySizeCoercesToZeroAndRetainsLocalValue(bool constructor)
    {
        ArcSegment arc = constructor
            ? new(default, Size.Empty, 0, false, SweepDirection.Clockwise, true)
            : new() { Size = Size.Empty };
        await Assert.That(arc.Size).IsEqualTo(default(Size));
        await Assert.That((Size)arc.GetValue(ArcSegment.SizeProperty)!).IsEqualTo(default(Size));
        await Assert.That((Size)arc.ReadLocalValue(ArcSegment.SizeProperty)).IsEqualTo(Size.Empty);
    }

    /// <summary>The constructor and setter leave nonempty dimensions unchanged.</summary>
    /// <param name="constructor">Whether to supply dimensions through the constructor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonemptySizeIsUnchanged(bool constructor)
    {
        ArcSegment arc = constructor
            ? new(default, NormalSize, 0, false, SweepDirection.Clockwise, true)
            : new() { Size = NormalSize };
        await Assert.That(arc.Size).IsEqualTo(NormalSize);
        await Assert.That((Size)arc.ReadLocalValue(ArcSegment.SizeProperty)).IsEqualTo(NormalSize);
    }

    /// <summary>Clearing a coerced local size restores the normal zero default and unset local layer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingSizeRestoresDefaultAndUnsetLocalLayer()
    {
        ArcSegment arc = new() { Size = Size.Empty };
        arc.ClearValue(ArcSegment.SizeProperty);
        await Assert.That(arc.Size).IsEqualTo(default(Size));
        await Assert.That(arc.ReadLocalValue(ArcSegment.SizeProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Replacing a coerced base value republishes the nonempty dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacingCoercedSizeRepublishesDimensions()
    {
        ArcSegment arc = new() { Size = Size.Empty };
        arc.Size = NormalSize;
        await Assert.That(arc.Size).IsEqualTo(NormalSize);
        await Assert.That((Size)arc.ReadLocalValue(ArcSegment.SizeProperty)).IsEqualTo(NormalSize);
    }
}
