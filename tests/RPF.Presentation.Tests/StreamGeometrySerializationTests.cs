// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the bounded StreamGeometry scalar serialization policy.</summary>
public sealed class StreamGeometrySerializationTests
{
    /// <summary>The second control-point coordinate.</summary>
    private const double Second = 2;

    /// <summary>The first cubic endpoint coordinate.</summary>
    private const double Third = 3;

    /// <summary>The second cubic's first control-point coordinate.</summary>
    private const double Fourth = 4;

    /// <summary>The second cubic's second control-point coordinate.</summary>
    private const double Fifth = 5;

    /// <summary>The second cubic endpoint coordinate.</summary>
    private const double Sixth = 6;

    /// <summary>Smooth line segments permit converter capability checks and conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SmoothLineSerializes()
    {
        var stream = CreateStream(static context => context.LineTo(new(1, 1), true, true));
        await AssertSerializable(stream);
    }

    /// <summary>Smooth arc segments retain their arc command during conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SmoothArcSerializes()
    {
        var stream = CreateStream(static context => context.ArcTo(new(Second, Second), new(1, 1), 0, false, SweepDirection.Clockwise, true, true));
        await AssertSerializable(stream);
        var text = (string)new GeometryConverter().ConvertTo(null, CultureInfo.InvariantCulture, stream, typeof(string))!;
        await Assert.That(text.Contains('A')).IsTrue();
    }

    /// <summary>Adjacent smooth cubics serialize after coalescing into a poly segment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoalescedSmoothCubicsSerialize()
    {
        var stream = CreateStream(static context =>
        {
            context.BezierTo(new(1, 1), new(Second, Second), new(Third, Third), true, true);
            context.BezierTo(new(Fourth, Fourth), new(Fifth, Fifth), new(Sixth, Sixth), true, true);
        });
        var figure = PathGeometry.CreateFromGeometry(stream).Figures[0];
        await Assert.That(figure.Segments.Count).IsEqualTo(1);
        await Assert.That(figure.Segments[0]).IsTypeOf<PolyBezierSegment>();
        await Assert.That(figure.Segments[0].IsSmoothJoin).IsTrue();
        await AssertSerializable(stream);
    }

    /// <summary>Unfilled figures and unstroked segments still reject scalar conversion.</summary>
    /// <param name="filled">Whether the figure is filled.</param>
    /// <param name="stroked">Whether its smooth segment is stroked.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task HollowsAndGapsRejectSerialization(bool filled, bool stroked)
    {
        var stream = CreateStream(context => context.LineTo(new(1, 1), stroked, true), filled);
        await AssertRejected(stream);
    }

    /// <summary>A nonidentity transform still rejects smooth stream serialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonidentityTransformRejectsSerialization()
    {
        var stream = CreateStream(static context => context.LineTo(new(1, 1), true, true));
        stream.Transform = new TranslateTransform(1, 0);
        await AssertRejected(stream);
    }

    /// <summary>An explicitly assigned identity transform permits smooth stream serialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitIdentityTransformPermitsSerialization()
    {
        var stream = CreateStream(static context => context.LineTo(new(1, 1), true, true));
        stream.Transform = new MatrixTransform(Matrix.Identity);
        await AssertSerializable(stream);
    }

    /// <summary>PathGeometry inherits WPF's contextual scalar conversion rejection.</summary>
    /// <param name="smooth">Whether the segment uses a smooth join.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PathGeometryRejectsContextualSerialization(bool smooth)
    {
        var stream = CreateStream(context => context.LineTo(new(1, 1), true, smooth));
        await AssertRejected(PathGeometry.CreateFromGeometry(stream));
    }

    /// <summary>Creates one filled or hollow figure using the supplied segment writer.</summary>
    /// <param name="write">The segment-writing operation.</param>
    /// <param name="filled">Whether the figure is filled.</param>
    /// <returns>The completed stream geometry.</returns>
    private static StreamGeometry CreateStream(Action<StreamGeometryContext> write, bool filled = true)
    {
        var stream = new StreamGeometry();
        using (var context = stream.Open())
        {
            context.BeginFigure(default, filled, false);
            write(context);
        }

        return stream;
    }

    /// <summary>Checks contextual capability and invariant conversion against the geometry's path text.</summary>
    /// <param name="stream">The geometry to convert.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSerializable(StreamGeometry stream)
    {
        var converter = new GeometryConverter();
        var context = new GeometryContext(stream);
        await Assert.That(converter.CanConvertTo(context, typeof(string))).IsTrue();
        var text = converter.ConvertTo(context, CultureInfo.InvariantCulture, stream, typeof(string));
        await Assert.That(text).IsEqualTo(stream.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Checks contextual capability and conversion rejection for unsupported scalar content.</summary>
    /// <param name="geometry">The geometry to convert.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertRejected(Geometry geometry)
    {
        var converter = new GeometryConverter();
        var context = new GeometryContext(geometry);
        await Assert.That(converter.CanConvertTo(context, typeof(string))).IsFalse();
        await Assert.That(() => converter.ConvertTo(context, CultureInfo.InvariantCulture, geometry, typeof(string))).Throws<NotSupportedException>();
        await Assert.That(converter.ConvertTo(null, CultureInfo.InvariantCulture, geometry, typeof(string))).IsEqualTo(geometry.ToString(CultureInfo.InvariantCulture));
        await Assert.That(converter.ConvertTo(new GeometryContext(null), CultureInfo.InvariantCulture, geometry, typeof(string)))
            .IsEqualTo(geometry.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Provides the converter with the geometry being serialized.</summary>
    /// <param name="geometry">The conversion instance.</param>
    private sealed class GeometryContext(Geometry? geometry) : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => geometry;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}
