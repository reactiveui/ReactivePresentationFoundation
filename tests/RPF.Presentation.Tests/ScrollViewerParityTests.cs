// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the ScrollViewer public surface added for WPF parity.</summary>
[NotInParallel]
public sealed class ScrollViewerParityTests
{
    /// <summary>The WPF default deceleration.</summary>
    private const double DefaultDeceleration = 0.001;

    /// <summary>A valid ratio.</summary>
    private const double Ratio = 2.5;

    /// <summary>The content extent.</summary>
    private const double ContentSize = 400;

    /// <summary>The viewport size.</summary>
    private const double ViewSize = 100;

    /// <summary>The scroll target.</summary>
    private const double Target = 30;

    /// <summary>Defaults match WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PanningDefaultsMatchWpf()
    {
        var viewer = new ScrollViewer();

        await Assert.That(viewer.PanningMode).IsEqualTo(PanningMode.None);
        await Assert.That(viewer.PanningRatio).IsEqualTo(1.0);
        await Assert.That(viewer.PanningDeceleration).IsEqualTo(DefaultDeceleration);
        await Assert.That(viewer.IsDeferredScrollingEnabled).IsFalse();
    }

    /// <summary>Attached panning properties round trip and validate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachedPanningPropertiesRoundTrip()
    {
        var element = new Border();
        ScrollViewer.SetPanningMode(element, PanningMode.Both);
        ScrollViewer.SetPanningRatio(element, Ratio);
        ScrollViewer.SetIsDeferredScrollingEnabled(element, true);

        await Assert.That(ScrollViewer.GetPanningMode(element)).IsEqualTo(PanningMode.Both);
        await Assert.That(ScrollViewer.GetPanningRatio(element)).IsEqualTo(Ratio);
        await Assert.That(ScrollViewer.GetIsDeferredScrollingEnabled(element)).IsTrue();
        await Assert.That(() => ScrollViewer.SetPanningRatio(element, -1)).Throws<ArgumentException>();
    }

    /// <summary>Scrolling raises ScrollChanged and updates content offsets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollingRaisesScrollChanged()
    {
        var viewer = new ScrollViewer { Content = new Border { Width = ContentSize, Height = ContentSize } };
        var changes = 0;
        viewer.ScrollChanged += (_, _) => changes++;
        viewer.Measure(new(ViewSize, ViewSize));
        viewer.Arrange(new(0, 0, ViewSize, ViewSize));
        viewer.UpdateLayout();
        var initial = changes;

        viewer.ScrollToVerticalOffset(Target);
        viewer.Measure(new(ViewSize, ViewSize));
        viewer.Arrange(new(0, 0, ViewSize, ViewSize));
        viewer.UpdateLayout();

        await Assert.That(initial).IsGreaterThan(0);
        await Assert.That(changes).IsGreaterThan(initial);
        await Assert.That(viewer.ContentVerticalOffset).IsEqualTo(Target);
    }
}
