// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the Slider public surface added for WPF parity.</summary>
[NotInParallel]
public sealed class SliderParityTests
{
    /// <summary>A selection value past the maximum.</summary>
    private const double Overshoot = 50;

    /// <summary>The snapped tick.</summary>
    private const double SnappedTick = 2;

    /// <summary>The small change a slider takes from RangeBase, which WPF does not override.</summary>
    private const double RangeBaseSmallChange = 0.1;

    /// <summary>The slider default maximum.</summary>
    private const double Maximum = 10;

    /// <summary>The selection start used by the coercion fixture.</summary>
    private const double Start = 3;

    /// <summary>Defaults match WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var slider = new Slider();

        await Assert.That(slider.TickPlacement).IsEqualTo(TickPlacement.None);
        await Assert.That(slider.AutoToolTipPlacement).IsEqualTo(AutoToolTipPlacement.None);
        await Assert.That(slider.TickFrequency).IsEqualTo(1.0);
        await Assert.That(slider.IsSnapToTickEnabled).IsFalse();
        await Assert.That(slider.Ticks.Count).IsEqualTo(0);
        await Assert.That(slider.SmallChange).IsEqualTo(RangeBaseSmallChange);
        await Assert.That(slider.LargeChange).IsEqualTo(1.0);
        await Assert.That(slider.Maximum).IsEqualTo(Maximum);
    }

    /// <summary>Selection values are coerced into the range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectionIsCoerced()
    {
        var slider = new Slider { SelectionStart = Start, SelectionEnd = Overshoot };

        await Assert.That(slider.SelectionStart).IsEqualTo(Start);
        await Assert.That(slider.SelectionEnd).IsEqualTo(Maximum);
    }

    /// <summary>The routed commands move the value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CommandsMoveValue()
    {
        var slider = new Slider();
        Slider.IncreaseSmall.Execute(null, slider);
        await Assert.That(slider.Value).IsEqualTo(slider.SmallChange);

        Slider.MaximizeValue.Execute(null, slider);
        await Assert.That(slider.Value).IsEqualTo(Maximum);

        Slider.MinimizeValue.Execute(null, slider);
        await Assert.That(slider.Value).IsEqualTo(0);
    }

    /// <summary>Snapping rounds a move to the tick frequency.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SnapToTickRoundsMove()
    {
        var slider = new Slider { IsSnapToTickEnabled = true, TickFrequency = SnappedTick, Value = 1 };
        Slider.IncreaseSmall.Execute(null, slider);

        await Assert.That(slider.Value).IsEqualTo(SnappedTick);
    }

    /// <summary>Invalid property values are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidValuesThrow()
    {
        var slider = new Slider();

        await Assert.That(() => slider.TickFrequency = 0).Throws<ArgumentException>();
        await Assert.That(() => slider.AutoToolTipPrecision = -1).Throws<ArgumentException>();
    }
}
