// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Ink;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the drawing attributes of a stroke: their defaults, validation, change events, custom property data, equality, and the stylus shapes.</summary>
[NotInParallel]
public sealed class DrawingAttributesTests
{
    /// <summary>The width and height a new stroke has.</summary>
    private const double DefaultSize = 2.0031496062992127;

    /// <summary>A width inside the allowed range.</summary>
    private const double ValidWidth = 5;

    /// <summary>A width above the largest allowed width.</summary>
    private const double TooLargeWidth = 1e9;

    /// <summary>The horizontal translation that a stylus tip transform must not have.</summary>
    private const double TranslationX = 2;

    /// <summary>The number of distinct attribute identifiers.</summary>
    private const int AttributeIdCount = 7;

    /// <summary>The number of attribute changes the checks expect.</summary>
    private const int ChangeCount = 2;

    /// <summary>The number of property data changes the checks expect.</summary>
    private const int RaisedCount = 3;

    /// <summary>The number of property data identifiers the order check adds.</summary>
    private const int IdCount = 2;

    /// <summary>The first property data value the checks use.</summary>
    private const int FirstValue = 1;

    /// <summary>The second property data value the checks use.</summary>
    private const int SecondValue = 2;

    /// <summary>The property data value the checks use for text.</summary>
    private const string PropertyValue = "value";

    /// <summary>The width of the stylus shapes the checks create.</summary>
    private const double ShapeWidth = 4;

    /// <summary>The height of the stylus shapes the checks create.</summary>
    private const double ShapeHeight = 6;

    /// <summary>The rotation of the elliptical stylus shape the checks create.</summary>
    private const double ShapeRotation = 30;

    /// <summary>A negative size, which no stylus shape accepts.</summary>
    private const double NegativeSize = -1;

    /// <summary>The identifier of the custom property data the checks use.</summary>
    private static readonly Guid CustomId = new("11111111-1111-1111-1111-111111111111");

    /// <summary>The identifier of a second custom property data the checks use.</summary>
    private static readonly Guid SecondId = new("22222222-2222-2222-2222-222222222222");

    /// <summary>A new set of attributes has the defaults of WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewAttributesHaveWpfDefaults()
    {
        var attributes = new DrawingAttributes();
        await Assert.That(attributes.Color).IsEqualTo(Colors.Black);
        await Assert.That(attributes.Width).IsEqualTo(DefaultSize);
        await Assert.That(attributes.Height).IsEqualTo(DefaultSize);
        await Assert.That(attributes.StylusTip).IsEqualTo(StylusTip.Ellipse);
        await Assert.That(attributes.StylusTipTransform).IsEqualTo(Matrix.Identity);
        await Assert.That(attributes.FitToCurve).IsFalse();
        await Assert.That(attributes.IgnorePressure).IsFalse();
        await Assert.That(attributes.IsHighlighter).IsFalse();
    }

