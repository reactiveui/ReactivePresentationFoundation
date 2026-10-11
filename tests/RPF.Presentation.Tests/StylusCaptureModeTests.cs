// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the capture modes of the stylus.</summary>
[NotInParallel]
public sealed class StylusCaptureModeTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>The horizontal position inside the other element.</summary>
    private const double OtherX = 70;

    /// <summary>The vertical position inside the other element.</summary>
    private const double OtherY = 70;

    /// <summary>A capture mode value outside the enumeration.</summary>
    private const int InvalidMode = 7;

    /// <summary>With sub tree capture the element under the stylus is the target while it is inside the captured sub tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubTreeCaptureTargetsTheHitElementInsideTheSubTree()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var captured = Stylus.Capture(host.Root, CaptureMode.SubTree);
            var inside = Stylus.DirectlyOver;
            host.Pen(HostPointerAction.Move, OtherX, OtherY);
            var other = Stylus.DirectlyOver;
            return (captured, inside, other, host.Child, host.Other);
        });
        await Assert.That(result.captured).IsTrue();
        await Assert.That(result.inside).IsSameReferenceAs(result.Child);
        await Assert.That(result.other).IsSameReferenceAs(result.Other);
    }

    /// <summary>With sub tree capture the captured element is the target while the stylus is outside its sub tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubTreeCaptureTargetsTheCapturedElementOutsideTheSubTree()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            _ = Stylus.Capture(host.Child, CaptureMode.SubTree);
            host.Pen(HostPointerAction.Move, OtherX, OtherY);
            return (Over: Stylus.DirectlyOver, Stylus.Captured, host.Child);
        });
        await Assert.That(result.Over).IsSameReferenceAs(result.Child);
        await Assert.That(result.Captured).IsSameReferenceAs(result.Child);
    }

    /// <summary>With element capture the captured element stays the target wherever the stylus is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementCaptureKeepsTheCapturedElementAsTarget()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            _ = Stylus.Capture(host.Other, CaptureMode.Element);
            host.Pen(HostPointerAction.Move, ChildX, ChildY);
            return (Over: Stylus.DirectlyOver, host.Other);
        });
        await Assert.That(result.Over).IsSameReferenceAs(result.Other);
    }

    /// <summary>A capture mode outside the enumeration is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidCaptureModeThrows()
    {
        var thrown = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            try
            {
                _ = Stylus.Capture(host.Root, (CaptureMode)InvalidMode);
                return false;
            }
            catch (InvalidEnumArgumentException)
            {
                return true;
            }
        });
        await Assert.That(thrown).IsTrue();
    }

    /// <summary>The events of a capture change come in the order lost, then got.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureChangeRaisesLostBeforeGot()
    {
        var log = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            _ = Stylus.Capture(host.Child, CaptureMode.SubTree);
            host.Log.Clear();
            _ = Stylus.Capture(host.Other, CaptureMode.SubTree);
            return host.Joined();
        });
        var lost = log.IndexOf("child:LostStylusCapture", StringComparison.Ordinal);
        var got = log.IndexOf("other:GotStylusCapture", StringComparison.Ordinal);
        await Assert.That(lost).IsGreaterThanOrEqualTo(0);
        await Assert.That(got).IsGreaterThan(lost);
    }

    /// <summary>The stylus capture is mirrored to the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureIsMirroredToTheMouse()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            _ = Stylus.Capture(host.Root, CaptureMode.SubTree);
            var subTreeElement = Mouse.Captured;
            _ = Stylus.Capture(null);
            return (subTreeElement, Released: Mouse.Captured, host.Root);
        });
        await Assert.That(result.subTreeElement).IsSameReferenceAs(result.Root);
        await Assert.That(result.Released).IsNull();
    }
}
