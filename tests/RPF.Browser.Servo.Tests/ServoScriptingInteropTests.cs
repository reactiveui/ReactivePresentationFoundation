// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Checks primitive identity and the actual native scripting ABI boundary.</summary>
public sealed class ServoScriptingInteropTests
{
    /// <summary>The native scripting packet size.</summary>
    private const int PacketSize = 40;

    /// <summary>The invalid native handle status.</summary>
    private const int InvalidHandleStatus = -4;

    /// <summary>A representable numeric value.</summary>
    private const double NumberValue = 42.25;

    /// <summary>A different representable numeric value.</summary>
    private const double NearbyNumberValue = 42.2500000001;

    /// <summary>Verifies the new packet layout and native exports without a mock engine.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScriptAbiHasExpectedLayoutAndRejectsInvalidHandles()
    {
        int packetSize;
        int evaluate;
        int copy;
        unsafe
        {
            packetSize = sizeof(NativeScriptResult);
            evaluate = NativeMethods.Evaluate(0, 1, null, 0);
            copy = NativeMethods.CopyScript(0, 1, null, 0, out _);
        }

        var next = NativeMethods.NextScript(0, 1, PacketSize, out _);
        var abandon = NativeMethods.AbandonScript(0, 1);
        await Assert.That(packetSize).IsEqualTo(PacketSize);
        await Assert.That(evaluate).IsEqualTo(InvalidHandleStatus);
        await Assert.That(copy).IsEqualTo(InvalidHandleStatus);
        await Assert.That(next).IsEqualTo(InvalidHandleStatus);
        await Assert.That(abandon).IsEqualTo(InvalidHandleStatus);
    }

    /// <summary>Verifies that undefined and null remain distinct and mismatched access fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultPrimitiveDistinguishesNullAndRejectsMismatchedAccess()
    {
        ServoScriptValue undefined = default;
        ServoScriptValue nullValue = new(ServoScriptValueKind.Null, false, 0, string.Empty);
        await Assert.That(undefined.Kind).IsEqualTo(ServoScriptValueKind.Undefined);
        await Assert.That(undefined == nullValue).IsFalse();
        await Assert.That(undefined != nullValue).IsTrue();
        await Assert.That(() => undefined.Boolean).Throws<InvalidOperationException>();
        await Assert.That(() => undefined.Number).Throws<InvalidOperationException>();
        await Assert.That(() => undefined.Text).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies exact numeric identity rather than approximate equivalence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericIdentityPreservesDifferencesAndHashConsistency()
    {
        ServoScriptValue number = new(ServoScriptValueKind.Number, false, NumberValue, string.Empty);
        ServoScriptValue nearby = new(ServoScriptValueKind.Number, false, NearbyNumberValue, string.Empty);
        ServoScriptValue positiveZero = new(ServoScriptValueKind.Number, false, 0, string.Empty);
        ServoScriptValue negativeZero = new(ServoScriptValueKind.Number, false, -0.0, string.Empty);
        ServoScriptValue nan = new(ServoScriptValueKind.Number, false, double.NaN, string.Empty);
        await Assert.That(number.Equals(nearby)).IsFalse();
        await Assert.That(positiveZero.Equals(negativeZero)).IsTrue();
        await Assert.That(positiveZero.GetHashCode()).IsEqualTo(negativeZero.GetHashCode());
        await Assert.That(nan.Equals(nan)).IsTrue();
        await Assert.That(BitConverter.DoubleToInt64Bits(negativeZero.Number)).IsEqualTo(long.MinValue);
    }

    /// <summary>Verifies active payload equality and lossless embedded NUL text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrimitiveEqualityUsesActivePayloadAndPreservesText()
    {
        const string TextValue = "hello\0世界";
        ServoScriptValue first = new(ServoScriptValueKind.Text, false, 0, TextValue);
        ServoScriptValue second = new(ServoScriptValueKind.Text, true, NumberValue, TextValue);
        ServoScriptValue boolean = new(ServoScriptValueKind.Boolean, true, 0, string.Empty);
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Text).IsEqualTo(TextValue);
        await Assert.That(boolean.Boolean).IsTrue();
        await Assert.That(boolean.Equals(first)).IsFalse();
        await Assert.That(first.Equals((object)second)).IsTrue();
        await Assert.That(first.Equals((object)TextValue)).IsFalse();
    }
}
