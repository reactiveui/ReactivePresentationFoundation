// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/MS/Internal/Printing/Configuration/UnsafeNativeMethods.cs.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Printing.Interop;

/// <summary>Calls the print ticket provider of Windows, <c>prntvpt.dll</c>, with the streams it exchanges its markup in.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class PrntvptNative : IPrintTicketNative
{
    /// <summary>The index of the <c>Release</c> method in the function table of a COM object.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The index of the <c>Read</c> method in the function table of a stream.</summary>
    private const int ReadSlot = 3;

    /// <summary>The index of the <c>Write</c> method in the function table of a stream.</summary>
    private const int WriteSlot = 4;

    /// <summary>The index of the <c>Seek</c> method in the function table of a stream.</summary>
    private const int SeekSlot = 5;

    /// <summary>The index of the <c>SetSize</c> method in the function table of a stream.</summary>
    private const int SetSizeSlot = 6;

    /// <summary>The seek origin that counts from the start of a stream.</summary>
    private const uint SeekSet = 0;

    /// <summary>The seek origin that counts from the position of a stream.</summary>
    private const uint SeekCurrent = 1;

    /// <summary>The value of an HRESULT that reports success.</summary>
    private const int Succeeded = 0;

    /// <summary>The value of a Win32 BOOL that is true.</summary>
    private const int True = 1;

    /// <summary>The largest block a transfer to or from a stream moves at once.</summary>
    private const int BlockSize = 0x1000;

    /// <inheritdoc/>
    /// <exception cref="PrintingNotSupportedException">The print ticket provider is not installed.</exception>
    public int OpenProvider(string deviceName, int maxVersion, int preferredVersion, out nint provider, out int usedVersion)
    {
        try
        {
            return UnsafeNativeMethods.PTOpenProviderEx(deviceName, maxVersion, preferredVersion, out provider, out usedVersion);
        }
        catch (DllNotFoundException exception)
        {
            throw new PrintingNotSupportedException(string.Empty, exception);
        }
    }

    /// <inheritdoc/>
    public void CloseProvider(nint provider) => _ = UnsafeNativeMethods.PTCloseProvider(provider);

    /// <inheritdoc/>
    public int ConvertDevModeToPrintTicket(SafeHandle provider, byte[] devMode, PrintTicketScope scope, out byte[] printTicketXml)
    {
        printTicketXml = [];
        var result = UnsafeNativeMethods.CreateStreamOnHGlobal(0, True, out var stream);
        if (result < Succeeded)
        {
            return result;
        }

        try
        {
            fixed (byte* data = devMode)
            {
                result = UnsafeNativeMethods.PTConvertDevModeToPrintTicket(provider, (uint)devMode.Length, data, (int)scope, stream);
            }

            if (result >= Succeeded)
            {
                printTicketXml = ReadAll(stream);
            }

            return result;
        }
        finally
        {
            Release(stream);
        }
    }

    /// <inheritdoc/>
    public int ConvertPrintTicketToDevMode(SafeHandle provider, byte[] printTicketXml, BaseDevModeType baseType, PrintTicketScope scope, out byte[] devMode, out string? errorMessage)
    {
        devMode = [];
        errorMessage = null;
        var result = UnsafeNativeMethods.CreateStreamOnHGlobal(0, True, out var stream);
        if (result < Succeeded)
        {
            return result;
        }

        nint native = 0;
        nint message = 0;
        try
        {
            WriteAll(stream, printTicketXml);
            result = UnsafeNativeMethods.PTConvertPrintTicketToDevMode(provider, stream, (int)baseType, (int)scope, out var size, out native, out message);
            if (result >= Succeeded && native != 0)
            {
                devMode = new byte[size];
                Marshal.Copy(native, devMode, 0, devMode.Length);
            }

            if (message != 0)
            {
                errorMessage = Marshal.PtrToStringBSTR(message);
            }

            return result;
        }
        finally
        {
            if (native != 0)
            {
                _ = UnsafeNativeMethods.PTReleaseMemory(native);
            }

            if (message != 0)
            {
                Marshal.FreeBSTR(message);
            }

            Release(stream);
        }
    }

    /// <summary>Releases a COM object.</summary>
    /// <param name="instance">The object.</param>
    private static void Release(nint instance)
    {
        var release = (delegate* unmanaged[Stdcall, MemberFunction]<nint, uint>)(*(nint**)instance)[ReleaseSlot];
        _ = release(instance);
    }

    /// <summary>Moves the position of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="offset">The distance to move.</param>
    /// <param name="origin">The point the distance counts from.</param>
    /// <returns>The new position.</returns>
    private static ulong Seek(nint stream, long offset, uint origin)
    {
        ulong position = 0;
        var seek = (delegate* unmanaged[Stdcall, MemberFunction]<nint, long, uint, ulong*, int>)(*(nint**)stream)[SeekSlot];
        ThrowIfFailed(seek(stream, offset, origin, &position));
        return position;
    }

    /// <summary>Reads everything from the start of a stream up to its current position, which is its length after a provider wrote it.</summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadAll(nint stream)
    {
        var length = (int)Math.Min(Seek(stream, 0, SeekCurrent), int.MaxValue);
        _ = Seek(stream, 0, SeekSet);
        var result = new byte[length];
        var total = 0;
        while (total < length)
        {
            var count = ReadBlock(stream, result, total);
            if (count == 0)
            {
                break;
            }

            total += count;
        }

        return total == length ? result : result[..total];
    }

    /// <summary>Reads one block of a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="buffer">The buffer that receives the bytes.</param>
    /// <param name="start">The index in the buffer where the block starts.</param>
    /// <returns>The number of bytes read; zero at the end of the stream.</returns>
    private static int ReadBlock(nint stream, byte[] buffer, int start)
    {
        uint count = 0;
        var read = (delegate* unmanaged[Stdcall, MemberFunction]<nint, byte*, uint, uint*, int>)(*(nint**)stream)[ReadSlot];
        fixed (byte* target = &buffer[start])
        {
            ThrowIfFailed(read(stream, target, (uint)Math.Min(BlockSize, buffer.Length - start), &count));
        }

        return (int)count;
    }

    /// <summary>Writes bytes to a stream and puts its position back to the start.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="data">The bytes.</param>
    private static void WriteAll(nint stream, byte[] data)
    {
        var setSize = (delegate* unmanaged[Stdcall, MemberFunction]<nint, ulong, int>)(*(nint**)stream)[SetSizeSlot];
        ThrowIfFailed(setSize(stream, (ulong)data.Length));
        for (var total = 0; total < data.Length;)
        {
            var count = WriteBlock(stream, data, total);
            if (count == 0)
            {
                break;
            }

            total += count;
        }

        _ = Seek(stream, 0, SeekSet);
    }

    /// <summary>Writes one block to a stream.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="data">The bytes.</param>
    /// <param name="start">The index in the bytes where the block starts.</param>
    /// <returns>The number of bytes written.</returns>
    private static int WriteBlock(nint stream, byte[] data, int start)
    {
        uint count = 0;
        var write = (delegate* unmanaged[Stdcall, MemberFunction]<nint, byte*, uint, uint*, int>)(*(nint**)stream)[WriteSlot];
        fixed (byte* source = &data[start])
        {
            ThrowIfFailed(write(stream, source, (uint)Math.Min(BlockSize, data.Length - start), &count));
        }

        return (int)count;
    }

    /// <summary>Throws for an HRESULT that reports a failure.</summary>
    /// <param name="result">The HRESULT.</param>
    private static void ThrowIfFailed(int result)
    {
        if (result < Succeeded)
        {
            Marshal.ThrowExceptionForHR(result);
        }
    }
}
