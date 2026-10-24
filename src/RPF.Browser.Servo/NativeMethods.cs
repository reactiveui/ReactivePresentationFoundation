// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Composes the managed bridge with the external Servo engine.</summary>
internal static partial class NativeMethods
{
    /// <summary>Gets the bridge packet ABI version.</summary>
    internal static uint AbiVersion => Engine.Adapter.AbiVersion;

    /// <summary>Calls rpf_servo_event_size.</summary>
    /// <returns>The native result.</returns>
    internal static uint EventSize()
    {
        return Engine.Adapter.EventSize();
    }

    /// <summary>Calls rpf_servo_open.</summary>
    /// <param name="path">The path value.</param>
    /// <param name="length">The length value.</param>
    /// <param name="width">The width value.</param>
    /// <param name="height">The height value.</param>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    internal static unsafe int Open(byte* path, nuint length, uint width, uint height, out ulong handle)
    {
        ulong output4 = default;
        var result = Engine.Adapter.Open(path, length, width, height, &output4);
        handle = output4;
        return result;
    }

    /// <summary>Calls rpf_servo_close.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    internal static int Close(ulong handle)
    {
        return Engine.Adapter.Close(handle);
    }

    /// <summary>Calls rpf_servo_load.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="url">The url value.</param>
    /// <param name="length">The length value.</param>
    /// <returns>The native result.</returns>
    internal static unsafe int Load(ulong handle, byte* url, nuint length)
    {
        return Engine.Adapter.Load(handle, url, length);
    }

    /// <summary>Calls rpf_servo_pump.</summary>
    /// <param name="handle">The handle value.</param>
    /// <returns>The native result.</returns>
    internal static int Pump(ulong handle)
    {
        return Engine.Adapter.Pump(handle);
    }

    /// <summary>Calls rpf_servo_next_event.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="version">The version value.</param>
    /// <param name="size">The size value.</param>
    /// <param name="packet">The packet value.</param>
    /// <returns>The native result.</returns>
    internal static unsafe int NextEvent(ulong handle, uint version, uint size, out NativeEvent packet)
    {
        NativeEvent output3 = default;
        var result = Engine.Adapter.NextEvent(handle, version, size, (Engine.Adapter.Event*)&output3);
        packet = output3;
        return result;
    }

    /// <summary>Calls rpf_servo_copy_frame.</summary>
    /// <param name="handle">The handle value.</param>
    /// <param name="destination">The destination value.</param>
    /// <param name="capacity">The capacity value.</param>
    /// <param name="written">The written value.</param>
    /// <returns>The native result.</returns>
    internal static unsafe int CopyFrame(ulong handle, byte* destination, nuint capacity, out nuint written)
    {
        nuint output3 = default;
        var result = Engine.Adapter.CopyFrame(handle, destination, capacity, &output3);
        written = output3;
        return result;
    }

    /// <summary>Calls rpf_servo_last_error.</summary>
    /// <param name="destination">The destination value.</param>
    /// <param name="capacity">The capacity value.</param>
    /// <returns>The native result.</returns>
    internal static unsafe nuint LastError(byte* destination, nuint capacity)
    {
        return Engine.Adapter.LastError(destination, capacity);
    }
}
