// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function table entries that the site, the container and the enumerator share, and the guard that keeps exceptions out of native code.</summary>
internal static class ActiveXThunks
{
    /// <summary>Runs the body of a call on the object behind an interface pointer and answers its <c>HRESULT</c>; a failure becomes <c>E_UNEXPECTED</c>.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="body">The body of the call.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Run<T>(nint self, Func<T, int> body)
        where T : class
    {
        try
        {
            var target = ComCallable.Resolve<T>(self);
            return target is null ? OleConstants.InvalidPointer : body(target);
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>Answers <c>S_OK</c> to a call without arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int Ok0(nint self) => OleConstants.Ok;

    /// <summary>Answers <c>S_OK</c> to a call with one argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="first">The argument.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int Ok1(nint self, nint first) => OleConstants.Ok;

    /// <summary>Answers <c>S_OK</c> to a call with two arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns><c>S_OK</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int Ok2(nint self, nint first, nint second) => OleConstants.Ok;

    /// <summary>Answers <c>E_NOTIMPL</c> to a call without arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int NotImplemented0(nint self) => OleConstants.NotImplemented;

    /// <summary>Answers <c>E_NOTIMPL</c> to a call with one argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="first">The argument.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int NotImplemented1(nint self, nint first) => OleConstants.NotImplemented;

    /// <summary>Answers <c>E_NOTIMPL</c> to a call with three arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <param name="third">The third argument.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int NotImplemented3(nint self, nint first, nint second, nint third) => OleConstants.NotImplemented;

    /// <summary>Answers <c>S_FALSE</c> to a call with two arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="first">The first argument.</param>
    /// <param name="second">The second argument.</param>
    /// <returns><c>S_FALSE</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int False2(nint self, nint first, nint second) => OleConstants.False;

    /// <summary>The <c>IOleInPlaceSite::Scroll</c> call, which answers <c>S_FALSE</c>: the container does not scroll.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="extent">The <c>SIZE</c> to scroll by, passed by value.</param>
    /// <returns><c>S_FALSE</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    internal static int ScrollThunk(nint self, long extent) => OleConstants.False;
}
