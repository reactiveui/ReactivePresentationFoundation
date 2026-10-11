// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optional native support for requesting a top-level window size.</summary>
internal interface INativeWindowResizeBackend
{
    /// <summary>Requests logical outer dimensions; NaN retains the corresponding current dimension.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="width">The outer width or NaN.</param>
    /// <param name="height">The outer height or NaN.</param>
    void SetRequestedSize(ulong handle, double width, double height);
}
