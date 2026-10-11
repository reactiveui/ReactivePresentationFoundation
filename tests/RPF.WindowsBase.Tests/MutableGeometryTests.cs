// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks mutable geometry as independent values across copying, boxing and keyed storage.</summary>
public sealed class MutableGeometryTests
{
    /// <summary>The first distinguishable component.</summary>
    private const double First = 1;

    /// <summary>The second distinguishable component.</summary>
    private const double Second = 2;

    /// <summary>The third distinguishable component.</summary>
    private const double Third = 3;

    /// <summary>The fourth distinguishable component.</summary>
    private const double Fourth = 4;

    /// <summary>A replacement component.</summary>
    private const double Changed = 9;

    /// <summary>Named arguments and ordinary assignments preserve a previously copied thickness.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessAssignmentsLeaveCopiesIndependent()
    {
        var value = new Thickness(left: First, top: Second, right: Third, bottom: Fourth);
        var original = value;
        value.Left = Changed;
        value.Top = Changed;
        value.Right = Changed;
        value.Bottom = Changed;
        await Assert.That((original.Left, original.Top, original.Right, original.Bottom)).IsEqualTo((First, Second, Third, Fourth));
        await Assert.That(value).IsEqualTo(new(Changed));
    }

    /// <summary>Named arguments and ordinary assignments preserve a previously copied corner radius.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CornerRadiusAssignmentsLeaveCopiesIndependent()
    {
        var value = new CornerRadius(topLeft: First, topRight: Second, bottomRight: Third, bottomLeft: Fourth);
        var original = value;
        value.TopLeft = Changed;
        value.TopRight = Changed;
        value.BottomRight = Changed;
        value.BottomLeft = Changed;
        await Assert.That((original.TopLeft, original.TopRight, original.BottomRight, original.BottomLeft)).IsEqualTo((First, Second, Third, Fourth));
        await Assert.That(value).IsEqualTo(new(Changed));
    }

    /// <summary>Boxing captures a thickness value while later unboxed assignments affect only their copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThicknessBoxingCapturesAnIndependentValue()
    {
        var original = new Thickness(First, Second, Third, Fourth);
        object boxed = original;
        var unboxed = (Thickness)boxed;
        unboxed.Right = Changed;
        original.Left = Changed;
        await Assert.That((Thickness)boxed).IsEqualTo(new(First, Second, Third, Fourth));
        await Assert.That(unboxed).IsEqualTo(new(First, Second, Changed, Fourth));
        await Assert.That(original).IsEqualTo(new(Changed, Second, Third, Fourth));
    }

    /// <summary>Boxing captures a radius value while later unboxed assignments affect only their copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CornerRadiusBoxingCapturesAnIndependentValue()
    {
        var original = new CornerRadius(First, Second, Third, Fourth);
        object boxed = original;
        var unboxed = (CornerRadius)boxed;
        unboxed.BottomRight = Changed;
        original.TopLeft = Changed;
        await Assert.That((CornerRadius)boxed).IsEqualTo(new(First, Second, Third, Fourth));
        await Assert.That(unboxed).IsEqualTo(new(First, Second, Changed, Fourth));
        await Assert.That(original).IsEqualTo(new(Changed, Second, Third, Fourth));
    }

    /// <summary>Changing a local key never changes a value already copied into a dictionary.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DictionaryKeysRetainTheirInsertedComponents()
    {
        var thickness = new Thickness(First);
        var radius = new CornerRadius(Second);
        var thicknessValues = new Dictionary<Thickness, int> { [thickness] = 1 };
        var radiusValues = new Dictionary<CornerRadius, int> { [radius] = 1 };
        thickness.Left = Changed;
        radius.BottomLeft = Changed;
        await Assert.That(thicknessValues.ContainsKey(new(First))).IsTrue();
        await Assert.That(radiusValues.ContainsKey(new(Second))).IsTrue();
        await Assert.That(thicknessValues.ContainsKey(thickness)).IsFalse();
        await Assert.That(radiusValues.ContainsKey(radius)).IsFalse();
    }
}
