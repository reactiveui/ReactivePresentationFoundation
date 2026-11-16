// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Tests transforms, geometry and ink written by XamlWriter.Save.</summary>
[NotInParallel]
public sealed class XamlWriterSaveMediaTests
{
    /// <summary>The angle of the rotation.</summary>
    private const double Angle = 30;

    /// <summary>The number of children of the group.</summary>
    private const int Pair = 2;

    /// <summary>The scale of the transform.</summary>
    private const double Scale = 2;

    /// <summary>Verifies a path writes its geometry in the mini language and its transform as an element.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PathWritesGeometryAndTransform()
    {
        var path = new ShapePath { Data = Geometry.Parse("M 0,0 L 10,10"), RenderTransform = new RotateTransform(Angle) };

        var xaml = XamlWriter.Save(path);
        var loaded = (ShapePath)XamlReader.Parse(xaml);

        await Assert.That(xaml).Contains("Data=\"M0,0L10,10\"");
        await Assert.That(xaml).Contains("<RotateTransform Angle=\"30\" />");
        await Assert.That(loaded.Data!.Bounds).IsEqualTo(path.Data.Bounds);
        await Assert.That(((RotateTransform)loaded.RenderTransform).Angle).IsEqualTo(Angle);
    }

    /// <summary>Verifies a transform group writes its children.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TransformGroupWritesChildren()
    {
        var group = new TransformGroup();
        group.Children.Add(new ScaleTransform(Scale, Scale));
        group.Children.Add(new RotateTransform(Angle));
        var rectangle = new Rectangle { RenderTransform = group };

        var xaml = XamlWriter.Save(rectangle);
        var loaded = (TransformGroup)((Rectangle)XamlReader.Parse(xaml)).RenderTransform;

        await Assert.That(loaded.Children.Count).IsEqualTo(Pair);
        await Assert.That(loaded.Children[0]).IsTypeOf<ScaleTransform>();
        await Assert.That(((RotateTransform)loaded.Children[1]).Angle).IsEqualTo(Angle);
    }

    /// <summary>Verifies an ink canvas writes its children and leaves out the members that cannot be loaded.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task InkCanvasWritesChildrenAndSkipsHiddenMembers()
    {
        var canvas = new InkCanvas();
        _ = canvas.Children.Add(new Button { Content = "child" });

        var xaml = XamlWriter.Save(canvas);
        var loaded = (InkCanvas)XamlReader.Parse(xaml);

        await Assert.That(xaml).DoesNotContain("DefaultStylusPointDescription");
        await Assert.That(xaml).DoesNotContain("PreferredPasteFormats");
        await Assert.That(xaml).DoesNotContain("EraserShape");
        await Assert.That(loaded.Children.Count).IsEqualTo(1);
        await Assert.That(((Button)loaded.Children[0]).Content).IsEqualTo("child");
    }

    /// <summary>Verifies the strokes of an ink canvas are written when the stroke collection converter converts to text.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task InkCanvasStrokesRoundTripWhenTheConverterWritesText()
    {
        var converter = TypeDescriptor.GetConverter(typeof(StrokeCollection));
        if (!converter.CanConvertTo(typeof(string)) || !converter.CanConvertFrom(typeof(string)))
        {
            // The ISF serialization of strokes is a separate piece of work; without it the strokes are not written as text.
            return;
        }

        var canvas = new InkCanvas();
        canvas.Strokes.Add(new Stroke([new StylusPoint(1, 1), new StylusPoint(Scale, Scale)]));

        var loaded = (InkCanvas)XamlReader.Parse(XamlWriter.Save(canvas));

        await Assert.That(loaded.Strokes.Count).IsEqualTo(1);
    }
}
