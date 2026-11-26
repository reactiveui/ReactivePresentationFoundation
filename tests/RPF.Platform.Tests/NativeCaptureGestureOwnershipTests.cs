// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Checks independent ownership of queued native capture loss and implicit button gestures.</summary>
[NotInParallel]
public sealed class NativeCaptureGestureOwnershipTests
{
    /// <summary>The finite control layout extent.</summary>
    private const double Extent = 40;

    /// <summary>The gesture whose native capture loss was queued.</summary>
    private const ulong FormerGesture = 1;

    /// <summary>The replacement native gesture.</summary>
    private const ulong ReplacementGesture = 2;

    /// <summary>Replacing explicit capture does not prevent an old implicit native gesture from retiring.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CurrentImplicitGestureRetiresWithoutReleasingReplacementCapture()
    {
        var target = new Button();
        var root = new Grid();
        _ = root.Children.Add(target);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var replacement = new Border();
        try
        {
            input.PointerPressed(new(1, 1), MouseButton.Left, FormerGesture);
            _ = replacement.CaptureMouse();
            input.PointerCanceled(FormerGesture, releaseMouseCapture: false);
            await Assert.That(target.IsPressed).IsFalse();
            await Assert.That(Mouse.Captured).IsSameReferenceAs(replacement);
        }
        finally
        {
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>A stale loss cannot cancel a newer native or directly managed gesture.</summary>
    /// <param name="managedReplacement">Whether the replacement was started directly by a managed callback.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FormerNativeLossPreservesReplacementGesture(bool managedReplacement)
    {
        var target = new Button();
        var root = new Grid();
        _ = root.Children.Add(target);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        var clicks = 0;
        target.Click += (_, _) => clicks++;
        try
        {
            input.PointerPressed(new(1, 1), MouseButton.Left, FormerGesture);
            if (managedReplacement)
            {
                input.PointerPressed(new(1, 1));
            }
            else
            {
                input.PointerPressed(new(1, 1), MouseButton.Left, ReplacementGesture);
            }

            input.PointerCanceled(FormerGesture, releaseMouseCapture: false);
            await Assert.That(target.IsPressed).IsTrue();
            input.PointerReleased(new(1, 1));
            await Assert.That(clicks).IsEqualTo(1);
        }
        finally
        {
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Native generation zero cannot cancel ownership created by a managed callback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NativeLossWithoutGestureDoesNotRetireManagedGesture()
    {
        var target = new Button();
        var root = new Grid();
        _ = root.Children.Add(target);
        Arrange(root);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.PointerPressed(new(1, 1));
            input.PointerCanceled(0, releaseMouseCapture: false);
            await Assert.That(target.IsPressed).IsTrue();
        }
        finally
        {
            input.Deactivate();
        }
    }

    /// <summary>Gives the control a finite hit-testable layout.</summary>
    /// <param name="root">The gesture root.</param>
    private static void Arrange(UIElement root)
    {
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
    }
}
