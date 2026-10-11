// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Vulkan;

/// <summary>Declares the Vulkan loader calls used to create a device.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>The logical library name that the resolver maps to the loader of the current operating system.</summary>
    internal const string Library = "rpf-vulkan";

    /// <summary>Registers the loader name resolver for this assembly.</summary>
    static UnsafeNativeMethods() => NativeLibrary.SetDllImportResolver(typeof(UnsafeNativeMethods).Assembly, Resolve);

    /// <summary>Reads the loader's highest supported instance version (vkEnumerateInstanceVersion, Vulkan 1.1 and later).</summary>
    /// <param name="version">Receives the version.</param>
    /// <returns>The VkResult; zero is success.</returns>
    [LibraryImport(Library, EntryPoint = "vkEnumerateInstanceVersion")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int EnumerateInstanceVersion(out uint version);

    /// <summary>Creates an instance (vkCreateInstance).</summary>
    /// <param name="createInfo">The creation parameters.</param>
    /// <param name="allocator">The allocation callbacks; null.</param>
    /// <param name="instance">Receives the instance.</param>
    /// <returns>The VkResult; zero is success.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateInstance")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CreateInstance(InstanceCreateInfo* createInfo, nint allocator, out nint instance);

    /// <summary>Destroys an instance (vkDestroyInstance).</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="allocator">The allocation callbacks; null.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyInstance")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void DestroyInstance(nint instance, nint allocator);

    /// <summary>Lists physical devices (vkEnumeratePhysicalDevices).</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="count">The capacity of <paramref name="devices"/> on input and the device count on output.</param>
    /// <param name="devices">Receives the devices, or null to query the count.</param>
    /// <returns>The VkResult; zero is success.</returns>
    [LibraryImport(Library, EntryPoint = "vkEnumeratePhysicalDevices")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int EnumeratePhysicalDevices(nint instance, ref uint count, nint* devices);

    /// <summary>Reads the properties of a physical device (vkGetPhysicalDeviceProperties).</summary>
    /// <param name="device">The physical device.</param>
    /// <param name="properties">Receives the properties; at least <see cref="PhysicalDeviceProperties.NativeSize"/> bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceProperties")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void GetPhysicalDeviceProperties(nint device, PhysicalDeviceProperties* properties);

    /// <summary>Lists queue families (vkGetPhysicalDeviceQueueFamilyProperties).</summary>
    /// <param name="device">The physical device.</param>
    /// <param name="count">The capacity of <paramref name="families"/> on input and the family count on output.</param>
    /// <param name="families">Receives the families, or null to query the count.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceQueueFamilyProperties")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void GetPhysicalDeviceQueueFamilyProperties(nint device, ref uint count, QueueFamilyProperties* families);

    /// <summary>Creates a logical device (vkCreateDevice).</summary>
    /// <param name="physicalDevice">The physical device.</param>
    /// <param name="createInfo">The creation parameters.</param>
    /// <param name="allocator">The allocation callbacks; null.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>The VkResult; zero is success.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateDevice")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial int CreateDevice(nint physicalDevice, DeviceCreateInfo* createInfo, nint allocator, out nint device);

    /// <summary>Destroys a logical device (vkDestroyDevice).</summary>
    /// <param name="device">The device.</param>
    /// <param name="allocator">The allocation callbacks; null.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyDevice")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void DestroyDevice(nint device, nint allocator);

    /// <summary>Retrieves a queue of a device (vkGetDeviceQueue).</summary>
    /// <param name="device">The device.</param>
    /// <param name="queueFamilyIndex">The queue family.</param>
    /// <param name="queueIndex">The queue within the family.</param>
    /// <param name="queue">Receives the queue.</param>
    [LibraryImport(Library, EntryPoint = "vkGetDeviceQueue")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void GetDeviceQueue(nint device, uint queueFamilyIndex, uint queueIndex, out nint queue);

    /// <summary>Looks up an instance-level or global function (vkGetInstanceProcAddr).</summary>
    /// <param name="instance">The instance, or null for global functions.</param>
    /// <param name="name">The function name.</param>
    /// <returns>The function address, or null.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetInstanceProcAddr", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint GetInstanceProcAddr(nint instance, string name);

    /// <summary>Looks up a device-level function (vkGetDeviceProcAddr).</summary>
    /// <param name="device">The device.</param>
    /// <param name="name">The function name.</param>
    /// <returns>The function address, or null.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetDeviceProcAddr", StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint GetDeviceProcAddr(nint device, string name);

    /// <summary>Maps the logical loader name to the file name used by the current operating system.</summary>
    /// <param name="libraryName">The name declared by the import.</param>
    /// <param name="assembly">The importing assembly.</param>
    /// <param name="searchPath">The requested search path.</param>
    /// <returns>The loaded library, or zero to use default resolution.</returns>
    private static nint Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != Library)
        {
            return 0;
        }

        foreach (var candidate in Candidates())
        {
            if (NativeLibrary.TryLoad(candidate, out var handle))
            {
                return handle;
            }
        }

        return 0;
    }

    /// <summary>Lists the loader file names for the current operating system, most specific first.</summary>
    /// <returns>The candidate file names.</returns>
    private static string[] Candidates()
    {
        if (OperatingSystem.IsWindows())
        {
            return ["vulkan-1.dll"];
        }

        return OperatingSystem.IsMacOS() ? ["libvulkan.1.dylib", "libMoltenVK.dylib"] : ["libvulkan.so.1", "libvulkan.so"];
    }
}
