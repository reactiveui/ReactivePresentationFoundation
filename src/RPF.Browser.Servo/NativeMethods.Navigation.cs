// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>Declares the optional navigation and resize calls in the experimental adapter ABI.</summary>
internal static partial class NativeMethods
{
    /// <summary>Submits native document POST bytes and headers.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="uri">The destination bytes.</param>
    /// <param name="uriLength">The destination byte count.</param>
    /// <param name="headers">The header bytes.</param>
    /// <param name="headersLength">The header byte count.</param>
    /// <param name="body">The owned request body bytes.</param>
    /// <param name="bodyLength">The request body byte count.</param>
    /// <returns>The native status.</returns>
    internal static unsafe int LoadRequest(ulong handle, byte* uri, nuint uriLength, byte* headers, nuint headersLength, byte* body, nuint bodyLength)
    {
        return Engine.Adapter.LoadRequest(handle, uri, uriLength, headers, headersLength, body, bodyLength);
    }

    /// <summary>Reloads native load data with cache bypass.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>The native status.</returns>
    internal static int ReloadNoCache(ulong handle)
    {
        return Engine.Adapter.ReloadNoCache(handle);
    }

    /// <summary>Enables held navigation policy requests for a frontend backend.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>The native status.</returns>
    internal static int NavigationEnable(ulong handle)
    {
        return Engine.Adapter.NavigationEnable(handle);
    }

    /// <summary>Submits request headers to the engine.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="uri">The destination UTF-8 bytes.</param>
    /// <param name="uriLength">The destination byte count.</param>
    /// <param name="headers">The header UTF-8 bytes.</param>
    /// <param name="headersLength">The header byte count.</param>
    /// <returns>The native status.</returns>
    internal static unsafe int LoadHeaders(ulong handle, byte* uri, nuint uriLength, byte* headers, nuint headersLength)
    {
        return Engine.Adapter.LoadHeaders(handle, uri, uriLength, headers, headersLength);
    }

    /// <summary>Copies an ordered native navigation notice.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="kind">Receives the notice kind.</param>
    /// <param name="id">Receives the held request identifier.</param>
    /// <param name="buffer">The optional output buffer.</param>
    /// <param name="capacity">The output buffer capacity.</param>
    /// <param name="required">Receives the text byte count.</param>
    /// <returns>The native status.</returns>
    internal static unsafe int NavigationNext(ulong handle, out uint kind, out ulong id, byte* buffer, nuint capacity, out nuint required)
    {
        uint output1 = default;
        ulong output2 = default;
        nuint output5 = default;
        var result = Engine.Adapter.NavigationNext(handle, &output1, &output2, buffer, capacity, &output5);
        kind = output1;
        id = output2;
        required = output5;
        return result;
    }

    /// <summary>Settles a held engine policy request.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="id">The held request identifier.</param>
    /// <param name="allow">One permits the navigation; zero denies it.</param>
    /// <returns>The native status.</returns>
    internal static int NavigationRespond(ulong handle, ulong id, uint allow)
    {
        return Engine.Adapter.NavigationRespond(handle, id, allow);
    }

    /// <summary>Releases the current thread's runtimes after all views close.</summary>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static int ShutdownThread()
    {
        return Engine.Adapter.ShutdownThread();
    }

    /// <summary>Calls rpf_servo_resize.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="width">The physical pixel width.</param>
    /// <param name="height">The physical pixel height.</param>
    /// <param name="deviceScale">The device scale factor.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static int Resize(ulong handle, uint width, uint height, float deviceScale)
    {
        return Engine.Adapter.Resize(handle, width, height, deviceScale);
    }

    /// <summary>Calls rpf_servo_history_flags.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="flags">Receives bit zero for back and bit one for forward.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static unsafe int HistoryFlags(ulong handle, out uint flags)
    {
        uint output1 = default;
        var result = Engine.Adapter.HistoryFlags(handle, &output1);
        flags = output1;
        return result;
    }

    /// <summary>Calls rpf_servo_traverse.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="direction">-1 to go back, or +1 to go forward.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static int Traverse(ulong handle, int direction)
    {
        return Engine.Adapter.Traverse(handle, direction);
    }

    /// <summary>Calls rpf_servo_reload.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static int Reload(ulong handle)
    {
        return Engine.Adapter.Reload(handle);
    }

    /// <summary>Calls rpf_servo_current_url.</summary>
    /// <param name="handle">The native session handle.</param>
    /// <param name="destination">The optional destination buffer.</param>
    /// <param name="capacity">The destination capacity in bytes.</param>
    /// <param name="required">Receives the required UTF-8 byte count without a terminator.</param>
    /// <returns>Zero on success, or a negative ABI status.</returns>
    internal static unsafe int CurrentUrl(ulong handle, byte* destination, nuint capacity, out nuint required)
    {
        nuint output3 = default;
        var result = Engine.Adapter.CurrentUrl(handle, destination, capacity, &output3);
        required = output3;
        return result;
    }
}
