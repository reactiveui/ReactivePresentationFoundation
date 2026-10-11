// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides explicit popup policy and owner-thread adoption.</content>
internal static partial class NativeMethods
{
    /// <summary>Changes whether the originating view accepts native popup requests.</summary>
    /// <param name="handle">The owning session handle.</param>
    /// <param name="enabled">One accepts bounded new views; zero denies them.</param>
    /// <returns>The native status.</returns>
    internal static int PopupEnable(ulong handle, uint enabled)
    {
        return Engine.Adapter.PopupEnable(handle, enabled);
    }

    /// <summary>Transfers one already-created child view into a new session.</summary>
    /// <param name="handle">The originating session handle.</param>
    /// <param name="width">The adopted viewport width.</param>
    /// <param name="height">The adopted viewport height.</param>
    /// <param name="child">Receives the independent child session handle.</param>
    /// <returns>One for adoption, zero when empty, or a negative failure.</returns>
    internal static unsafe int PopupTake(ulong handle, uint width, uint height, out ulong child)
    {
        ulong output3 = default;
        var result = Engine.Adapter.PopupTake(handle, width, height, &output3);
        child = output3;
        return result;
    }

    /// <summary>Reads whether the engine has closed the retained view.</summary>
    /// <param name="handle">The session handle.</param>
    /// <returns>One for closed, zero for open, or a negative failure.</returns>
    internal static int IsClosed(ulong handle)
    {
        return Engine.Adapter.IsClosed(handle);
    }
}
