// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>A Vulkan instance, logical device and graphics queue created for Skia.</summary>
internal sealed unsafe class VulkanDevice : IDisposable
{
    /// <summary>The Vulkan 1.1 version number (VK_MAKE_API_VERSION(0, 1, 1, 0)).</summary>
    private const uint ApiVersion11 = 0x00401000;

    /// <summary>The newest Vulkan version Skia is told it may use (1.3).</summary>
    private const uint ApiVersion13 = 0x00403000;

    /// <summary>The structure type of VkApplicationInfo.</summary>
    private const uint ApplicationInfoType = 0;

    /// <summary>The structure type of VkInstanceCreateInfo.</summary>
    private const uint InstanceCreateInfoType = 1;

    /// <summary>The structure type of VkDeviceQueueCreateInfo.</summary>
    private const uint DeviceQueueCreateInfoType = 2;

    /// <summary>The structure type of VkDeviceCreateInfo.</summary>
    private const uint DeviceCreateInfoType = 3;

    /// <summary>The queue capability bit for graphics work (VK_QUEUE_GRAPHICS_BIT).</summary>
    private const uint GraphicsQueueBit = 1;

    /// <summary>The upper bound on physical devices examined.</summary>
    private const int MaximumDevices = 16;

    /// <summary>The upper bound on queue families examined per device.</summary>
    private const int MaximumFamilies = 32;

    /// <summary>The device type of an unclassified device (VK_PHYSICAL_DEVICE_TYPE_OTHER).</summary>
    private const uint OtherDeviceType = 0;

    /// <summary>The device type of an integrated GPU (VK_PHYSICAL_DEVICE_TYPE_INTEGRATED_GPU).</summary>
    private const uint IntegratedDeviceType = 1;

    /// <summary>The device type of a discrete GPU (VK_PHYSICAL_DEVICE_TYPE_DISCRETE_GPU).</summary>
    private const uint DiscreteDeviceType = 2;

    /// <summary>The device type of a virtual GPU (VK_PHYSICAL_DEVICE_TYPE_VIRTUAL_GPU).</summary>
    private const uint VirtualDeviceType = 3;

    /// <summary>The VkResult for a successful call.</summary>
    private const int Success = 0;

    /// <summary>The VkResult for a call that returned fewer items than exist (VK_INCOMPLETE).</summary>
    private const int Incomplete = 5;

    /// <summary>Whether the object has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="VulkanDevice"/> class.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="physicalDevice">The physical device.</param>
    /// <param name="device">The logical device.</param>
    /// <param name="queue">The graphics queue.</param>
    /// <param name="queueFamily">The graphics queue family index.</param>
    /// <param name="apiVersion">The Vulkan version the device reports.</param>
    /// <param name="name">The device name.</param>
    private VulkanDevice(nint instance, nint physicalDevice, nint device, nint queue, uint queueFamily, uint apiVersion, string name)
    {
        Instance = instance;
        PhysicalDevice = physicalDevice;
        Device = device;
        Queue = queue;
        QueueFamily = queueFamily;
        ApiVersion = apiVersion;
        Name = name;
    }

    /// <summary>Gets the instance handle.</summary>
    internal nint Instance { get; }

    /// <summary>Gets the physical device handle.</summary>
    internal nint PhysicalDevice { get; }

    /// <summary>Gets the logical device handle.</summary>
    internal nint Device { get; }

    /// <summary>Gets the graphics queue handle.</summary>
    internal nint Queue { get; }

    /// <summary>Gets the graphics queue family index.</summary>
    internal uint QueueFamily { get; }

    /// <summary>Gets the Vulkan version Skia may use on this device.</summary>
    internal uint ApiVersion { get; }

    /// <summary>Gets the device name.</summary>
    internal string Name { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnsafeNativeMethods.DestroyDevice(Device, 0);
        UnsafeNativeMethods.DestroyInstance(Instance, 0);
    }

