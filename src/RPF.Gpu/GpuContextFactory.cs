// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Gpu.Direct3D12;
using RPF.Gpu.Metal;
using RPF.Gpu.Vulkan;

namespace RPF.Gpu;

/// <summary>Creates the best available GPU-backed Skia context for the current operating system.</summary>
public static class GpuContextFactory
{
    /// <summary>Tries each graphics API the operating system offers and returns the first that works.</summary>
    /// <param name="allowSoftware">Whether a CPU implementation of the API may be chosen instead of leaving that to Skia's own raster path.</param>
    /// <returns>The context, or <see langword="null"/> when no GPU is available.</returns>
    public static GpuContext? TryCreate(bool allowSoftware)
    {
        if (OperatingSystem.IsWindows())
        {
            return TryCreateDirect3D12(allowSoftware) ?? TryCreateVulkan(allowSoftware);
        }

        return OperatingSystem.IsMacOS() ? TryCreateMetal() ?? TryCreateVulkan(allowSoftware) : TryCreateVulkan(allowSoftware);
    }

    /// <summary>Creates a Skia context over a Direct3D 12 device.</summary>
    /// <param name="allowSoftware">Whether a software adapter such as WARP may be chosen.</param>
    /// <returns>The context, or <see langword="null"/> when Direct3D 12 is missing or has no suitable adapter.</returns>
    public static GpuContext? TryCreateDirect3D12(bool allowSoftware)
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        D3D12Device? device;
        try
        {
            device = D3D12Device.TryCreate(allowSoftware);
        }
        catch (DllNotFoundException)
        {
            return null;
        }

        if (device is null)
        {
            return null;
        }

        var context = CreateDirect3DContext(device);
        if (context is null)
        {
            device.Dispose();
            return null;
        }

        return new(context, GpuApi.Direct3D12, device.Name, device);
    }

    /// <summary>Creates a Skia context over the system default Metal device.</summary>
    /// <returns>The context, or <see langword="null"/> when Metal is unavailable.</returns>
    public static GpuContext? TryCreateMetal()
    {
        if (!OperatingSystem.IsMacOS())
        {
            return null;
        }

        var device = MetalDevice.TryCreate();
        if (device is null)
        {
            return null;
        }

        var context = CreateMetalContext(device);
        if (context is null)
        {
            device.Dispose();
            return null;
        }

        return new(context, GpuApi.Metal, device.Name, device);
    }

    /// <summary>Creates a Skia context over a Vulkan device.</summary>
    /// <param name="allowSoftware">Whether a CPU implementation may be chosen.</param>
    /// <returns>The context, or <see langword="null"/> when Vulkan is missing or has no suitable device.</returns>
    public static GpuContext? TryCreateVulkan(bool allowSoftware)
    {
        VulkanDevice? device;
        try
        {
            device = VulkanDevice.TryCreate(allowSoftware);
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }

        if (device is null)
        {
            return null;
        }

        var context = CreateSkiaContext(device);
        if (context is null)
        {
            device.Dispose();
            return null;
        }

        return new(context, GpuApi.Vulkan, device.Name, device);
    }

    /// <summary>Wraps a Direct3D 12 device in a Skia context.</summary>
    /// <param name="device">The Direct3D 12 device.</param>
    /// <returns>The Skia context, or null when Skia rejects the device.</returns>
    private static GRContext? CreateDirect3DContext(D3D12Device device)
    {
        using GRD3DBackendContext backend = new() { Adapter = device.Adapter, Device = device.Device, Queue = device.Queue };
        return GRContext.CreateDirect3D(backend);
    }

    /// <summary>Wraps a Metal device in a Skia context.</summary>
    /// <param name="device">The Metal device.</param>
    /// <returns>The Skia context, or null when Skia rejects the device.</returns>
    private static GRContext? CreateMetalContext(MetalDevice device)
    {
        using GRMtlBackendContext backend = new() { DeviceHandle = device.Device, QueueHandle = device.Queue };
        return GRContext.CreateMetal(backend);
    }

    /// <summary>Wraps a Vulkan device in a Skia context.</summary>
    /// <param name="device">The Vulkan device.</param>
    /// <returns>The Skia context, or null when Skia rejects the device.</returns>
    private static GRContext? CreateSkiaContext(VulkanDevice device)
    {
        GRVkExtensions extensions = new();
        extensions.Initialize(VulkanDevice.GetProcedureAddress, device.Instance, device.PhysicalDevice, [], []);
        using GRVkBackendContext backend = new()
        {
            VkInstance = device.Instance,
            VkPhysicalDevice = device.PhysicalDevice,
            VkDevice = device.Device,
            VkQueue = device.Queue,
            GraphicsQueueIndex = device.QueueFamily,
            MaxAPIVersion = device.ApiVersion,
            Extensions = extensions,
            GetProcedureAddress = VulkanDevice.GetProcedureAddress,
        };
        return GRContext.CreateVulkan(backend);
    }
}
