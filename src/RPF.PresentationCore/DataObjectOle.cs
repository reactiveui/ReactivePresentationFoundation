// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows;

/// <summary>Implements the OLE data transfer contract of <see cref="DataObject"/> over global memory blocks on every operating system.</summary>
internal static partial class DataObjectOle
{
    /// <summary>The HRESULT for success.</summary>
    internal const int SOk = 0;

    /// <summary>The HRESULT for a successful query that found nothing to report.</summary>
    internal const int SFalse = 1;

    /// <summary>The HRESULT reporting that the canonical format equals the requested format.</summary>
    internal const int DataSSameFormatEtc = 0x00040130;

    /// <summary>The HRESULT for an unimplemented member.</summary>
    internal const int ENotImpl = unchecked((int)0x80004001);

    /// <summary>The HRESULT for an unsupported format.</summary>
    internal const int DvEFormatEtc = unchecked((int)0x80040064);

    /// <summary>The HRESULT for an unsupported storage medium.</summary>
    internal const int DvETymed = unchecked((int)0x80040069);

    /// <summary>The HRESULT for an unsupported aspect.</summary>
    internal const int DvEDvAspect = unchecked((int)0x8004006B);

    /// <summary>The HRESULT for unsupported advisory notifications.</summary>
    internal const int OleEAdviseNotSupported = unchecked((int)0x80040003);

    /// <summary>The marker that no format enumeration index is requested.</summary>
    internal const int AllIndexes = -1;

    /// <summary>The name of the format with which the shell drag helper marks a data object as being in the drag loop.</summary>
    internal const string InShellDragLoopFormat = "InShellDragLoop";

    /// <summary>The names of the formats of the drag helper of the shell, which a caller may always store.</summary>
    private static readonly string[] DragLoopFormats =
    [
        "DragContext", "DragImageBits", "DragSourceHelperFlags", "DragWindow", "DropDescription", InShellDragLoopFormat, "IsShowingLayered", "IsShowingText", "UsingDefaultDragImage",
    ];

    /// <summary>Gets the exception for an unsupported advisory request.</summary>
    /// <returns>The exception to throw.</returns>
    internal static Exception AdviseNotSupported() => Failure(OleEAdviseNotSupported);

    /// <summary>Gets the exception for an unimplemented member.</summary>
    /// <returns>The exception to throw.</returns>
    internal static Exception NotImplemented() => Failure(ENotImpl);

    /// <summary>Creates the exception that carries a failure HRESULT to OLE callers.</summary>
    /// <param name="result">The failure HRESULT.</param>
    /// <returns>The exception whose HResult is the failure code.</returns>
    internal static Exception Failure(int result) => Marshal.GetExceptionForHR(result, new(-1)) ?? new InvalidOperationException();

    /// <summary>Checks the aspect and medium requested by a format description.</summary>
    /// <param name="format">The format description.</param>
    /// <returns>S_OK, or the HRESULT naming the unsupported part.</returns>
    internal static int ValidateRequest(FORMATETC format)
    {
        if (format.dwAspect != DVASPECT.DVASPECT_CONTENT)
        {
            return DvEDvAspect;
        }

        return (format.tymed & TYMED.TYMED_HGLOBAL) == 0 ? DvETymed : SOk;
    }

    /// <summary>Resolves the format name of a clipboard format identifier.</summary>
    /// <param name="format">The format description.</param>
    /// <returns>The registered format name.</returns>
    internal static string NameOf(FORMATETC format) => DataFormats.GetDataFormat((ushort)format.cfFormat).Name;

    /// <summary>Answers whether a format is one that the drag helper of the shell stores in a data object.</summary>
    /// <param name="name">The format name.</param>
    /// <returns><see langword="true"/> for the drag helper formats.</returns>
    internal static bool IsDragLoopFormat(string name) => Array.IndexOf(DragLoopFormats, name) >= 0;

    /// <summary>Answers whether the shell drag helper marked a data object as being in the drag loop.</summary>
    /// <param name="data">The data object.</param>
    /// <returns><see langword="true"/> when the marker format holds a nonzero flag.</returns>
    internal static bool IsInDragLoop(DataObject data) =>
        data.GetRawData(InShellDragLoopFormat) is byte[] { Length: >= sizeof(int) } flag && BitConverter.ToInt32(flag) != 0;

