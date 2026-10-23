// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>Application identity passed when creating an instance (VkApplicationInfo).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct ApplicationInfo
{
    /// <summary>Gets or sets the structure type (VK_STRUCTURE_TYPE_APPLICATION_INFO).</summary>
    internal uint StructureType { get; set; }

    /// <summary>Gets or sets the extension chain; unused.</summary>
    internal nint Next { get; set; }

    /// <summary>Gets or sets the address of the NUL-terminated application name.</summary>
    internal nint ApplicationName { get; set; }

    /// <summary>Gets or sets the application version.</summary>
    internal uint ApplicationVersion { get; set; }

    /// <summary>Gets or sets the address of the NUL-terminated engine name.</summary>
    internal nint EngineName { get; set; }

    /// <summary>Gets or sets the engine version.</summary>
    internal uint EngineVersion { get; set; }

    /// <summary>Gets or sets the Vulkan version the application targets.</summary>
    internal uint ApiVersion { get; set; }
}