    /// <summary>A width or height outside its range, or not a number, is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizesOutsideTheirRangeAreRejected()
    {
        var attributes = new DrawingAttributes();
        await Assert.That(() => attributes.Width = TooLargeWidth).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => attributes.Width = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => attributes.Height = double.NaN).Throws<ArgumentOutOfRangeException>();
        await Assert.That(attributes.Width).IsEqualTo(DefaultSize);
    }

    /// <summary>A stylus tip transform must be invertible and must not translate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransformMustBeInvertibleAndUntranslated()
    {
        var attributes = new DrawingAttributes();
        await Assert.That(() => attributes.StylusTipTransform = new(0, 0, 0, 0, 0, 0)).Throws<ArgumentException>();
        await Assert.That(() => attributes.StylusTipTransform = new(1, 0, 0, 1, TranslationX, 0)).Throws<ArgumentException>();

        var rotation = new Matrix(0, 1, -1, 0, 0, 0);
        attributes.StylusTipTransform = rotation;
        await Assert.That(attributes.StylusTipTransform).IsEqualTo(rotation);
    }

    /// <summary>Changing a value raises the attribute and property changes with the new and previous values, but setting the same value raises nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingAValueRaisesItsAttributeChange()
    {
        var attributes = new DrawingAttributes();
        var changes = new List<(Guid Id, object Value)>();
        var properties = new List<string>();
        attributes.AttributeChanged += (_, args) => changes.Add((args.PropertyGuid, args.NewValue));
        ((INotifyPropertyChanged)attributes).PropertyChanged += (_, args) => properties.Add(args.PropertyName ?? string.Empty);

        attributes.Color = Colors.Red;
        attributes.Color = Colors.Red;
        attributes.Width = ValidWidth;

        await Assert.That(changes.Count).IsEqualTo(ChangeCount);
        await Assert.That(changes[0].Id).IsEqualTo(DrawingAttributeIds.Color);
        await Assert.That((Color)changes[0].Value).IsEqualTo(Colors.Red);
        await Assert.That(changes[1].Id).IsEqualTo(DrawingAttributeIds.StylusWidth);
        await Assert.That((double)changes[1].Value).IsEqualTo(ValidWidth);
        await Assert.That(properties).IsEquivalentTo(["Color", "Width"]);
    }

    /// <summary>Fit to curve, the highlighter, and the stylus tip each raise their own attribute change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlagsHighlighterAndTipRaiseTheirOwnChanges()
    {
        var attributes = new DrawingAttributes();
        var ids = new List<Guid>();
        attributes.AttributeChanged += (_, args) => ids.Add(args.PropertyGuid);

        attributes.FitToCurve = true;
        attributes.IsHighlighter = true;
        attributes.StylusTip = StylusTip.Rectangle;

        await Assert.That(attributes.FitToCurve).IsTrue();
        await Assert.That(ids).IsEquivalentTo([DrawingAttributeIds.DrawingFlags, DrawingAttributeIds.IsHighlighter, DrawingAttributeIds.StylusTip]);
    }

    /// <summary>Custom property data is added, replaced, and removed, and each change reports the previous value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyDataIsAddedReplacedAndRemoved()
    {
        var attributes = new DrawingAttributes();
        var raised = new List<(object New, object Previous)>();
        attributes.PropertyDataChanged += (_, args) => raised.Add((args.NewValue, args.PreviousValue));

        attributes.AddPropertyData(CustomId, "first");
        attributes.AddPropertyData(CustomId, "second");
        attributes.RemovePropertyData(CustomId);

        await Assert.That(raised.Count).IsEqualTo(RaisedCount);
        await Assert.That(raised[0].Previous).IsNull();
        await Assert.That(raised[1].Previous).IsEqualTo("first");
        await Assert.That(raised[2].New).IsNull();
        await Assert.That(attributes.ContainsPropertyData(CustomId)).IsFalse();
    }

    /// <summary>The identifiers of custom property data are reported in the order they were added.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyDataIdentifiersKeepTheirOrder()
    {
        var attributes = new DrawingAttributes();
        attributes.AddPropertyData(SecondId, SecondValue);
        attributes.AddPropertyData(CustomId, FirstValue);

        var ids = attributes.GetPropertyDataIds();
        await Assert.That(ids.Length).IsEqualTo(IdCount);
        await Assert.That(ids[0]).IsEqualTo(SecondId);
        await Assert.That(ids[1]).IsEqualTo(CustomId);
        await Assert.That(attributes.GetPropertyData(CustomId)).IsEqualTo(FirstValue);
    }

    /// <summary>An empty identifier, a null value, or a missing identifier is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidPropertyDataIsRejected()
    {
        var attributes = new DrawingAttributes();
        await Assert.That(() => attributes.AddPropertyData(Guid.Empty, PropertyValue)).Throws<ArgumentException>();
        await Assert.That(() => attributes.AddPropertyData(CustomId, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => attributes.GetPropertyData(CustomId)).Throws<ArgumentException>();
        await Assert.That(() => attributes.RemovePropertyData(CustomId)).Throws<ArgumentException>();
        await Assert.That(attributes.ContainsPropertyData(CustomId)).IsFalse();
    }

    /// <summary>A clone holds the same values and property data, and changing the clone leaves the original alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneCopiesValuesAndPropertyData()
    {
        var attributes = new DrawingAttributes { Color = Colors.Blue };
        attributes.AddPropertyData(CustomId, PropertyValue);

        var clone = attributes.Clone();
        await Assert.That(clone).IsNotSameReferenceAs(attributes);
        await Assert.That(clone.Equals(attributes)).IsTrue();
        await Assert.That(clone.GetHashCode()).IsEqualTo(attributes.GetHashCode());
        await Assert.That(clone.GetPropertyData(CustomId)).IsEqualTo(PropertyValue);

        clone.Width = ValidWidth;
        await Assert.That(clone.Equals(attributes)).IsFalse();
        await Assert.That(attributes.Width).IsEqualTo(DefaultSize);
    }

    /// <summary>Equality compares the custom property data, so attributes with different property data are not equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityComparesPropertyData()
    {
        var first = new DrawingAttributes();
        var second = new DrawingAttributes();
        first.AddPropertyData(CustomId, FirstValue);
        await Assert.That(first.Equals(second)).IsFalse();

        second.AddPropertyData(CustomId, FirstValue);
        await Assert.That(first.Equals(second)).IsTrue();
    }

    /// <summary>Each attribute identifier is distinct and not empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttributeIdentifiersAreDistinct()
    {
        var ids = new[]
        {
            DrawingAttributeIds.Color,
            DrawingAttributeIds.DrawingFlags,
            DrawingAttributeIds.IsHighlighter,
            DrawingAttributeIds.StylusHeight,
            DrawingAttributeIds.StylusTip,
            DrawingAttributeIds.StylusTipTransform,
            DrawingAttributeIds.StylusWidth,
        };

        await Assert.That(new HashSet<Guid>(ids).Count).IsEqualTo(AttributeIdCount);
        await Assert.That(ids[0]).IsNotEqualTo(Guid.Empty);
    }

    /// <summary>The replaced-attributes event data keeps the new and the previous attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacedEventArgsKeepBothAttributes()
    {
        var next = new DrawingAttributes();
        var previous = new DrawingAttributes();
        var args = new DrawingAttributesReplacedEventArgs(next, previous);

        await Assert.That(args.NewDrawingAttributes).IsSameReferenceAs(next);
        await Assert.That(args.PreviousDrawingAttributes).IsSameReferenceAs(previous);
    }

    /// <summary>The stylus shapes keep their width, height and rotation, and a rectangle with no rotation has none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusShapesKeepTheirSizes()
    {
        var ellipse = new EllipseStylusShape(ShapeWidth, ShapeHeight, ShapeRotation);
        await Assert.That(ellipse.Width).IsEqualTo(ShapeWidth);
        await Assert.That(ellipse.Height).IsEqualTo(ShapeHeight);
        await Assert.That(ellipse.Rotation).IsEqualTo(ShapeRotation);

        var rectangle = new RectangleStylusShape(ShapeWidth, ShapeHeight);
        await Assert.That(rectangle.Rotation).IsEqualTo(0);
    }

    /// <summary>A stylus shape rejects a negative, zero, or not-a-number size, and a rotation that is not a number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StylusShapesRejectInvalidSizes()
    {
        await Assert.That(static () => new EllipseStylusShape(NegativeSize, ShapeHeight)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new RectangleStylusShape(0, ShapeHeight)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new EllipseStylusShape(ShapeWidth, double.NaN)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new RectangleStylusShape(ShapeWidth, ShapeHeight, double.PositiveInfinity)).Throws<ArgumentOutOfRangeException>();
    }
}
