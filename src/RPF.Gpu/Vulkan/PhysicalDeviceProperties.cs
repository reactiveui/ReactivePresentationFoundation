// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>The fixed-size head of VkPhysicalDeviceProperties, which holds everything the selection needs.</summary>
[StructLayout(LayoutKind.Sequential, Size = NativeSize)]
internal record struct PhysicalDeviceProperties
{
    /// <summary>The size of the native structure in bytes; the buffer must be at least this large.</summary>
    internal const int NativeSize = 824;

    /// <summary>The byte offset of the NUL-terminated device name, which follows the five integer fields.</summary>
    internal const int NameOffset = 20;

    /// <summary>Gets or sets the highest Vulkan version the device supports.</summary>
    internal uint ApiVersion { get; set; }

    /// <summary>Gets or sets the driver version.</summary>
    internal uint DriverVersion { get; set; }

    /// <summary>Gets or sets the vendor identifier.</summary>
    internal uint VendorId { get; set; }

    /// <summary>Gets or sets the device identifier.</summary>
    internal uint DeviceId { get; set; }

    /// <summary>Gets or sets the device type (other, integrated, discrete, virtual, CPU).</summary>
    internal uint DeviceType { get; set; }
}
