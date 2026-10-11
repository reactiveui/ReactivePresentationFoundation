// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>A native allocation retained independently of session Close/Dispose. Retain/release are thread safe.</summary>
public interface IMediaFrameLease : IDisposable
{
    /// <summary>Gets immutable allocation metadata valid for this lease's lifetime.</summary>
    MediaFrameDescriptor Descriptor { get; }

    /// <summary>Gets the pixel address. The renderer must keep this lease alive until synchronous paint/upload finishes.</summary>
    nint PixelAddress { get; }

    /// <summary>Creates another independently disposable reference; fails after this lease is disposed.</summary>
    /// <returns>A lease over the same immutable allocation.</returns>
    IMediaFrameLease Retain();
}
