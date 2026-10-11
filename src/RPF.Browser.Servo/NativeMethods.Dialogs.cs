// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the optional script-dialog bridge.</content>
internal static partial class NativeMethods
{
    /// <summary>Sets native dialog handling.</summary>
    /// <param name = "handle">The session.</param>
    /// <param name = "enabled">The Boolean policy.</param>
    /// <returns>The adapter status.</returns>
    internal static int DialogEnable(ulong handle, uint enabled)
    {
        return Engine.Adapter.DialogEnable(handle, enabled);
    }

    /// <summary>Copies a pending owned dialog packet.</summary>
    /// <param name = "handle">The session.</param>
    /// <param name = "request">The responder identifier.</param>
    /// <param name = "buffer">The writable buffer.</param>
    /// <param name = "capacity">The buffer capacity.</param>
    /// <param name = "required">The packet length.</param>
    /// <returns>The adapter status.</returns>
    internal static unsafe int DialogNext(ulong handle, out ulong request, byte* buffer, nuint capacity, out nuint required)
    {
        ulong output1 = default;
        nuint output4 = default;
        var result = Engine.Adapter.DialogNext(handle, &output1, buffer, capacity, &output4);
        request = output1;
        required = output4;
        return result;
    }

    /// <summary>Consumes a dialog responder exactly once.</summary>
    /// <param name = "handle">The session.</param>
    /// <param name = "request">The responder identifier.</param>
    /// <param name = "accepted">The Boolean answer.</param>
    /// <param name = "text">The UTF-8 prompt answer.</param>
    /// <param name = "length">The answer length.</param>
    /// <returns>The adapter status.</returns>
    internal static unsafe int DialogRespond(ulong handle, ulong request, uint accepted, byte* text, nuint length)
    {
        return Engine.Adapter.DialogRespond(handle, request, accepted, text, length);
    }
}
