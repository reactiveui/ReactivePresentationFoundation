// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Runtime.Versioning;
using RPF.Presentation.Native;
using RPF.Presentation.Native.Gdi;

namespace System.Windows.Media.Imaging;

/// <summary>Snapshots installed WIC decoder metadata without retaining an apartment-bound COM object.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class NativeBitmapCodecInfo : BitmapCodecInfo
{
    /// <summary>Bounded UTF-16 scratch space for codec strings.</summary>
    private const int StringBufferSize = 512;

    /// <summary>Factory CreateDecoder slot.</summary>
    private const int CreateDecoderSlot = 7;

    /// <summary>Decoder GetDecoderInfo slot.</summary>
    private const int GetDecoderInfoSlot = 6;

    /// <summary>WIC Author slot.</summary>
    private const int AuthorSlot = 6;

    /// <summary>WIC DeviceManufacturer slot.</summary>
    private const int DeviceManufacturerSlot = 14;

    /// <summary>WIC DeviceModels slot.</summary>
    private const int DeviceModelsSlot = 15;

    /// <summary>WIC FileExtensions slot.</summary>
    private const int FileExtensionsSlot = 17;

    /// <summary>WIC FriendlyName slot.</summary>
    private const int FriendlyNameSlot = 10;

    /// <summary>WIC MimeTypes slot.</summary>
    private const int MimeTypesSlot = 16;

    /// <summary>WIC SpecificationVersion slot.</summary>
    private const int SpecificationVersionSlot = 9;

    /// <summary>WIC SupportsAnimation slot.</summary>
    private const int SupportsAnimationSlot = 18;

    /// <summary>WIC SupportsLossless slot.</summary>
    private const int SupportsLosslessSlot = 20;

    /// <summary>WIC SupportsMultipleFrames slot.</summary>
    private const int SupportsMultipleFramesSlot = 21;

    /// <summary>WIC Version slot.</summary>
    private const int VersionSlot = 8;

    /// <summary>Initializes a new instance of the <see cref="NativeBitmapCodecInfo"/> class.</summary>
    /// <param name="info">The codec interface.</param>
    /// <param name="container">The container identifier.</param>
    private NativeBitmapCodecInfo(nint info, Guid container)
    {
        Author = ReadString(info, AuthorSlot);
        ContainerFormat = container;
        DeviceManufacturer = ReadString(info, DeviceManufacturerSlot);
        DeviceModels = ReadString(info, DeviceModelsSlot);
        FileExtensions = ReadString(info, FileExtensionsSlot);
        FriendlyName = ReadString(info, FriendlyNameSlot);
        MimeTypes = ReadString(info, MimeTypesSlot);
        SpecificationVersion = Version.Parse(ReadString(info, SpecificationVersionSlot));
        SupportsAnimation = ReadBoolean(info, SupportsAnimationSlot);
        SupportsLossless = ReadBoolean(info, SupportsLosslessSlot);
        SupportsMultipleFrames = ReadBoolean(info, SupportsMultipleFramesSlot);
        Version = Version.Parse(ReadString(info, VersionSlot));
    }

    /// <inheritdoc/>
    public override string Author { get; }

    /// <inheritdoc/>
    public override Guid ContainerFormat { get; }

    /// <inheritdoc/>
    public override string DeviceManufacturer { get; }

    /// <inheritdoc/>
    public override string DeviceModels { get; }

    /// <inheritdoc/>
    public override string FileExtensions { get; }

    /// <inheritdoc/>
    public override string FriendlyName { get; }

    /// <inheritdoc/>
    public override string MimeTypes { get; }

    /// <inheritdoc/>
    public override Version SpecificationVersion { get; }

    /// <inheritdoc/>
    public override bool SupportsAnimation { get; }

    /// <inheritdoc/>
    public override bool SupportsLossless { get; }

    /// <inheritdoc/>
    public override bool SupportsMultipleFrames { get; }

    /// <inheritdoc/>
    public override Version Version { get; }

    /// <summary>Reads the installed decoder information, falling back when WIC cannot create the codec.</summary>
    /// <param name="format">Container format.</param>
    /// <returns>A native snapshot or the portable descriptor.</returns>
    internal static BitmapCodecInfo Create(BitmapContainerFormat format)
    {
        var factory = WicCom.CreateFactory(out var apartmentEntered);
        nint decoder = 0;
        nint info = 0;
        try
        {
            if (factory == 0)
            {
                return new BuiltInBitmapCodecInfo(format, false);
            }

            var container = BitmapContainers.GetGuid(format);
            var result = ((delegate* unmanaged[MemberFunction]<nint, Guid*, Guid*, nint*, int>)WicCom.Method(factory, CreateDecoderSlot))(factory, &container, null, &decoder);
            if (result < 0)
            {
                return new BuiltInBitmapCodecInfo(format, false);
            }

            _ = WicCom.Check(((delegate* unmanaged[MemberFunction]<nint, nint*, int>)WicCom.Method(decoder, GetDecoderInfoSlot))(decoder, &info), info);
            return new NativeBitmapCodecInfo(info, container);
        }
        finally
        {
            WicCom.Release(info);
            WicCom.Release(decoder);
            WicCom.Release(factory);
            if (apartmentEntered)
            {
                UnsafeNativeMethods.CoUninitialize();
            }
        }
    }

    /// <summary>Reads a variable length UTF-16 property.</summary>
    /// <param name="info">Codec interface.</param>
    /// <param name="slot">Getter slot.</param>
    /// <returns>The reported string.</returns>
    private static string ReadString(nint info, int slot)
    {
        uint length;
        var method = (delegate* unmanaged[MemberFunction]<nint, uint, char*, uint*, int>)WicCom.Method(info, slot);
        _ = WicCom.Check(method(info, 0, null, &length), info);
        if (length == 0)
        {
            return string.Empty;
        }

        char[]? rented = null;
        Span<char> text = length <= StringBufferSize
            ? stackalloc char[StringBufferSize]
            : rented = ArrayPool<char>.Shared.Rent(checked((int)length));
        try
        {
            fixed (char* buffer = text)
            {
                _ = WicCom.Check(method(info, length, buffer, &length), info);
            }

            return new(text[..(checked((int)length) - 1)]);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    /// <summary>Reads a native BOOL capability.</summary>
    /// <param name="info">Codec interface.</param>
    /// <param name="slot">Getter slot.</param>
    /// <returns>The capability.</returns>
    private static bool ReadBoolean(nint info, int slot)
    {
        int value;
        _ = WicCom.Check(((delegate* unmanaged[MemberFunction]<nint, int*, int>)WicCom.Method(info, slot))(info, &value), info);
        return value != 0;
    }
}
