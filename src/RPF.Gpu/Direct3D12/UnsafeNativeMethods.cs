// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Direct3D12;

/// <summary>Declares the DXGI and Direct3D 12 entry points used to create a device.</summary>
internal static partial class UnsafeNativeMethods
{
    /// <summary>Creates a DXGI factory (CreateDXGIFactory1).</summary>
    /// <param name="interfaceId">The IID of IDXGIFactory1.</param>
    /// <param name="factory">Receives the factory.</param>
    /// <returns>The HRESULT; negative values are failures.</returns>
    [LibraryImport("dxgi.dll", EntryPoint = "CreateDXGIFactory1")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CreateDxgiFactory(in Guid interfaceId, out nint factory);

    /// <summary>Creates a Direct3D 12 device on an adapter (D3D12CreateDevice).</summary>
    /// <param name="adapter">The adapter, as an IUnknown pointer.</param>
    /// <param name="minimumFeatureLevel">The lowest D3D_FEATURE_LEVEL the device must support.</param>
    /// <param name="interfaceId">The IID of ID3D12Device.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>The HRESULT; negative values are failures.</returns>
    [LibraryImport("d3d12.dll", EntryPoint = "D3D12CreateDevice")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CreateDevice(nint adapter, int minimumFeatureLevel, in Guid interfaceId, out nint device);
}
