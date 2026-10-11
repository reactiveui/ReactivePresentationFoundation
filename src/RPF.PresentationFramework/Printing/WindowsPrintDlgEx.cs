// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Printing/PrintDlgExMarshaler.cs.
using System.Buffers.Binary;
using System.Printing;
using System.Runtime.Versioning;

namespace MS.Internal.Printing;

/// <summary>Calls <c>PrintDlgEx</c>, the print dialog of Windows, with the structures it takes in memory the dialog can free.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class WindowsPrintDlgEx : IPrintDlgEx
{
    /// <summary>The allocation flag of memory that can be moved and locked.</summary>
    private const uint MoveableMemory = 0x0002;

    /// <summary>The allocation flags of fixed memory that is set to zero.</summary>
    private const uint ZeroedMemory = 0x0040;

    /// <summary>The start page that shows the general tab.</summary>
    private const uint StartPageGeneral = 0xFFFFFFFF;

    /// <summary>The offset of the size of the public part of a DEVMODE.</summary>
    private const int DevModeSizeOffset = 68;

    /// <summary>The offset of the size of the private data of a DEVMODE.</summary>
    private const int DevModeExtraOffset = 70;

    /// <summary>The size of the part of a DEVMODE the sizes are read from.</summary>
    private const int DevModeHeaderSize = 72;

    /// <summary>The result of a call that succeeded.</summary>
    private const int Succeeded = 0;

    /// <summary>The text of the exception for memory the system does not give.</summary>
    private const string MemoryUnavailable = "The memory for the print dialog is not available.";

    /// <inheritdoc/>
    public PrintDlgExResponse? Show(PrintDlgExRequest request)
    {
        var dialog = new PrintDlgExNative
        {
            StructSize = (uint)sizeof(PrintDlgExNative),
            Owner = request.Owner != 0 ? request.Owner : UnsafeNativeMethods.GetDesktopWindow(),
            Flags = request.Flags,
            MinPage = request.MinPage,
            MaxPage = request.MaxPage,
            StartPage = StartPageGeneral,
        };
        try
        {
            Prepare(ref dialog, request);
            return Call(ref dialog);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            throw new PrintingNotSupportedException(string.Empty, exception);
        }
        finally
        {
            Free(dialog.DevMode);
            Free(dialog.DevNames);
            Free(dialog.PageRanges);
        }
    }

    /// <summary>Frees global memory that may not have been allocated.</summary>
    /// <param name="memory">The handle, or zero.</param>
    private static void Free(nint memory)
    {
        if (memory == 0)
        {
            return;
        }

        _ = UnsafeNativeMethods.GlobalFree(memory);
    }

    /// <summary>Copies bytes into new moveable global memory.</summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="InvalidOperationException">The memory is not available.</exception>
    private static nint Allocate(byte[] data)
    {
        var memory = UnsafeNativeMethods.GlobalAlloc(MoveableMemory | ZeroedMemory, (nuint)data.Length);
        if (memory == 0)
        {
            throw new InvalidOperationException(MemoryUnavailable);
        }

        var address = UnsafeNativeMethods.GlobalLock(memory);
        data.CopyTo(new Span<byte>(address, data.Length));
        _ = UnsafeNativeMethods.GlobalUnlock(memory);
        return memory;
    }

    /// <summary>Copies the bytes out of global memory.</summary>
    /// <param name="memory">The handle.</param>
    /// <param name="length">The number of bytes to copy, or a negative number for the whole block.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadMemory(nint memory, int length)
    {
        var address = UnsafeNativeMethods.GlobalLock(memory);
        try
        {
            var count = length < 0 ? (int)UnsafeNativeMethods.GlobalSize(memory) : Math.Min(length, (int)UnsafeNativeMethods.GlobalSize(memory));
            return new ReadOnlySpan<byte>(address, count).ToArray();
        }
        finally
        {
            _ = UnsafeNativeMethods.GlobalUnlock(memory);
        }
    }

    /// <summary>Reads the DEVMODE the dialog returned, with the private data of the driver.</summary>
    /// <param name="memory">The handle of the DEVMODE.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ReadDevMode(nint memory)
    {
        var header = ReadMemory(memory, DevModeHeaderSize);
        if (header.Length < DevModeHeaderSize)
        {
            return header;
        }

        var size = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(DevModeSizeOffset));
        var extra = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(DevModeExtraOffset));
        return ReadMemory(memory, size + extra);
    }

    /// <summary>Fills the dialog structure from the request.</summary>
    /// <param name="dialog">The dialog structure.</param>
    /// <param name="request">The request.</param>
    private static void Prepare(ref PrintDlgExNative dialog, PrintDlgExRequest request)
    {
        if (request.OffersPageRange)
        {
            dialog.PageRanges = UnsafeNativeMethods.GlobalAlloc(ZeroedMemory, (nuint)sizeof(PrintPageRange));
            if (dialog.PageRanges == 0)
            {
                throw new InvalidOperationException(MemoryUnavailable);
            }

            dialog.MaxPageRanges = 1;
            if (request.HasPageRange)
            {
                *(PrintPageRange*)dialog.PageRanges = new() { From = request.RangeFrom, To = request.RangeTo };
                dialog.PageRangeCount = 1;
            }
        }

        if (request.DeviceName is { } name)
        {
            dialog.DevNames = Allocate(PrintDevNames.Create(name));
        }

        if (request.DevMode is { } devMode)
        {
            dialog.DevMode = Allocate(devMode);
        }
    }

    /// <summary>Shows the dialog and reads what it returned.</summary>
    /// <param name="dialog">The dialog structure.</param>
    /// <returns>The response; null when the call failed.</returns>
    private static PrintDlgExResponse? Call(ref PrintDlgExNative dialog)
    {
        int result;
        fixed (PrintDlgExNative* pointer = &dialog)
        {
            result = UnsafeNativeMethods.PrintDlgEx(pointer);
        }

        if (result != Succeeded)
        {
            return null;
        }

        if (dialog.ResultAction == PrintDlgExFlags.ResultCancel)
        {
            return new PrintDlgExResponse { ResultAction = dialog.ResultAction, Flags = dialog.Flags };
        }

        var range = default(PrintPageRange);
        if ((dialog.Flags & PrintDlgExFlags.PageNumbers) != 0 && dialog.PageRanges != 0 && dialog.PageRangeCount != 0)
        {
            range = *(PrintPageRange*)dialog.PageRanges;
        }

        return new PrintDlgExResponse
        {
            ResultAction = dialog.ResultAction,
            Flags = dialog.Flags,
            RangeFrom = range.From,
            RangeTo = range.To,
            DeviceName = dialog.DevNames == 0 ? string.Empty : PrintDevNames.ReadDeviceName(ReadMemory(dialog.DevNames, -1)),
            DevMode = dialog.DevMode == 0 ? [] : ReadDevMode(dialog.DevMode),
        };
    }
}
