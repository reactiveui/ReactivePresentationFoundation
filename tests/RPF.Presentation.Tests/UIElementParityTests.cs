// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Tests the UIElement and Visual members added for WPF parity.</summary>
public class UIElementParityTests
{
    /// <summary>A sample opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>A sample DPI scale.</summary>
    private const double DoubleScale = 2;

    /// <summary>Verifies VisualTreeHelper reads values written through ContainerVisual.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task VisualTreeHelperReadsContainerVisualState()
    {
        ContainerVisual visual = new() { Opacity = HalfOpacity };

        await Assert.That(VisualTreeHelper.GetOpacity(visual)).IsEqualTo(HalfOpacity);
        await Assert.That(VisualTreeHelper.GetEffect(visual)).IsNull();
    }

    /// <summary>Verifies root DPI is stored and inherited by descendants.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SetRootDpiIsVisibleFromDescendants()
    {
        ContainerVisual root = new();
        ContainerVisual child = new();
        _ = root.Children.Add(child);

        VisualTreeHelper.SetRootDpi(root, new(DoubleScale, DoubleScale));

        await Assert.That(VisualTreeHelper.GetDpi(child).DpiScaleX).IsEqualTo(DoubleScale);
    }

    /// <summary>Verifies appearance properties round-trip.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AppearancePropertiesRoundTrip()
    {
        UIElement element = new();
        ScaleTransform transform = new(DoubleScale, DoubleScale);

        element.RenderTransform = transform;
        element.SnapsToDevicePixels = true;
        element.IsManipulationEnabled = true;

        await Assert.That(element.RenderTransform).IsEqualTo(transform);
        await Assert.That(element.SnapsToDevicePixels).IsTrue();
        await Assert.That(element.IsManipulationEnabled).IsTrue();
        await Assert.That(element.HasAnimatedProperties).IsFalse();
    }

    /// <summary>Verifies BeginAnimation reports animated properties.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BeginAnimationMarksElementAnimated()
    {
        UIElement element = new();

        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1))));

        await Assert.That(element.HasAnimatedProperties).IsTrue();
    }
}
