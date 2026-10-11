// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Calls the native committed text exports.</content>
internal static partial class NativeMethods
{
    /// <summary>Forwards a keyboard packet whose character insertion arrives separately.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="packet">The borrowed keyboard packet.</param>
    /// <param name="stroke">The nonzero correlation identifier.</param>
    /// <returns>The native status.</returns>
    internal static unsafe int ExternalKeyboard(ulong handle, NativeKeyboardInput* packet, ulong stroke)
    {
        return Engine.Adapter.ExternalKeyboard(handle, packet, stroke);
    }

    /// <summary>Forwards committed text independently of composition.</summary>
    /// <param name="handle">The session handle.</param>
    /// <param name="stroke">The correlation identifier, or zero for standalone text.</param>
    /// <param name="text">The borrowed UTF-8 bytes.</param>
    /// <param name="length">The byte count.</param>
    /// <returns>The native status.</returns>
    internal static unsafe int CommitText(ulong handle, ulong stroke, byte* text, nuint length)
    {
        return Engine.Adapter.CommitText(handle, stroke, text, length);
    }

    /// <summary>Clears outstanding text correlation.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>The native status.</returns>
    internal static int ClearText(ulong handle)
    {
        return Engine.Adapter.ClearText(handle);
    }
}