    /// <summary>Creates a device on the best available GPU.</summary>
    /// <param name="allowSoftware">Whether a CPU implementation such as lavapipe may be chosen.</param>
    /// <returns>The device, or null when no suitable Vulkan device exists.</returns>
    internal static VulkanDevice? TryCreate(bool allowSoftware)
    {
        if (!TryCreateInstance(out var instance, out var instanceVersion))
        {
            return null;
        }

        var device = TryCreateOnBestDevice(instance, instanceVersion, allowSoftware);
        if (device is null)
        {
            UnsafeNativeMethods.DestroyInstance(instance, 0);
        }

        return device;
    }

    /// <summary>Resolves a Vulkan function for Skia.</summary>
    /// <param name="name">The function name.</param>
    /// <param name="instance">The instance Skia is asking about, or zero.</param>
    /// <param name="device">The device Skia is asking about, or zero.</param>
    /// <returns>The function address, or zero.</returns>
    internal static nint GetProcedureAddress(string name, nint instance, nint device) =>
        device != 0 ? UnsafeNativeMethods.GetDeviceProcAddr(device, name) : UnsafeNativeMethods.GetInstanceProcAddr(instance, name);

    /// <summary>Creates the Vulkan instance at the newest version the loader supports, up to Vulkan 1.3.</summary>
    /// <param name="instance">Receives the instance.</param>
    /// <param name="instanceVersion">Receives the version the instance was created with.</param>
    /// <returns>Whether the instance was created.</returns>
    private static bool TryCreateInstance(out nint instance, out uint instanceVersion)
    {
        instance = 0;
        instanceVersion = Math.Min(QueryLoaderVersion(), ApiVersion13);
        if (instanceVersion < ApiVersion11)
        {
            return false;
        }

        fixed (byte* applicationName = "RPF"u8)
        {
            ApplicationInfo application = new()
            {
                StructureType = ApplicationInfoType,
                ApplicationName = (nint)applicationName,
                EngineName = (nint)applicationName,
                ApiVersion = instanceVersion,
            };
            InstanceCreateInfo create = new() { StructureType = InstanceCreateInfoType, ApplicationInfo = (nint)(&application) };
            return UnsafeNativeMethods.CreateInstance(&create, 0, out instance) == Success && instance != 0;
        }
    }

    /// <summary>Reads the highest instance version the loader supports.</summary>
    /// <returns>The version, or Vulkan 1.0 when the loader predates the query.</returns>
    private static uint QueryLoaderVersion()
    {
        try
        {
            return UnsafeNativeMethods.EnumerateInstanceVersion(out var version) == Success ? version : 0;
        }
        catch (EntryPointNotFoundException)
        {
            return 0;
        }
    }

    /// <summary>Picks the most capable physical device that has a graphics queue and creates a logical device on it.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="instanceVersion">The version the instance was created with.</param>
    /// <param name="allowSoftware">Whether CPU implementations are eligible.</param>
    /// <returns>The device, or null.</returns>
    private static VulkanDevice? TryCreateOnBestDevice(nint instance, uint instanceVersion, bool allowSoftware)
    {
        uint count = MaximumDevices;
        var devices = stackalloc nint[MaximumDevices];
        var result = UnsafeNativeMethods.EnumeratePhysicalDevices(instance, ref count, devices);
        if (result is not (Success or Incomplete) || count == 0)
        {
            return null;
        }

        var best = -1;
        var bestRank = DeviceRank.Software;
        var bestFamily = 0U;
        for (var index = 0; index < count; index++)
        {
            if (!TryRank(devices[index], out var rank, out var family) || !IsPreferred(rank, allowSoftware, best >= 0, bestRank))
            {
                continue;
            }

            best = index;
            bestRank = rank;
            bestFamily = family;
        }

        return best < 0 ? null : CreateLogicalDevice(instance, instanceVersion, devices[best], bestFamily);
    }

