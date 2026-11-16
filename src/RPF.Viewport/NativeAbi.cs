// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Viewport;

/// <summary>Validates the fixed version-one native record contract before loading a device.</summary>
internal static class NativeAbi
{
    /// <summary>Defines the native record version.</summary>
    internal const uint Version = 1;

    /// <summary>Defines the native record alignment.</summary>
    internal const int Alignment = 8;

    /// <summary>Defines BGRA pixel bytes.</summary>
    internal const int PixelBytes = 4;

    /// <summary>Defines the native success result.</summary>
    internal const int Ok = 0;

    /// <summary>Defines an unfinished native operation.</summary>
    internal const int Pending = 1;

    /// <summary>Defines the bounded lease-ring busy result.</summary>
    internal const int Busy = -11;

    /// <summary>Defines a lost device result.</summary>
    internal const int DeviceLost = -9;

    /// <summary>Defines a stale generational handle result.</summary>
    internal const int StaleHandle = -4;

    /// <summary>Defines the Vulkan backend mask.</summary>
    internal const uint VulkanBackend = 1;

    /// <summary>Defines the Metal backend mask.</summary>
    internal const uint MetalBackend = 2;

    /// <summary>Defines the Direct3D twelve backend mask.</summary>
    internal const uint Direct3DBackend = 4;

    /// <summary>Defines the backend value reported by the managed software renderer.</summary>
    internal const uint SoftwareBackend = 8;

    /// <summary>Defines the scalar bound used by the native shader contract.</summary>
    internal const double ScalarLimit = 1_000_000;

    /// <summary>Defines the tightly packed vertex size.</summary>
    internal const uint VertexBytes = 32;

    /// <summary>Defines one material layer size.</summary>
    internal const uint LayerBytes = 64;

    /// <summary>Defines the additive material layer record with a brush color.</summary>
    internal const uint ExtendedLayerBytes = 80;

    /// <summary>Defines one instance size.</summary>
    internal const uint InstanceBytes = 176;

    /// <summary>Defines one removed-instance size.</summary>
    internal const uint RemovalBytes = 16;

    /// <summary>Defines one light record size.</summary>
    internal const uint LightBytes = 72;

    /// <summary>Defines the native ContextBytes size.</summary>
    internal const int ContextBytes = 80;

    /// <summary>Defines the native CapabilitiesBytes size.</summary>
    internal const int CapabilitiesBytes = 232;

    /// <summary>Defines the native MeshBytes size.</summary>
    internal const int MeshBytes = 56;

    /// <summary>Defines the native MaterialBytes size.</summary>
    internal const int MaterialBytes = 40;

    /// <summary>Defines the native ViewportBytes size.</summary>
    internal const int ViewportBytes = 56;

    /// <summary>Defines the native CameraBytes size.</summary>
    internal const int CameraBytes = 280;

    /// <summary>Defines the native SceneDeltaBytes size.</summary>
    internal const int SceneDeltaBytes = 56;

    /// <summary>Defines the native LightsBytes size.</summary>
    internal const int LightsBytes = 40;

    /// <summary>Defines the native ImageBytes size.</summary>
    internal const int ImageBytes = 80;

    /// <summary>Defines the native AdapterNameBytes size.</summary>
    internal const int AdapterNameBytes = 128;

    /// <summary>Creates the exact header for an unmanaged record.</summary>
    /// <typeparam name="T">The fixed-width unmanaged record.</typeparam>
    /// <returns>The version and size.</returns>
    internal static NativeHeader Header<T>()
        where T : unmanaged => new() { Version = Version, Size = checked((uint)Unsafe.SizeOf<T>()) };

    /// <summary>Checks version and exact size of a returned native record.</summary>
    /// <typeparam name="T">The fixed-width unmanaged record.</typeparam>
    /// <param name="header">The header.</param>
    internal static void ValidateHeader<T>(NativeHeader header)
        where T : unmanaged
    {
        if (header.Version == Version && header.Size == Unsafe.SizeOf<T>())
        {
            return;
        }

        throw new InvalidOperationException("The viewport native ABI header does not match this adapter.");
    }

    /// <summary>Rejects incompatible processes and packet layouts before native work.</summary>
    internal static void ValidateLayouts()
    {
        if (!BitConverter.IsLittleEndian || IntPtr.Size != Alignment)
        {
            throw new PlatformNotSupportedException("The viewport ABI requires a little-endian 64-bit process.");
        }

        RequireSize<NativeContext>(ContextBytes);
        RequireSize<NativeCapabilities>(CapabilitiesBytes);
        RequireSize<NativeMesh>(MeshBytes);
        RequireSize<ViewportVertex>(checked((int)VertexBytes));
        RequireSize<NativeMaterial>(MaterialBytes);
        RequireSize<NativeMaterialLayer>(checked((int)LayerBytes));
        RequireSize<NativeMaterialLayerExtended>(checked((int)ExtendedLayerBytes));
        RequireSize<NativeViewport>(ViewportBytes);
        RequireSize<NativeCamera>(CameraBytes);
        RequireSize<NativeInstance>(checked((int)InstanceBytes));
        RequireSize<NativeSceneDelta>(SceneDeltaBytes);
        RequireSize<NativeLight>(checked((int)LightBytes));
        RequireSize<NativeLights>(LightsBytes);
        RequireSize<NativeImage>(ImageBytes);
    }

    /// <summary>Checks one managed record against the fixed-width native layout.</summary>
    /// <typeparam name="T">The fixed-width unmanaged record.</typeparam>
    /// <param name="expected">The expected.</param>
    private static void RequireSize<T>(int expected)
        where T : unmanaged
    {
        if (Unsafe.SizeOf<T>() == expected)
        {
            return;
        }

        throw new PlatformNotSupportedException($"The viewport {typeof(T).Name} ABI record has an incompatible size.");
    }
}
