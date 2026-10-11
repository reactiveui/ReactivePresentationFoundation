// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>One queue family to create queues from (VkDeviceQueueCreateInfo).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct DeviceQueueCreateInfo
{
    /// <summary>Gets or sets the structure type (VK_STRUCTURE_TYPE_DEVICE_QUEUE_CREATE_INFO).</summary>
    internal uint StructureType { get; set; }

    /// <summary>Gets or sets the extension chain; unused.</summary>
    internal nint Next { get; set; }

    /// <summary>Gets or sets the creation flags; zero.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the queue family index.</summary>
    internal uint QueueFamilyIndex { get; set; }

    /// <summary>Gets or sets the number of queues to create.</summary>
    internal uint QueueCount { get; set; }

    /// <summary>Gets or sets the address of the queue priorities, one float per queue.</summary>
    internal nint QueuePriorities { get; set; }
}
