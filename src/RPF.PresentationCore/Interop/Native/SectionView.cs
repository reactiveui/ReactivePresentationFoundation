// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Owns a mapped view of a memory section and releases it when the last bitmap that shares it is collected.</summary>
internal sealed class SectionView
{
    /// <summary>The services that mapped the view.</summary>
    private readonly IInteropNative _native;

    /// <summary>The length that was mapped.</summary>
    private readonly long _length;

    /// <summary>Initializes a new instance of the <see cref="SectionView"/> class.</summary>
    /// <param name="native">The services that mapped the view.</param>
    /// <param name="address">The address of the view.</param>
    /// <param name="length">The length that was mapped.</param>
    internal SectionView(IInteropNative native, IntPtr address, long length)
    {
        _native = native;
        Address = address;
        _length = length;
    }

    /// <summary>Finalizes an instance of the <see cref="SectionView"/> class.</summary>
    ~SectionView() => _native.UnmapSection(Address, _length);

    /// <summary>Gets the address of the view.</summary>
    internal IntPtr Address { get; }
}