    /// <summary>Answers whether the data object can supply a format through global memory.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format description.</param>
    /// <returns>S_OK, S_FALSE for an unspecified format, or the HRESULT naming the unsupported part.</returns>
    internal static int Query(DataObject data, FORMATETC format)
    {
        var request = ValidateRequest(format);
        if (request != SOk)
        {
            return request;
        }

        if (format.cfFormat == 0)
        {
            return SFalse;
        }

        return data.GetData(NameOf(format), true) is { } value && IsTransferable(value) ? SOk : DvEFormatEtc;
    }

    /// <summary>Renders a format into a new global memory medium.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format description.</param>
    /// <returns>The medium owning the rendered block.</returns>
    /// <exception cref="COMException">The aspect, medium or format is unsupported.</exception>
    internal static STGMEDIUM Render(DataObject data, FORMATETC format)
    {
        var request = ValidateRequest(format);
        if (request != SOk)
        {
            throw Failure(request);
        }

        var name = NameOf(format);
        var handle = data.GetData(name, true) is { } value ? ToHGlobal(name, value) : IntPtr.Zero;
        if (handle == IntPtr.Zero)
        {
            throw Failure(DvEFormatEtc);
        }

        return new STGMEDIUM { tymed = TYMED.TYMED_HGLOBAL, unionmember = handle, pUnkForRelease = null };
    }

    /// <summary>Stores the global memory block of a medium in the data object.</summary>
    /// <param name="data">The data object.</param>
    /// <param name="format">The format description.</param>
    /// <param name="medium">The medium holding the block.</param>
    /// <param name="release">Whether the data object takes ownership of the block.</param>
    /// <exception cref="COMException">The aspect, medium or format is unsupported.</exception>
    internal static void Store(DataObject data, FORMATETC format, ref STGMEDIUM medium, bool release)
    {
        var name = format.cfFormat == 0 ? string.Empty : NameOf(format);
        if (!IsDragLoopFormat(name) && !IsInDragLoop(data))
        {
            // As in WPF, a managed data object takes data from a caller only while it is in the drag loop of the shell.
            throw NotImplemented();
        }

        data.SetData(name, ReadMedium(name, format, medium), true);
        if (!release)
        {
            return;
        }

        Marshal.FreeHGlobal(medium.unionmember);
        medium.unionmember = IntPtr.Zero;
        medium.tymed = TYMED.TYMED_NULL;
    }

    /// <summary>Lists the formats of a data object that can be supplied through global memory.</summary>
    /// <param name="data">The data object.</param>
    /// <returns>The format descriptions.</returns>
    internal static FORMATETC[] Enumerate(DataObject data)
    {
        var names = data.GetFormats(true);
        var result = new List<FORMATETC>(names.Length);
        foreach (var name in names)
        {
            if (name != DataFormats.StringFormat && data.GetData(name, true) is { } value && IsTransferable(value))
            {
                result.Add(new FORMATETC
                {
                    cfFormat = unchecked((short)DataFormats.GetDataFormat(name).Id),
                    dwAspect = DVASPECT.DVASPECT_CONTENT,
                    lindex = AllIndexes,
                    ptd = IntPtr.Zero,
                    tymed = TYMED.TYMED_HGLOBAL,
                });
            }
        }

        return [.. result];
    }

    /// <summary>Checks a medium that a caller hands over and reads its global memory block.</summary>
    /// <param name="name">The format name.</param>
    /// <param name="format">The format description.</param>
    /// <param name="medium">The medium holding the block.</param>
    /// <returns>The value that the block holds.</returns>
    /// <exception cref="COMException">The aspect, medium or format is unsupported.</exception>
    private static object ReadMedium(string name, FORMATETC format, STGMEDIUM medium)
    {
        var request = ValidateRequest(format);
        if (request != SOk || medium.tymed != TYMED.TYMED_HGLOBAL)
        {
            throw Failure(request != SOk ? request : DvETymed);
        }

        if (format.cfFormat == 0 || medium.unionmember == IntPtr.Zero || !TryReadHGlobal(name, medium.unionmember, out var value))
        {
            throw Failure(DvEFormatEtc);
        }

        return value;
    }
}
