// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu.Direct3D12;

/// <summary>A Direct3D 12 device with a direct command queue, created for Skia.</summary>
internal sealed unsafe class D3D12Device : IDisposable
{
    /// <summary>The virtual table slot of IDXGIFactory1::EnumAdapters1.</summary>
    private const int EnumAdapters1Slot = 12;

    /// <summary>The virtual table slot of IDXGIAdapter1::GetDesc1.</summary>
    private const int GetDesc1Slot = 10;

    /// <summary>The virtual table slot of ID3D12Device::CreateCommandQueue.</summary>
    private const int CreateCommandQueueSlot = 8;

    /// <summary>The D3D_FEATURE_LEVEL_11_0 value that Direct3D 12 requires at least.</summary>
    private const int FeatureLevel11 = 0xB000;

    /// <summary>The HRESULT DXGI_ERROR_NOT_FOUND that ends adapter enumeration.</summary>
    private const int NotFound = unchecked((int)0x887A0002);

    /// <summary>The DXGI_ADAPTER_FLAG_SOFTWARE bit that marks WARP and other software adapters.</summary>
    private const uint SoftwareAdapterFlag = 2;

    /// <summary>The upper bound on adapters examined.</summary>
    private const int MaximumAdapters = 16;

    /// <summary>The number of UTF-16 characters in the adapter description.</summary>
    private const int DescriptionLength = 128;

    /// <summary>The size of DXGI_ADAPTER_DESC1 in bytes on 64-bit and 32-bit targets, whichever is larger.</summary>
    private const int AdapterDescriptionSize = 320;

    /// <summary>The bytes of the UTF-16 description, the four 32-bit identifiers and the LUID that surround the three size_t fields.</summary>
    private const int FixedFieldBytes = 256 + 16 + 8;

    /// <summary>The number of size_t memory fields between the identifiers and the LUID.</summary>
    private const int MemoryFieldCount = 3;

    /// <summary>The D3D12_COMMAND_LIST_TYPE_DIRECT value.</summary>
    private const int DirectCommandList = 0;

    /// <summary>The size of D3D12_COMMAND_QUEUE_DESC in bytes.</summary>
    private const int QueueDescriptionSize = 16;

    /// <summary>The IID of IDXGIFactory1.</summary>
    private static readonly Guid FactoryId = new("770aae78-f26f-4dba-a829-253c83d1b387");

    /// <summary>The IID of ID3D12Device.</summary>
    private static readonly Guid DeviceId = new("189819f1-1db6-4b57-be54-1821339b85f7");

    /// <summary>The IID of ID3D12CommandQueue.</summary>
    private static readonly Guid QueueId = new("0ec870a6-5d7e-4c22-8cfc-5baae07616ed");

    /// <summary>The DXGI factory kept alive while the device exists.</summary>
    private readonly ComHandle _factory;

    /// <summary>The adapter the device was created on.</summary>
    private readonly ComHandle _adapter;

    /// <summary>The device.</summary>
    private readonly ComHandle _device;

    /// <summary>The direct command queue.</summary>
    private readonly ComHandle _queue;

    /// <summary>Initializes a new instance of the <see cref="D3D12Device"/> class.</summary>
    /// <param name="factory">The DXGI factory.</param>
    /// <param name="adapter">The adapter.</param>
    /// <param name="device">The device.</param>
    /// <param name="queue">The direct command queue.</param>
    /// <param name="name">The adapter name.</param>
    private D3D12Device(ComHandle factory, ComHandle adapter, ComHandle device, ComHandle queue, string name)
    {
        _factory = factory;
        _adapter = adapter;
        _device = device;
        _queue = queue;
        Name = name;
    }

    /// <summary>Gets the adapter (IDXGIAdapter1) pointer.</summary>
    internal nint Adapter => _adapter.Pointer;

    /// <summary>Gets the device (ID3D12Device) pointer.</summary>
    internal nint Device => _device.Pointer;

    /// <summary>Gets the direct command queue (ID3D12CommandQueue) pointer.</summary>
    internal nint Queue => _queue.Pointer;

    /// <summary>Gets the adapter description.</summary>
    internal string Name { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _queue.Dispose();
        _device.Dispose();
        _adapter.Dispose();
        _factory.Dispose();
    }

    /// <summary>Creates a device on the first hardware adapter that supports Direct3D 12.</summary>
    /// <param name="allowSoftware">Whether a software adapter such as WARP may be used.</param>
    /// <returns>The device, or null when none is available.</returns>
    internal static D3D12Device? TryCreate(bool allowSoftware)
    {
        if (UnsafeNativeMethods.CreateDxgiFactory(FactoryId, out var factoryPointer) < 0 || factoryPointer == 0)
        {
            return null;
        }

        ComHandle factory = new(factoryPointer);
        for (uint index = 0; index < MaximumAdapters; index++)
        {
            var enumerate = (delegate* unmanaged[MemberFunction]<nint, uint, nint*, int>)ComObject.Slot(factoryPointer, EnumAdapters1Slot);
            nint adapterPointer;
            var result = enumerate(factoryPointer, index, &adapterPointer);
            if (result == NotFound || result < 0)
            {
                break;
            }

            ComHandle adapter = new(adapterPointer);
            var device = TryCreateOnAdapter(factory, adapter, allowSoftware);
            if (device is not null)
            {
                return device;
            }

            adapter.Dispose();
        }

        factory.Dispose();
        return null;
    }

    /// <summary>Creates the device and queue on an adapter.</summary>
    /// <param name="factory">The DXGI factory.</param>
    /// <param name="adapter">The adapter.</param>
    /// <param name="allowSoftware">Whether a software adapter may be used.</param>
    /// <returns>The device, or null when the adapter is unsuitable.</returns>
    private static D3D12Device? TryCreateOnAdapter(ComHandle factory, ComHandle adapter, bool allowSoftware)
    {
        var adapterPointer = adapter.Pointer;
        var description = stackalloc byte[AdapterDescriptionSize];
        var getDescription = (delegate* unmanaged[MemberFunction]<nint, byte*, int>)ComObject.Slot(adapterPointer, GetDesc1Slot);
        if (getDescription(adapterPointer, description) < 0)
        {
            return null;
        }

        var isSoftware = (*(uint*)(description + FixedFieldBytes + (MemoryFieldCount * sizeof(nint))) & SoftwareAdapterFlag) != 0;
        if ((isSoftware && !allowSoftware) || UnsafeNativeMethods.CreateDevice(adapterPointer, FeatureLevel11, DeviceId, out var devicePointer) < 0)
        {
            return null;
        }

        ComHandle device = new(devicePointer);
        var queuePointer = CreateQueue(devicePointer);
        if (queuePointer == 0)
        {
            device.Dispose();
            return null;
        }

        var name = new string((char*)description, 0, DescriptionLength).TrimEnd('\0');
        return new(factory, adapter, device, new ComHandle(queuePointer), name);
    }

    /// <summary>Creates the direct command queue Skia submits to.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The queue, or zero on failure.</returns>
    private static nint CreateQueue(nint device)
    {
        var queueDescription = stackalloc byte[QueueDescriptionSize];
        new Span<byte>(queueDescription, QueueDescriptionSize).Clear();
        *(int*)queueDescription = DirectCommandList;
        var create = (delegate* unmanaged[MemberFunction]<nint, byte*, Guid*, nint*, int>)ComObject.Slot(device, CreateCommandQueueSlot);
        nint queue;
        var interfaceId = QueueId;
        return create(device, queueDescription, &interfaceId, &queue) < 0 ? 0 : queue;
    }
}
