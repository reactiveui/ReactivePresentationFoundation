// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>Logical device creation parameters (VkDeviceCreateInfo).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct DeviceCreateInfo
{
    /// <summary>Gets or sets the structure type (VK_STRUCTURE_TYPE_DEVICE_CREATE_INFO).</summary>
    internal uint StructureType { get; set; }

    /// <summary>Gets or sets the extension chain; unused.</summary>
    internal nint Next { get; set; }

    /// <summary>Gets or sets the creation flags; zero.</summary>
    internal uint Flags { get; set; }

    /// <summary>Gets or sets the number of queue descriptions.</summary>
    internal uint QueueCreateInfoCount { get; set; }

    /// <summary>Gets or sets the address of the queue descriptions.</summary>
    internal nint QueueCreateInfos { get; set; }

    /// <summary>Gets or sets the enabled layer count.</summary>
    internal uint EnabledLayerCount { get; set; }

    /// <summary>Gets or sets the address of the enabled layer names.</summary>
    internal nint EnabledLayerNames { get; set; }

    /// <summary>Gets or sets the enabled extension count.</summary>
    internal uint EnabledExtensionCount { get; set; }

    /// <summary>Gets or sets the address of the enabled extension names.</summary>
    internal nint EnabledExtensionNames { get; set; }

    /// <summary>Gets or sets the address of the enabled core features; zero for none.</summary>
    internal nint EnabledFeatures { get; set; }
}
