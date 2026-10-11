// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks platform input targeting through hit-test-invisible overlapping controls.</summary>
[NotInParallel]
public sealed class HitTestVisibilityParityInputTests
{
    /// <summary>The square viewport and button extent.</summary>
    private const int Extent = 100;

    /// <summary>The root-local coordinate inside both buttons.</summary>
    private const int InsideCoordinate = 10;

    /// <summary>The supported native wheel packet version.</summary>
    private const uint WheelVersion = 1;

    /// <summary>The vertical wheel detent used for the routing test.</summary>
    private const int WheelDelta = -120;

    /// <summary>Pointer clicks target the lower button until the top button becomes hit-test visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PointerPressAndReleaseSkipInvisibleTopButton()
    {
        var (_, lower, upper, input) = CreateOverlappingButtons();
        var calls = new List<string>();
        lower.Click += (_, _) => calls.Add("lower");
        upper.Click += (_, _) => calls.Add("upper");
        var point = new Point(InsideCoordinate, InsideCoordinate);
        try
        {
            upper.IsHitTestVisible = false;
            input.PointerPressed(point);
            input.PointerReleased(point);
            upper.IsHitTestVisible = true;
            input.PointerPressed(point);
            input.PointerReleased(point);
        }
        finally
        {
            input.Deactivate();
        }

        var result = string.Join(",", calls);
        await Assert.That(result).IsEqualTo("lower,upper");
    }

    /// <summary>Wheel events target the lower button until the top button becomes hit-test visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WheelSkipsInvisibleTopButton()
    {
        var (_, lower, upper, input) = CreateOverlappingButtons();
        var calls = new List<string>();
        lower.MouseWheel += (_, _) => calls.Add("lower");
        upper.MouseWheel += (_, _) => calls.Add("upper");
        var packet = new NativeWheelEvent
        {
            Version = WheelVersion,
            X = InsideCoordinate,
            Y = InsideCoordinate,
            Vertical = WheelDelta,
        };
        upper.IsHitTestVisible = false;
        input.DispatchWheel(packet);
        upper.IsHitTestVisible = true;
        input.DispatchWheel(packet);
        var result = string.Join(",", calls);

        await Assert.That(result).IsEqualTo("lower,upper");
    }

    /// <summary>Builds an arranged root with a later-drawn button covering an earlier button.</summary>
    /// <returns>The root, lower button, upper button and input dispatcher.</returns>
    private static (Grid Root, Button Lower, Button Upper, WindowInputDispatcher Input) CreateOverlappingButtons()
    {
        var root = new Grid();
        var lower = new Button { Width = Extent, Height = Extent };
        var upper = new Button { Width = Extent, Height = Extent };
        _ = root.Children.Add(lower);
        _ = root.Children.Add(upper);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return (root, lower, upper, new(root));
    }
}
