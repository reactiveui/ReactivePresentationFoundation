// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies real Unix event capture independently of sampled button state.</summary>
[NotInParallel]
public sealed class NativeX11InputTests
{
    /// <summary>The capture buffer bounds incidental native focus and pointer packets.</summary>
    private const int CaptureCapacity = 32;

    /// <summary>The native keyboard category.</summary>
    private const uint KeyboardCategory = 1;

    /// <summary>The native pointer category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The pointer press kind.</summary>
    private const uint PointerPressed = 4;

    /// <summary>The pointer release kind.</summary>
    private const uint PointerReleased = 5;

    /// <summary>The committed text kind.</summary>
    private const uint TextCommitted = 3;

    /// <summary>The physical key press kind.</summary>
    private const uint KeyPressed = 1;

    /// <summary>The physical key release kind.</summary>
    private const uint KeyReleased = 2;

    /// <summary>The native left button identity.</summary>
    private const uint LeftButton = 1;

    /// <summary>The stable native identity for X.</summary>
    private const uint XKey = 36;

    /// <summary>The posted gesture coordinate inside the owned window.</summary>
    private const float GestureCoordinate = 20;

    /// <summary>The input steps observed by the capture regression.</summary>
    private enum CaptureStep
    {
        /// <summary>An incidental native notification.</summary>
        None,
        /// <summary>The left button press.</summary>
        PointerDown,
        /// <summary>The left button release.</summary>
        PointerUp,
        /// <summary>The X key press.</summary>
        KeyDown,
        /// <summary>The committed character.</summary>
        Text,
        /// <summary>The X key release.</summary>
        KeyUp,
    }

    /// <summary>Press and release survive one pump with their order relative to text preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SinglePumpPreservesQuickClickAndTextOrder()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_ISOLATED_X11_CAPTURE") != "1")
        {
            Skip.Test("This device-input regression requires an isolated X11 display on Linux.");
            return;
        }

        // Both native scenarios finish synchronously on the same UI owner thread.
        var pointerFirst = new NativeWindowEvent[CaptureCapacity];
        var textFirst = new NativeWindowEvent[CaptureCapacity];
        var pointerCount = SafeNativeMethods.CaptureX11Input(1, pointerFirst, CaptureCapacity);
        var textCount = SafeNativeMethods.CaptureX11Input(0, textFirst, CaptureCapacity);
        await VerifyCapture(pointerFirst, pointerCount, true);
        await VerifyCapture(textFirst, textCount, false);
    }

    /// <summary>Checks the captured native gesture and keyboard sequence.</summary>
    /// <param name="output">The captured packets.</param>
    /// <param name="count">The captured length.</param>
    /// <param name="pointerBeforeText">Whether the gesture precedes text.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyCapture(NativeWindowEvent[] output, int count, bool pointerBeforeText)
    {
        await Assert.That(count).IsGreaterThan(0);
        await Assert.That(count).IsLessThanOrEqualTo(CaptureCapacity);

        var observed = new List<CaptureStep>();
        for (var index = 0; index < count; index++)
        {
            var packet = output[index];
            var step = Decode(packet);
            if (step is CaptureStep.PointerDown or CaptureStep.PointerUp)
            {
                await Assert.That(packet.X).IsEqualTo(GestureCoordinate);
                await Assert.That(packet.Y).IsEqualTo(GestureCoordinate);
            }

            if (step != CaptureStep.None)
            {
                observed.Add(step);
            }
        }

        CaptureStep[] expected = pointerBeforeText
            ? [CaptureStep.PointerDown, CaptureStep.PointerUp, CaptureStep.KeyDown, CaptureStep.Text, CaptureStep.KeyUp]
            : [CaptureStep.KeyDown, CaptureStep.Text, CaptureStep.KeyUp, CaptureStep.PointerDown, CaptureStep.PointerUp];
        await Assert.That(string.Join(",", observed)).IsEqualTo(string.Join(",", expected));
        await Assert.That(observed).IsEquivalentTo(expected, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Identifies input posted by the owned X11 probe.</summary>
    /// <param name="packet">The captured packet.</param>
    /// <returns>The gesture or keyboard step, or an incidental native notification.</returns>
    private static CaptureStep Decode(NativeWindowEvent packet) => packet switch
    {
        { Category: PointerCategory, Button: LeftButton, Kind: PointerPressed } => CaptureStep.PointerDown,
        { Category: PointerCategory, Button: LeftButton, Kind: PointerReleased } => CaptureStep.PointerUp,
        { Category: KeyboardCategory, Key: XKey, Kind: KeyPressed } => CaptureStep.KeyDown,
        { Category: KeyboardCategory, Key: XKey, Kind: KeyReleased } => CaptureStep.KeyUp,
        { Category: KeyboardCategory, Kind: TextCommitted, Scalar: 'x' } => CaptureStep.Text,
        _ => CaptureStep.None,
    };
}