    /// <summary>Decides whether a candidate beats the best device found so far.</summary>
    /// <param name="rank">The candidate rank.</param>
    /// <param name="allowSoftware">Whether CPU implementations are eligible.</param>
    /// <param name="hasBest">Whether a device has already been chosen.</param>
    /// <param name="bestRank">The rank of the chosen device.</param>
    /// <returns>Whether the candidate should replace the chosen device.</returns>
    private static bool IsPreferred(DeviceRank rank, bool allowSoftware, bool hasBest, DeviceRank bestRank) =>
        (allowSoftware || rank != DeviceRank.Software) && (!hasBest || rank < bestRank);

    /// <summary>Ranks a physical device that has a graphics queue family.</summary>
    /// <param name="physicalDevice">The physical device.</param>
    /// <param name="rank">Receives the rank.</param>
    /// <param name="family">Receives the graphics queue family.</param>
    /// <returns>Whether the device can render.</returns>
    private static bool TryRank(nint physicalDevice, out DeviceRank rank, out uint family)
    {
        var properties = stackalloc byte[PhysicalDeviceProperties.NativeSize];
        UnsafeNativeMethods.GetPhysicalDeviceProperties(physicalDevice, (PhysicalDeviceProperties*)properties);
        rank = ((PhysicalDeviceProperties*)properties)->DeviceType switch
        {
            DiscreteDeviceType => DeviceRank.Discrete,
            IntegratedDeviceType => DeviceRank.Integrated,
            VirtualDeviceType => DeviceRank.Virtual,
            OtherDeviceType => DeviceRank.Other,
            _ => DeviceRank.Software,
        };
        return TryFindGraphicsFamily(physicalDevice, out family);
    }

    /// <summary>Finds a queue family that supports graphics.</summary>
    /// <param name="physicalDevice">The physical device.</param>
    /// <param name="family">Receives the family index.</param>
    /// <returns>Whether a graphics family exists.</returns>
    private static bool TryFindGraphicsFamily(nint physicalDevice, out uint family)
    {
        uint count = MaximumFamilies;
        var families = stackalloc QueueFamilyProperties[MaximumFamilies];
        UnsafeNativeMethods.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref count, families);
        for (uint index = 0; index < count; index++)
        {
            if ((families[index].QueueFlags & GraphicsQueueBit) != 0 && families[index].QueueCount != 0)
            {
                family = index;
                return true;
            }
        }

        family = 0;
        return false;
    }

    /// <summary>Creates the logical device with a single graphics queue.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="instanceVersion">The version the instance was created with.</param>
    /// <param name="physicalDevice">The chosen physical device.</param>
    /// <param name="family">The graphics queue family.</param>
    /// <returns>The device, or null when creation failed.</returns>
    private static VulkanDevice? CreateLogicalDevice(nint instance, uint instanceVersion, nint physicalDevice, uint family)
    {
        var priority = 1F;
        DeviceQueueCreateInfo queueInfo = new()
        {
            StructureType = DeviceQueueCreateInfoType,
            QueueFamilyIndex = family,
            QueueCount = 1,
            QueuePriorities = (nint)(&priority),
        };
        DeviceCreateInfo createInfo = new() { StructureType = DeviceCreateInfoType, QueueCreateInfoCount = 1, QueueCreateInfos = (nint)(&queueInfo) };
        if (UnsafeNativeMethods.CreateDevice(physicalDevice, &createInfo, 0, out var device) != Success || device == 0)
        {
            return null;
        }

        UnsafeNativeMethods.GetDeviceQueue(device, family, 0, out var queue);
        var properties = stackalloc byte[PhysicalDeviceProperties.NativeSize];
        UnsafeNativeMethods.GetPhysicalDeviceProperties(physicalDevice, (PhysicalDeviceProperties*)properties);
        var apiVersion = Math.Min(((PhysicalDeviceProperties*)properties)->ApiVersion, instanceVersion);
        var name = Marshal.PtrToStringUTF8((nint)(properties + PhysicalDeviceProperties.NameOffset));
        return new(instance, physicalDevice, device, queue, family, apiVersion, name ?? string.Empty);
    }
}
