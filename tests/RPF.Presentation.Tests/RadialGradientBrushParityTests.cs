// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks radial gradient construction and Freezable graph behavior.</summary>
public sealed class RadialGradientBrushParityTests
{
    /// <summary>The default normalized center and radii.</summary>
    private const double Half = 0.5;

    /// <summary>Default geometry and constructor stop ownership match the resource contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndConstructorsPreserveStopOwnership()
    {
        var brush = new RadialGradientBrush();
        await Assert.That(brush.Center).IsEqualTo(new(Half, Half));
        await Assert.That(brush.GradientOrigin).IsEqualTo(new(Half, Half));
        await Assert.That(brush.RadiusX).IsEqualTo(Half);
        await Assert.That(brush.RadiusY).IsEqualTo(Half);
        await Assert.That(brush.GradientStops.Count).IsEqualTo(0);
        var colored = new RadialGradientBrush(Colors.Red, Colors.Blue);
        await Assert.That(colored.GradientStops[0].Color).IsEqualTo(Colors.Red);
        await Assert.That(colored.GradientStops[1].Color).IsEqualTo(Colors.Blue);
        var stops = colored.GradientStops;
        await Assert.That(new RadialGradientBrush(stops).GradientStops).IsSameReferenceAs(stops);
    }

    /// <summary>Nested stops and transforms are copied and recursively frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneAndFreezeFollowChildGraph()
    {
        var brush = new RadialGradientBrush(Colors.Red, Colors.Blue) { Transform = new TranslateTransform(1, 0) };
        var clone = brush.Clone();
        await Assert.That(clone.GradientStops).IsNotSameReferenceAs(brush.GradientStops);
        await Assert.That(clone.GradientStops[0]).IsNotSameReferenceAs(brush.GradientStops[0]);
        await Assert.That(clone.Transform).IsNotSameReferenceAs(brush.Transform);
        brush.GradientStops[0].Color = Colors.Green;
        await Assert.That(clone.GradientStops[0].Color).IsEqualTo(Colors.Red);
        brush.Freeze();
        await Assert.That(brush.GradientStops.IsFrozen).IsTrue();
        await Assert.That(brush.Transform!.IsFrozen).IsTrue();
        await Assert.That(() => brush.RadiusX = 1).Throws<InvalidOperationException>();
    }

    /// <summary>Radius dependency properties preserve doubles without adding non-WPF validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RadiusPropertiesRetainAssignedValues()
    {
        var brush = new RadialGradientBrush { RadiusX = -1, RadiusY = double.NaN };
        await Assert.That(brush.RadiusX).IsEqualTo(-1);
        await Assert.That(double.IsNaN(brush.RadiusY)).IsTrue();
        brush.SetValue(RadialGradientBrush.RadiusYProperty, double.PositiveInfinity);
        await Assert.That(double.IsPositiveInfinity(brush.RadiusY)).IsTrue();
        brush.ClearValue(RadialGradientBrush.RadiusYProperty);
        await Assert.That(brush.RadiusY).IsEqualTo(Half);
    }
}
