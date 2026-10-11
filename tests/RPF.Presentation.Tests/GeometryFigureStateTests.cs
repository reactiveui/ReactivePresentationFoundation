// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks figure assembly's dependency property and Freezable state.</summary>
public sealed class GeometryFigureStateTests
{
    /// <summary>An empty group conversion leaves the path's figure and transform defaults unset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyGroupRetainsUnsetDefaults()
    {
        PathGeometry result = PathGeometry.CreateFromGeometry(new GeometryGroup());
        await Assert.That(result.ReadLocalValue(Geometry.TransformProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(result.ReadLocalValue(PathGeometry.FiguresProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Appending one figure publishes its collection change without a duplicate path notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppendingPublishesOneChangePerFigure()
    {
        PathGeometry destination = new() { Figures = new() };
        var changes = 0;
        destination.Changed += (_, _) => changes++;
        destination.AddGeometry(new LineGeometry(default, new(1, 1)));
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Direct path conversion still clones identity figures while append shares them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectConversionClonesIdentityFigure()
    {
        PathFigure figure = new(default, [new LineSegment(new(1, 1), true)], false);
        PathGeometry source = new([figure]);
        PathGeometry result = PathGeometry.CreateFromGeometry(source);
        await Assert.That(result.Figures[0]).IsNotSameReferenceAs(figure);
        await Assert.That(result.Figures[0].Segments[0]).IsNotSameReferenceAs(figure.Segments[0]);
    }

    /// <summary>Each stream conversion creates mutable figures independent of the retained stream.</summary>
    /// <param name="frozen">Whether the source stream is frozen.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IdentityStreamConversionsDoNotShareFigures(bool frozen)
    {
        StreamGeometry stream = new();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, true, false);
            context.LineTo(new(1, 1), true, false);
        }

        if (frozen)
        {
            stream.Freeze();
        }

        PathGeometry first = new();
        PathGeometry second = new();
        first.AddGeometry(stream);
        second.AddGeometry(stream);
        await Assert.That(first.Figures[0]).IsNotSameReferenceAs(second.Figures[0]);
        await Assert.That(first.Figures[0].IsFrozen).IsFalse();
        ((LineSegment)first.Figures[0].Segments[0]).Point = default;
        await Assert.That(((LineSegment)second.Figures[0].Segments[0]).Point).IsEqualTo(new(1, 1));
        await Assert.That(stream.Bounds).IsEqualTo(new(0, 0, 1, 1));
    }
}
