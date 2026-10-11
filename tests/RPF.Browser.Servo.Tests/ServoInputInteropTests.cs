// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the actual native input boundary and keyboard packet layout.</summary>
public sealed class ServoInputInteropTests
{
    /// <summary>The expected keyboard packet size on supported 64-bit platforms.</summary>
    private const int KeyboardPacketSize = 56;

    /// <summary>The number of unsigned words before the UTF-8 buffers.</summary>
    private const int KeyboardHeaderWords = 6;

    /// <summary>The invalid session handle status.</summary>
    private const int InvalidHandleStatus = -4;

    /// <summary>The modifier mask used to inspect the packet layout.</summary>
    private const uint ModifierMask = 15;

    /// <summary>The numeric keypad DOM location.</summary>
    private const uint KeyLocation = 3;

    /// <summary>The key byte count used to inspect the layout.</summary>
    private const nuint KeyByteLength = 7;

    /// <summary>The code byte count used to inspect the layout.</summary>
    private const nuint CodeByteLength = 11;

    /// <summary>Verifies the unmanaged size, word order, reserved zero, and UTF-8 buffer slots.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardPacketPreservesNativeLayout()
    {
        var (size, header, buffers, keyAddress, codeAddress) = ReadKeyboardLayout();
        await Assert.That(size).IsEqualTo(KeyboardPacketSize);
        await Assert.That(header[0]).IsEqualTo(1U);
        await Assert.That(header[1]).IsEqualTo(ModifierMask);
        await Assert.That(header[2]).IsEqualTo(KeyLocation);
        await Assert.That(header[3]).IsEqualTo(1U);
        await Assert.That(header[4]).IsEqualTo(0U);
        await Assert.That(header[5]).IsEqualTo(0U);
        await Assert.That(buffers[0]).IsEqualTo((nuint)keyAddress);
        await Assert.That(buffers[1]).IsEqualTo(KeyByteLength);
        await Assert.That(buffers[2]).IsEqualTo((nuint)codeAddress);
        await Assert.That(buffers[3]).IsEqualTo(CodeByteLength);
    }

    /// <summary>Verifies every input export rejects nonexistent sessions before accessing borrowed buffers.</summary>
    /// <param name="handle">A nonexistent native session handle.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    [Arguments(0UL)]
    [Arguments(ulong.MaxValue)]
    public async Task InputExportsRejectInvalidHandles(ulong handle)
    {
        var focus = NativeMethods.SetFocus(handle, 1);
        var pointer = NativeMethods.Pointer(handle, 0, 0, 0, 0);
        var wheel = NativeMethods.Wheel(handle, 0, 0, 0, 0, 0);
        int keyboard;
        int composition;
        unsafe
        {
            keyboard = NativeMethods.Keyboard(handle, null);
            composition = NativeMethods.Composition(handle, 0, null, 0);
        }

        await Assert.That(focus).IsEqualTo(InvalidHandleStatus);
        await Assert.That(pointer).IsEqualTo(InvalidHandleStatus);
        await Assert.That(wheel).IsEqualTo(InvalidHandleStatus);
        await Assert.That(keyboard).IsEqualTo(InvalidHandleStatus);
        await Assert.That(composition).IsEqualTo(InvalidHandleStatus);
    }

    /// <summary>Reads packet storage while all stack pointers remain within a synchronous scope.</summary>
    /// <returns>The packet size, copied words and slots, and buffer addresses.</returns>
    private static unsafe (int Size, uint[] Header, nuint[] Buffers, nint KeyAddress, nint CodeAddress) ReadKeyboardLayout()
    {
        byte key = 0;
        byte code = 0;
        NativeKeyboardInput packet = new(new(1, ModifierMask, KeyLocation, 1, 0), &key, KeyByteLength, &code, CodeByteLength);
        var words = (uint*)&packet;
        uint[] header = [words[0], words[1], words[2], words[3], words[4], words[5]];
        var slots = (nuint*)(words + KeyboardHeaderWords);
        nuint[] buffers = [slots[0], slots[1], slots[2], slots[3]];
        return (sizeof(NativeKeyboardInput), header, buffers, (nint)(&key), (nint)(&code));
    }
}
