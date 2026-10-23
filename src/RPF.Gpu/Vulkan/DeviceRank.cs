// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>Orders physical devices by how well they suit rendering; lower values are preferred.</summary>
internal enum DeviceRank
{
    /// <summary>A discrete GPU.</summary>
    Discrete,

    /// <summary>An integrated GPU.</summary>
    Integrated,

    /// <summary>A virtual GPU.</summary>
    Virtual,

    /// <summary>A device the driver did not classify.</summary>
    Other,

    /// <summary>A CPU implementation.</summary>
    Software,
}
