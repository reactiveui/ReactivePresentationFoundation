// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the elements a touch device can capture to, and that it loses a capture that became invalid, as WPF does.</summary>
[NotInParallel]
public sealed class TouchCaptureRuleTests
{
    /// <summary>The horizontal position of the contact.</summary>
    private const double ContactX = 20;

    /// <summary>The vertical position of the contact.</summary>
    private const double ContactY = 25;

    /// <summary>The identifier of the contact.</summary>
    private const int ContactId = 1;

    /// <summary>An element that is not in a presentation source is not visible, so a touch device cannot capture to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADetachedElementCannotBeCaptured()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            var detached = false;
            var attached = false;
            host.Root.TouchDown += (_, e) =>
            {
                detached = e.TouchDevice.Capture(new Border());
                attached = e.TouchDevice.Capture(host.Other);
                _ = e.TouchDevice.Capture(null);
            };
            host.Touch(ContactId, HostPointerAction.Down, ContactX, ContactY);
            host.Touch(ContactId, HostPointerAction.Up, ContactX, ContactY);
            return (detached, attached);
        });
        await Assert.That(result.detached).IsFalse();
        await Assert.That(result.attached).IsTrue();
    }

    /// <summary>A disabled or hidden element cannot be captured.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADisabledOrHiddenElementCannotBeCaptured()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            var disabled = true;
            var hidden = true;
            host.Root.TouchDown += (_, e) =>
            {
                host.Other.IsEnabled = false;
                disabled = e.TouchDevice.Capture(host.Other);
                host.Other.IsEnabled = true;
                host.Other.Visibility = Visibility.Hidden;
                hidden = e.TouchDevice.Capture(host.Other);
                host.Other.Visibility = Visibility.Visible;
            };
            host.Touch(ContactId, HostPointerAction.Down, ContactX, ContactY);
            host.Touch(ContactId, HostPointerAction.Up, ContactX, ContactY);
            return (disabled, hidden);
        });
        await Assert.That(result.disabled).IsFalse();
        await Assert.That(result.hidden).IsFalse();
    }

    /// <summary>A capture ends when the captured element becomes hidden.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnElementThatBecomesHiddenLosesTheCapture()
    {
        var captured = await PenTouchHarness.RunInWindow(static host =>
        {
            var stillCaptured = true;
            host.Root.TouchDown += (_, e) =>
            {
                _ = e.TouchDevice.Capture(host.Other);
                host.Other.Visibility = Visibility.Collapsed;
                stillCaptured = e.TouchDevice.Captured is not null;
            };
            host.Touch(ContactId, HostPointerAction.Down, ContactX, ContactY);
            host.Touch(ContactId, HostPointerAction.Up, ContactX, ContactY);
            return stillCaptured;
        });
        await Assert.That(captured).IsFalse();
    }
}
