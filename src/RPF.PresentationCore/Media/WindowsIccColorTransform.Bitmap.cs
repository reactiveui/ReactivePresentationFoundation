// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Media;

/// <summary>Provides the Windows bitmap color-management path.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class WindowsIccColorTransform
{
    /// <summary>Converts straight BGRA pixels between two ICC profiles.</summary>
    /// <param name="sourceProfile">The source ICC profile.</param>
    /// <param name="destinationProfile">The destination ICC profile.</param>
    /// <param name="pixels">The tightly packed source pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The converted pixels, preserving alpha.</returns>
    internal static byte[] ConvertBgra(byte[] sourceProfile, byte[] destinationProfile, byte[] pixels, int width, int height)
    {
        const int BytesPerPixel = 4;
        const int AlphaOffset = 3;
        const uint BgrxQuad = 8;
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows color management is available only on Windows.");
        }

        using var source = OpenProfile(sourceProfile);
        using var destination = OpenProfile(destinationProfile);
        using var transform = CreateTransform(source, destination);
        byte[] output = new byte[pixels.Length];
        uint stride = checked((uint)width * BytesPerPixel);
        fixed (byte* inputPointer = pixels)
        {
            fixed (byte* outputPointer = output)
            {
                if (!TranslateBitmapBits(transform, inputPointer, BgrxQuad, (uint)width, (uint)height, stride, outputPointer, BgrxQuad, stride, 0, 0))
                {
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                }
            }
        }

        for (int index = AlphaOffset; index < output.Length; index += BytesPerPixel)
        {
            output[index] = pixels[index];
        }

        return output;
    }

    [LibraryImport("mscms.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TranslateBitmapBits(
        SafeColorTransformHandle transform, byte* source, uint sourceFormat, uint width, uint height, uint sourceStride,
        byte* destination, uint destinationFormat, uint destinationStride, nint callback, nint callbackData);
}
