// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Reports the outcome of attempting direct GPU presentation.</summary>
internal enum NativeGpuFrameStatus
{
    /// <summary>Use the existing presentation path.</summary>
    Unsupported,

    /// <summary>All buffers are busy. Leave the invalidation pending.</summary>
    Busy,

    /// <summary>The frame is ready and committed to the compositor.</summary>
    Presented,
}
