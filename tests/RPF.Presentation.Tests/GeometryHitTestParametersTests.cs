// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks geometry-region snapshot ownership and the canonical parameter contract.</summary>
public sealed class GeometryHitTestParametersTests
{
    /// <summary>The local start point.</summary>
    private static readonly Point Start = new(2, 3);

    /// <summary>The local endpoint.</summary>
    private static readonly Point End = new(7, 11);

    /// <summary>The replacement start point.</summary>
    private static readonly Point Replacement = new(13, 17);

    /// <summary>The geometry transformation.</summary>
    private static readonly Matrix SourceMatrix = new(2, 0, 0, 3, 5, 7);

    /// <summary>Null geometry is rejected with the canonical argument name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsNullGeometry()
    {
        ArgumentNullException? exception = null;
        try
        {
            _ = new GeometryHitTestParameters(null!);
        }
        catch (ArgumentNullException caught)
        {
            exception = caught;
        }

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.ParamName).IsEqualTo("geometry");
    }

    /// <summary>Source changes cannot alter the independent frozen path snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SnapshotsPathAndCachesFrozenGeometry()
    {
        PathGeometry source = new([new PathFigure(Start, [new LineSegment(End, true)], false)]);
        source.Transform = new TranslateTransform(SourceMatrix.OffsetX, SourceMatrix.OffsetY);
        GeometryHitTestParameters parameters = new(source);
        PathGeometry snapshot = (PathGeometry)parameters.HitGeometry;
        Geometry second = parameters.HitGeometry;
        await Assert.That(snapshot.IsFrozen).IsTrue();
        await Assert.That(source.IsFrozen).IsFalse();
        await Assert.That(ReferenceEquals(snapshot, source)).IsFalse();
        await Assert.That(second).IsSameReferenceAs(snapshot);
        await Assert.That(snapshot.Transform).IsTypeOf<MatrixTransform>();
        source.Figures[0].StartPoint = Replacement;
        ((TranslateTransform)source.Transform!).X = 0;
        await Assert.That(snapshot.Figures[0].StartPoint).IsEqualTo(Start);
        await Assert.That(snapshot.Transform!.Value.OffsetX).IsEqualTo(SourceMatrix.OffsetX);
    }

    /// <summary>The line region retains local coordinates and a normalized affine transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesLineStructureAndTransform()
    {
        LineGeometry source = new(Start, End, new MatrixTransform(SourceMatrix));
        GeometryHitTestParameters parameters = new(source);
        PathGeometry snapshot = (PathGeometry)parameters.HitGeometry;
        await Assert.That(snapshot.Figures[0].StartPoint).IsEqualTo(Start);
        await Assert.That(((LineSegment)snapshot.Figures[0].Segments[0]).Point).IsEqualTo(End);
        await Assert.That(snapshot.Transform!.Value).IsEqualTo(SourceMatrix);
    }

    /// <summary>Stream snapshots preserve cubic commands and remain independent of clearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesStreamCurvesWithoutRetainingSourceStorage()
    {
        StreamGeometry source = new();
        using (StreamGeometryContext context = source.Open())
        {
            context.BeginFigure(Start, true, false);
            context.BezierTo(Start, End, Replacement, true, false);
        }

        GeometryHitTestParameters parameters = new(source);
        PathGeometry snapshot = (PathGeometry)parameters.HitGeometry;
        source.Clear();
        await Assert.That(source.IsEmpty()).IsTrue();
        await Assert.That(snapshot.Figures[0].Segments[0]).IsTypeOf<BezierSegment>();
        await Assert.That(((BezierSegment)snapshot.Figures[0].Segments[0]).Point3).IsEqualTo(Replacement);
    }

    /// <summary>A published frozen snapshot can be read on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenSnapshotSupportsCrossThreadReads()
    {
        GeometryHitTestParameters parameters = new(new LineGeometry(Start, End));
        Geometry snapshot = parameters.HitGeometry;
        Rect expected = snapshot.Bounds;
        Rect actual = await Task.Run(() => parameters.HitGeometry.Bounds);
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>The public class remains open with the canonical base and getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesPublicTypeAndConstructorContract()
    {
        Type type = typeof(GeometryHitTestParameters);
        ConstructorInfo constructor = type.GetConstructor([typeof(Geometry)])!;
        PropertyInfo property = type.GetProperty(nameof(GeometryHitTestParameters.HitGeometry))!;
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(type.BaseType).IsEqualTo(typeof(HitTestParameters));
        await Assert.That(constructor.GetParameters()[0].Name).IsEqualTo("geometry");
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Geometry));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
    }
}
