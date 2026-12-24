// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using System.Windows.Media;

namespace RPF.Presentation.Native;

/// <summary>Converts the colors of a bitmap between two ICC profiles with the color management of Windows, which is what WPF uses, so that the pixels equal those of WPF.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class WicColorTransform
{
    /// <summary>The slot of <c>CreateColorContext</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateColorContextSlot = 15;

    /// <summary>The slot of <c>CreateColorTransformer</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateColorTransformerSlot = 16;

    /// <summary>The slot of <c>CreateBitmapFromMemory</c> in <c>IWICImagingFactory</c>.</summary>
    private const int CreateBitmapFromMemorySlot = 20;

    /// <summary>The slot of <c>CopyPixels</c> in <c>IWICBitmapSource</c>.</summary>
    private const int CopyPixelsSlot = 7;

    /// <summary>The slot of <c>InitializeFromMemory</c> in <c>IWICColorContext</c>.</summary>
    private const int InitializeFromMemorySlot = 4;

    /// <summary>The slot of <c>Initialize</c> in <c>IWICColorTransform</c>.</summary>
    private const int InitializeSlot = 8;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The WIC three-channel packed BGR format.</summary>
    private static readonly Guid Bgr24 = new("6fddc324-4e03-4bfe-b185-3d77768dc90c");

    /// <summary>The WIC padded BGR format.</summary>
    private static readonly Guid Bgr32 = new("6fddc324-4e03-4bfe-b185-3d77768dc90e");

    /// <summary>The <c>GUID_WICPixelFormat32bppBGRA</c> format.</summary>
    private static readonly Guid Bgra = new("6fddc324-4e03-4bfe-b185-3d77768dc90f");

    /// <summary>The WIC premultiplied destination preserves channel precision until after alpha scaling.</summary>
    private static readonly Guid Pbgra = new("6fddc324-4e03-4bfe-b185-3d77768dc910");

    /// <summary>Converts packed BGR or straight BGRA pixels from one profile to another.</summary>
    /// <param name="sourceProfile">The ICC profile of the source.</param>
    /// <param name="destinationProfile">The ICC profile of the destination.</param>
    /// <param name="pixels">The tightly packed pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="formats">The input and output pixel layouts.</param>
    /// <param name="result">Receives the converted pixels.</param>
    /// <returns>Whether Windows converted the pixels; false when the component is not available or refuses the profiles, so that the caller converts them itself.</returns>
    internal static bool TryConvert(byte[] sourceProfile, byte[] destinationProfile, byte[] pixels, int width, int height, (PixelFormat Source, PixelFormat Target) formats, out byte[] result)
    {
        result = [];
        var factory = WicCom.CreateFactory(out bool apartmentEntered);

        nint bitmap = 0;
        nint sourceContext = 0;
        nint destinationContext = 0;
        nint transform = 0;
        try
        {
            if (factory == 0)
            {
                return false;
            }

            var stride = pixels.Length / height;
            var input = NativeFormat(formats.Source);
            fixed (byte* first = pixels)
            {
                var create = (delegate* unmanaged[MemberFunction]<nint, uint, uint, Guid*, uint, uint, byte*, nint*, int>)WicCom.Method(factory, CreateBitmapFromMemorySlot);
                if (create(factory, (uint)width, (uint)height, &input, (uint)stride, (uint)pixels.Length, first, &bitmap) < 0)
                {
                    return false;
                }

                if (!TryContext(factory, sourceProfile, out sourceContext) || !TryContext(factory, destinationProfile, out destinationContext))
                {
                    return false;
                }

                var factoryCreate = (delegate* unmanaged[MemberFunction]<nint, nint*, int>)WicCom.Method(factory, CreateColorTransformerSlot);
                if (factoryCreate(factory, &transform) < 0)
                {
                    return false;
                }

                var initialize = (delegate* unmanaged[MemberFunction]<nint, nint, nint, nint, Guid*, int>)WicCom.Method(transform, InitializeSlot);
                Guid destinationFormat = NativeFormat(formats.Target);
                if (initialize(transform, bitmap, sourceContext, destinationContext, &destinationFormat) < 0)
                {
                    return false;
                }
            }

            var outputStride = checked(width * formats.Target.BitsPerPixel / BitsPerByte);
            return TryCopy(transform, outputStride, checked(outputStride * height), out result);
        }
        finally
        {
            WicCom.Release(transform);
            WicCom.Release(destinationContext);
            WicCom.Release(sourceContext);
            WicCom.Release(bitmap);
            WicCom.Release(factory);
            if (apartmentEntered)
            {
                Gdi.UnsafeNativeMethods.CoUninitialize();
            }
        }
    }

    /// <summary>Copies a transformed bitmap into a tightly packed destination.</summary>
    /// <param name="transform">The initialized WIC transform.</param>
    /// <param name="stride">Bytes per row.</param>
    /// <param name="length">Destination size in bytes.</param>
    /// <param name="result">The converted pixels on success.</param>
    /// <returns>Whether the transform supplied pixels.</returns>
    private static bool TryCopy(nint transform, int stride, int length, out byte[] result)
    {
        result = [];
        var converted = new byte[length];
        fixed (byte* destination = converted)
        {
            var copy = (delegate* unmanaged[MemberFunction]<nint, nint, uint, uint, byte*, int>)WicCom.Method(transform, CopyPixelsSlot);
            if (copy(transform, 0, (uint)stride, (uint)converted.Length, destination) < 0)
            {
                return false;
            }
        }

        result = converted;
        return true;
    }

    /// <summary>Maps the supported byte layouts to WIC pixel formats.</summary>
    /// <param name="format">The pixel layout.</param>
    /// <returns>The WIC format identifier.</returns>
    private static Guid NativeFormat(PixelFormat format) => format.Id switch
    {
        PixelFormatId.Bgr24 => Bgr24,
        PixelFormatId.Bgr32 => Bgr32,
        PixelFormatId.Pbgra32 => Pbgra,
        _ => Bgra,
    };

    /// <summary>Creates a color context from the bytes of a profile.</summary>
    /// <param name="factory">The imaging factory.</param>
    /// <param name="profile">The profile.</param>
    /// <param name="context">Receives the context.</param>
    /// <returns>Whether the context was created.</returns>
    private static bool TryContext(nint factory, byte[] profile, out nint context)
    {
        context = 0;
        nint created = 0;
        var factoryCreate = (delegate* unmanaged[MemberFunction]<nint, nint*, int>)WicCom.Method(factory, CreateColorContextSlot);
        if (factoryCreate(factory, &created) < 0)
        {
            return false;
        }

        context = created;
        fixed (byte* bytes = profile)
        {
            var initialize = (delegate* unmanaged[MemberFunction]<nint, byte*, uint, int>)WicCom.Method(created, InitializeFromMemorySlot);
            return initialize(created, bytes, (uint)profile.Length) >= 0;
        }
    }
}
