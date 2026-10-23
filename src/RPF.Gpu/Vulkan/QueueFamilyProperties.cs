// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>A queue family description (VkQueueFamilyProperties).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct QueueFamilyProperties
{
    /// <summary>Gets or sets the capability flags of the family.</summary>
    internal uint QueueFlags { get; set; }

    /// <summary>Gets or sets the number of queues in the family.</summary>
    internal uint QueueCount { get; set; }

    /// <summary>Gets or sets the valid bits in timestamps.</summary>
    internal uint TimestampValidBits { get; set; }

    /// <summary>Gets or sets the minimum image transfer granularity width.</summary>
    internal uint GranularityWidth { get; set; }

    /// <summary>Gets or sets the minimum image transfer granularity height.</summary>
    internal uint GranularityHeight { get; set; }

    /// <summary>Gets or sets the minimum image transfer granularity depth.</summary>
    internal uint GranularityDepth { get; set; }
}
