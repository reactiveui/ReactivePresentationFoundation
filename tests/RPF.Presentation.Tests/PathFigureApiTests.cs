// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Converters;

namespace RPF.Presentation.Tests;

/// <summary>Verifies path figure formatting, flattening, and collection conversion contracts.</summary>
public sealed class PathFigureApiTests
{
    /// <summary>The 2 sample value used by geometry assertions.</summary>
    private const int SampleInt2 = 2;

    /// <summary>The 3 sample value used by geometry assertions.</summary>
    private const int SampleInt3 = 3;

    /// <summary>The 8 sample value used by geometry assertions.</summary>
    private const int SampleInt8 = 8;

    /// <summary>The 9 sample value used by geometry assertions.</summary>
    private const int SampleInt9 = 9;

    /// <summary>The 0.01 sample value used by geometry assertions.</summary>
    private const double SampleDouble0Point01 = 0.01;

    /// <summary>The 5 sample value used by geometry assertions.</summary>
    private const int SampleInt5 = 5;

    /// <summary>The 6 sample value used by geometry assertions.</summary>
    private const int SampleInt6 = 6;

    /// <summary>Flattening preserves endpoints and figure flags while replacing curves with lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlattenedFigurePreservesShapeAndFlags()
    {
        var figure = new PathFigure(new(1, SampleInt2), [new QuadraticBezierSegment(new(SampleInt3, SampleInt8), new(SampleInt9, SampleInt2), true)], true) { IsFilled = false };
        var flattened = figure.GetFlattenedPathFigure(SampleDouble0Point01, ToleranceType.Absolute);
        var standard = figure.GetFlattenedPathFigure();

        await Assert.That(figure.MayHaveCurves()).IsTrue();
        await Assert.That(flattened.MayHaveCurves()).IsFalse();
        await Assert.That(standard.MayHaveCurves()).IsFalse();
        await Assert.That(flattened.StartPoint).IsEqualTo(figure.StartPoint);
        await Assert.That(((LineSegment)flattened.Segments[^1]).Point).IsEqualTo(new(SampleInt9, SampleInt2));
        await Assert.That(flattened.IsClosed).IsTrue();
        await Assert.That(flattened.IsFilled).IsFalse();
        await Assert.That(flattened).IsNotSameReferenceAs(figure);
    }

    /// <summary>Formatting retains curve commands and honors coordinate culture and numeric format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FigureFormattingPreservesCurvesAndCulture()
    {
        var figures = PathFigureCollection.Parse("M1.5,2.5 Q3,4 5,6 A2,3 45 0 1 7,8 Z");
        var invariant = figures.ToString(CultureInfo.InvariantCulture);
        var parsed = PathFigureCollection.Parse(invariant);
        var localized = ((IFormattable)figures[0]).ToString("F1", CultureInfo.GetCultureInfo("fr-FR"));

        await Assert.That(parsed[0].Segments[0]).IsTypeOf<QuadraticBezierSegment>();
        await Assert.That(parsed[0].Segments[1]).IsTypeOf<ArcSegment>();
        await Assert.That(parsed[0].IsClosed).IsTrue();
        await Assert.That(localized.StartsWith("M1,5;2,5", StringComparison.Ordinal)).IsTrue();
        await Assert.That(((IFormattable)figures).ToString("F1", CultureInfo.InvariantCulture).StartsWith("M1.5,2.5", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Type conversion and value serialization round trip original curve commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionConvertersRoundTripCurves()
    {
        var converter = TypeDescriptor.GetConverter(typeof(PathFigureCollection));
        var figures = (PathFigureCollection)converter.ConvertFromInvariantString("M0,0 C1,2 3,4 5,6")!;
        var serializer = new PathFigureCollectionValueSerializer();
        var markup = serializer.ConvertToString(figures, null!);
        var parsed = (PathFigureCollection)serializer.ConvertFromString(markup, null!);

        await Assert.That(converter).IsTypeOf<PathFigureCollectionConverter>();
        await Assert.That(serializer.CanConvertToString(figures, null!)).IsTrue();
        await Assert.That(parsed[0].Segments[0]).IsTypeOf<BezierSegment>();
        await Assert.That(((BezierSegment)parsed[0].Segments[0]).Point3).IsEqualTo(new(SampleInt5, SampleInt6));
    }

    /// <summary>The collection exposes only the WPF collection and formatting interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionOmitsExtraNotificationInterfaces()
    {
        var interfaces = typeof(PathFigureCollection).GetInterfaces();

        await Assert.That(Array.IndexOf(interfaces, typeof(INotifyCollectionChanged)) >= 0).IsFalse();
        await Assert.That(Array.IndexOf(interfaces, typeof(INotifyPropertyChanged)) >= 0).IsFalse();
        await Assert.That(Array.IndexOf(interfaces, typeof(IFormattable)) >= 0).IsTrue();
    }
}
