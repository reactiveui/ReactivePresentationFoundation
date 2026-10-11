// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the line shape contract, coordinate metadata, and defining geometry.</summary>
public sealed class LineShapeParityTests
{
    /// <summary>The horizontal start coordinate.</summary>
    private const double StartX = -12;

    /// <summary>The vertical start coordinate.</summary>
    private const double StartY = 18;

    /// <summary>The horizontal end coordinate.</summary>
    private const double EndX = 42;

    /// <summary>The vertical end coordinate.</summary>
    private const double EndY = -6;

    /// <summary>Line exposes the sealed shape contract and a protected geometry override.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExposesCanonicalShapeContract()
    {
        await Assert.That(typeof(Line).IsSealed).IsTrue();
        await Assert.That(typeof(Line).BaseType).IsEqualTo(typeof(Shape));
        var geometry = typeof(Line).GetProperty("DefiningGeometry", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        await Assert.That(geometry!.GetMethod!.IsFamily).IsTrue();
        await Assert.That(geometry?.PropertyType).IsEqualTo(typeof(Geometry));
    }

    /// <summary>Coordinates have canonical ownership, zero defaults, converters, and invalidation flags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CoordinatesHaveCanonicalMetadata()
    {
        var line = new Line();
        foreach (var property in new[] { Line.X1Property, Line.X2Property, Line.Y1Property, Line.Y2Property })
        {
            await Assert.That(property.OwnerType).IsEqualTo(typeof(Line));
            await Assert.That(property.PropertyType).IsEqualTo(typeof(double));
            await Assert.That(line.GetValue(property)).IsEqualTo(0D);
            var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Line));
            await Assert.That(metadata.AffectsMeasure).IsTrue();
            await Assert.That(metadata.AffectsRender).IsTrue();
            var converter = typeof(Line).GetProperty(property.Name)?.GetCustomAttribute<TypeConverterAttribute>();
            await Assert.That(converter?.ConverterTypeName).IsEqualTo(typeof(LengthConverter).AssemblyQualifiedName);
        }
    }

    /// <summary>Coordinate wrappers and direct dependency property writes determine geometry endpoints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeometryUsesCurrentEndpointCoordinates()
    {
        var line = new Line { X1 = StartX, Y1 = StartY, X2 = EndX, Y2 = EndY };
        await Assert.That(line.RenderedGeometry).IsTypeOf<LineGeometry>();
        var geometry = (LineGeometry)line.RenderedGeometry;
        await Assert.That(geometry.StartPoint).IsEqualTo(new(StartX, StartY));
        await Assert.That(geometry.EndPoint).IsEqualTo(new(EndX, EndY));
        line.SetValue(Line.X1Property, EndX);
        line.SetValue(Line.Y2Property, StartY);
        await Assert.That(line.X1).IsEqualTo(EndX);
        await Assert.That(line.Y2).IsEqualTo(StartY);
        var updatedGeometry = (LineGeometry)line.RenderedGeometry;
        await Assert.That(updatedGeometry.StartPoint).IsEqualTo(new(EndX, StartY));
        await Assert.That(updatedGeometry.EndPoint).IsEqualTo(new(EndX, StartY));
    }

    /// <summary>Endpoint dependency properties reject all nonfinite coordinate values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CoordinatesRejectNonfiniteValues()
    {
        var line = new Line();
        foreach (var property in new[] { Line.X1Property, Line.X2Property, Line.Y1Property, Line.Y2Property })
        {
            foreach (var coordinate in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                await Assert.That(() => line.SetValue(property, coordinate)).Throws<ArgumentException>();
            }
        }
    }
}
