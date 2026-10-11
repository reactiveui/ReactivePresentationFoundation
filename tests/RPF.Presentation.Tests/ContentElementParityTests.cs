// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Tests the ContentElement members added for WPF parity.</summary>
public class ContentElementParityTests
{
    /// <summary>Verifies BeginAnimation reports animated properties.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task BeginAnimationMarksContentElementAnimated()
    {
        ContentElement element = new();
        await Assert.That(element.HasAnimatedProperties).IsFalse();

        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1))));

        await Assert.That(element.HasAnimatedProperties).IsTrue();
    }

    /// <summary>Verifies FocusableChanged is raised when Focusable changes.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task FocusableChangedIsRaised()
    {
        ContentElement element = new();
        var raised = 0;
        element.FocusableChanged += (_, _) => raised++;

        element.Focusable = true;

        await Assert.That(raised).IsEqualTo(1);
    }

    /// <summary>Verifies stylus and mouse capture state defaults.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CaptureStateDefaultsToFalse()
    {
        ContentElement element = new();

        await Assert.That(element.IsMouseCaptured).IsFalse();
        await Assert.That(element.IsStylusCaptured).IsFalse();
        await Assert.That(element.IsStylusOver).IsFalse();
    }
}
