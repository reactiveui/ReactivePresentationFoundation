// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace System.Windows.Media;

/// <summary>Converts three-channel ICC colors using the Windows color management system.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class WindowsIccColorTransform
{
    /// <summary>The Windows identifier for the sRGB color space.</summary>
    private const uint SrgbColorSpace = 0x73524742;

    /// <summary>The ICM color type for three 16-bit channels.</summary>
    private const uint ColorThreeChannel = 6;

    /// <summary>The number of profiles in an ICM transform.</summary>
    private const uint TransformProfileCount = 2;

    /// <summary>The profile type for data held in memory.</summary>
    private const uint ProfileMemoryBuffer = 2;

    /// <summary>The creation mode for opening an existing color profile.</summary>
    private const uint OpenExisting = 3;

    /// <summary>The maximum 16-bit channel value.</summary>
    private const float ChannelMaximum = 65_535F;

    /// <summary>The divisor used by WPF for ICM output channels.</summary>
    private const float ChannelDivisor = 65_536F;

    /// <summary>Converts a color in the supplied profile to the system sRGB profile.</summary>
    /// <param name="profile">The source ICC profile bytes.</param>
    /// <param name="r">The first source channel.</param>
    /// <param name="g">The second source channel.</param>
    /// <param name="b">The third source channel.</param>
    /// <returns>The normalized sRGB channels.</returns>
    internal static (float R, float G, float B) Convert(byte[] profile, float r, float g, float b) =>
        Transform(profile, r, g, b, reverse: false);

    /// <summary>Converts normalized sRGB channels into the supplied profile.</summary>
    /// <param name="profile">The destination ICC profile bytes.</param>
    /// <param name="r">The sRGB red channel.</param>
    /// <param name="g">The sRGB green channel.</param>
    /// <param name="b">The sRGB blue channel.</param>
    /// <returns>The normalized profile channels.</returns>
    internal static (float R, float G, float B) ConvertFromSrgb(byte[] profile, float r, float g, float b) =>
        Transform(profile, r, g, b, reverse: true);

    /// <summary>Executes an ICM transform in the requested direction.</summary>
    /// <param name="profile">The custom profile bytes.</param>
    /// <param name="r">The first input channel.</param>
    /// <param name="g">The second input channel.</param>
    /// <param name="b">The third input channel.</param>
    /// <param name="reverse">Whether to convert from sRGB to the custom profile.</param>
    /// <returns>The transformed channels.</returns>
    private static (float R, float G, float B) Transform(byte[] profile, float r, float g, float b, bool reverse)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows color management is available only on Windows.");
        }

        using var customProfile = OpenProfile(profile);
        using var srgbProfile = OpenProfile(File.ReadAllBytes(GetSrgbProfilePath()));
        using var transform = CreateTransform(reverse ? srgbProfile : customProfile, reverse ? customProfile : srgbProfile);

        // COLOR is a 16-byte union on 64-bit Windows; allocate the full union.
        ulong* input = stackalloc ulong[2];
        ulong* output = stackalloc ulong[2];
        input[0] = ChannelToWord(r) | ((ulong)ChannelToWord(g) << 16) | ((ulong)ChannelToWord(b) << 32);
        input[1] = 0;
        output[0] = 0;
        output[1] = 0;
        if (!TranslateColors(transform, input, 1, ColorThreeChannel, output, ColorThreeChannel))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return ((ushort)output[0] / ChannelDivisor, (ushort)(output[0] >> 16) / ChannelDivisor, (ushort)(output[0] >> 32) / ChannelDivisor);
    }

    /// <summary>Clamps and truncates an input channel to the 16-bit ICM representation.</summary>
    /// <param name="channel">The normalized channel value.</param>
    /// <returns>The ICM channel value.</returns>
    private static ushort ChannelToWord(float channel)
    {
        if (channel < 0F)
        {
            channel = 0F;
        }
        else if (channel > 1F)
        {
            channel = 1F;
        }

        return unchecked((ushort)(channel * ChannelMaximum));
    }

    /// <summary>Creates an ICM transform while keeping both profile handles referenced.</summary>
    /// <param name="source">The source profile.</param>
    /// <param name="destination">The destination profile.</param>
    /// <returns>The new transform handle.</returns>
    private static SafeColorTransformHandle CreateTransform(SafeColorProfileHandle source, SafeColorProfileHandle destination)
    {
        var sourceReferenced = false;
        var destinationReferenced = false;
        try
        {
            source.DangerousAddRef(ref sourceReferenced);
            destination.DangerousAddRef(ref destinationReferenced);
            nint* profiles = stackalloc nint[2];
            profiles[0] = source.Value;
            profiles[1] = destination.Value;
            uint* intents = stackalloc uint[2];
            intents[0] = 0;
            intents[1] = 0;
            var handle = CreateMultiProfileTransform(profiles, TransformProfileCount, intents, TransformProfileCount, 0x20003, 0);
            if (handle == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            return new(handle);
        }
        finally
        {
            if (destinationReferenced)
            {
                destination.DangerousRelease();
            }

            if (sourceReferenced)
            {
                source.DangerousRelease();
            }
        }
    }

    /// <summary>Opens a color profile from its ICC bytes.</summary>
    /// <param name="data">The ICC profile bytes.</param>
    /// <returns>The open profile handle.</returns>
    private static SafeColorProfileHandle OpenProfile(byte[] data)
    {
        fixed (byte* bytes = data)
        {
            var profile = new Profile(ProfileMemoryBuffer, (nint)bytes, (uint)data.Length);
            var handle = OpenColorProfile(&profile, 1, 1, OpenExisting);
            if (handle == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            return new(handle);
        }
    }

    /// <summary>Finds the system's registered sRGB profile.</summary>
    /// <returns>The path to the sRGB profile.</returns>
    private static string GetSrgbProfilePath()
    {
        // Both APIs report the buffer length in bytes. A Windows path fits within this buffer.
        char[] buffer = new char[32_768];
        uint size = (uint)(buffer.Length * sizeof(char));
        fixed (char* path = buffer)
        {
            if (GetStandardColorSpaceProfile(null, SrgbColorSpace, path, &size))
            {
                var profileName = new string(path);
                return Path.IsPathFullyQualified(profileName) ? profileName : Path.Combine(GetColorDirectory(), profileName);
            }
        }

        return Path.Combine(GetColorDirectory(), "sRGB Color Space Profile.icm");
    }

    /// <summary>Finds the system color profile directory.</summary>
    /// <returns>The color profile directory path.</returns>
    private static string GetColorDirectory()
    {
        char[] buffer = new char[32_768];
        uint size = (uint)(buffer.Length * sizeof(char));
        fixed (char* path = buffer)
        {
            if (!GetColorDirectoryNative(null, path, &size))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            return new(path);
        }
    }

    [LibraryImport("mscms.dll", EntryPoint = "GetStandardColorSpaceProfileW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetStandardColorSpaceProfile(char* machine, uint colorSpace, char* buffer, uint* size);

    [LibraryImport("mscms.dll", EntryPoint = "GetColorDirectoryW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetColorDirectoryNative(char* machine, char* buffer, uint* size);

    [LibraryImport("mscms.dll", EntryPoint = "OpenColorProfileW", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint OpenColorProfile(Profile* profile, uint access, uint share, uint creation);

    [LibraryImport("mscms.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint CreateMultiProfileTransform(nint* profiles, uint count, uint* intents, uint intentCount, uint flags, uint cmm);

    [LibraryImport("mscms.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TranslateColors(SafeColorTransformHandle transform, ulong* input, uint count, uint inputType, ulong* output, uint outputType);

    [LibraryImport("mscms.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseColorProfile(nint profile);

    [LibraryImport("mscms.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteColorTransform(nint transform);

    /// <summary>The native PROFILE structure, with a memory buffer as its payload.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Profile
    {
        /// <summary>Initializes a new instance of the <see cref="Profile"/> struct.</summary>
        /// <param name="type">The profile type.</param>
        /// <param name="data">The profile data address.</param>
        /// <param name="size">The profile data size in bytes.</param>
        internal Profile(uint type, nint data, uint size)
        {
            Type = type;
            Data = data;
            Size = size;
        }

        /// <summary>Gets the profile type.</summary>
        internal uint Type { get; }

        /// <summary>Gets the address of the profile data.</summary>
        internal nint Data { get; }

        /// <summary>Gets the number of bytes in the profile data.</summary>
        internal uint Size { get; }
    }

    /// <summary>Owns an open ICM color profile.</summary>
    private sealed class SafeColorProfileHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="SafeColorProfileHandle"/> class.</summary>
        /// <param name="value">The native handle.</param>
        internal SafeColorProfileHandle(nint value)
            : base(true)
        {
            SetHandle(value);
        }

        /// <summary>Gets the native value while a counted reference is held by the caller.</summary>
        internal nint Value => handle;

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => CloseColorProfile(handle);
    }

    /// <summary>Owns an ICM color transform.</summary>
    private sealed class SafeColorTransformHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="SafeColorTransformHandle"/> class.</summary>
        /// <param name="value">The native handle.</param>
        internal SafeColorTransformHandle(nint value)
            : base(true)
        {
            SetHandle(value);
        }

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => DeleteColorTransform(handle);
    }
}
