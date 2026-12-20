// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the OLE <see cref="ComDataObject"/> contract of <see cref="DataObject"/> over global memory blocks.</summary>
public sealed class DataObjectComInterfaceTests
{
    /// <summary>The text used in each round trip.</summary>
    private const string Text = "café text";

    /// <summary>The size of the DROPFILES header.</summary>
    private const int DropFilesHeaderSize = 20;

    /// <summary>The offset of the wide character flag in the DROPFILES header.</summary>
    private const int DropFilesWideOffset = 16;

    /// <summary>The number of formats offered for Unicode text: itself and the converted code page text.</summary>
    private const int UnicodeTextFormatCount = 2;

    /// <summary>The capacity of the buffer that receives enumerated formats.</summary>
    private const int BufferSize = 4;

    /// <summary>The HRESULT for an unsupported format.</summary>
    private const int FormatEtcFailure = unchecked((int)0x80040064);

    /// <summary>The HRESULT for an unsupported medium.</summary>
    private const int TymedFailure = unchecked((int)0x80040069);

    /// <summary>The HRESULT for an unsupported aspect.</summary>
    private const int AspectFailure = unchecked((int)0x8004006B);

    /// <summary>The HRESULT for unsupported advisory notifications.</summary>
    private const int AdviseFailure = unchecked((int)0x80040003);

    /// <summary>The HRESULT for an unimplemented member.</summary>
    private const int NotImplementedFailure = unchecked((int)0x80004001);

    /// <summary>The name of the format with which the shell drag helper marks a data object as being in the drag loop.</summary>
    private const string InShellDragLoopFormat = "InShellDragLoop";

    /// <summary>The paths used in the file drop round trip.</summary>
    private static readonly string[] Paths = ["/tmp/first.txt", "/tmp/second file.txt"];

    /// <summary>The data object exposes the COM interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataObjectImplementsTheComInterface() => await Assert.That(new DataObject()).IsAssignableTo<ComDataObject>();

    /// <summary>Unicode text leaves as a null-terminated wide string block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeTextRendersAsWideString()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var format = Format(DataFormats.UnicodeText);
        com.GetData(ref format, out var medium);
        try
        {
            await Assert.That(medium.tymed).IsEqualTo(TYMED.TYMED_HGLOBAL);
            await Assert.That(Marshal.PtrToStringUni(medium.unionmember)).IsEqualTo(Text);
        }
        finally
        {
            Marshal.FreeHGlobal(medium.unionmember);
        }
    }

    /// <summary>Code page text is converted from the unicode representation when automatic conversion is allowed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextRendersAsCodePageString()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var format = Format(DataFormats.Text);
        com.GetData(ref format, out var medium);
        try
        {
            await Assert.That(Marshal.PtrToStringAnsi(medium.unionmember)).IsEqualTo(Text);
        }
        finally
        {
            Marshal.FreeHGlobal(medium.unionmember);
        }
    }

    /// <summary>A file drop list leaves as a wide DROPFILES block that parses back to the paths.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FileDropRendersAsDropFilesBlock()
    {
        DataObject data = new();
        data.SetFileDropList([.. Paths]);
        ComDataObject com = data;
        var format = Format(DataFormats.FileDrop);
        com.GetData(ref format, out var medium);
        try
        {
            var offset = Marshal.ReadInt32(medium.unionmember);
            await Assert.That(offset).IsEqualTo(DropFilesHeaderSize);
            await Assert.That(Marshal.ReadInt32(medium.unionmember, DropFilesWideOffset)).IsEqualTo(1);
            await Assert.That(Marshal.PtrToStringUni(medium.unionmember + offset)).IsEqualTo(Paths[0]);

            DataObject received = InDragLoop();
            ComDataObject receivedCom = received;
            receivedCom.SetData(ref format, ref medium, false);
            await Assert.That(received.GetFileDropList().Count).IsEqualTo(Paths.Length);
            await Assert.That(received.GetFileDropList()[1]).IsEqualTo(Paths[1]);
        }
        finally
        {
            Marshal.FreeHGlobal(medium.unionmember);
        }
    }

    /// <summary>A medium written through the interface is readable through the managed API and released on request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataStoresUnicodeTextAndReleasesTheBlock()
    {
        var format = Format(DataFormats.UnicodeText);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_HGLOBAL, unionmember = Marshal.StringToHGlobalUni(Text) };
        DataObject data = InDragLoop();
        ComDataObject com = data;
        com.SetData(ref format, ref medium, true);

        await Assert.That(data.GetData(DataFormats.UnicodeText)).IsEqualTo(Text);
        await Assert.That(data.GetData(DataFormats.Text)).IsEqualTo(Text);
        await Assert.That(medium.unionmember).IsEqualTo(IntPtr.Zero);
        await Assert.That(medium.tymed).IsEqualTo(TYMED.TYMED_NULL);
    }

    /// <summary>Code page text written through the interface is stored under its name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataStoresCodePageText()
    {
        var format = Format(DataFormats.Text);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_HGLOBAL, unionmember = Marshal.StringToHGlobalAnsi(Text) };
        DataObject data = InDragLoop();
        ComDataObject com = data;
        com.SetData(ref format, ref medium, false);
        Marshal.FreeHGlobal(medium.unionmember);

        await Assert.That(data.GetData(DataFormats.Text)).IsEqualTo(Text);
    }

    /// <summary>Queries report success, an unspecified format, and the unsupported aspect, medium and format.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryGetDataReportsSupport()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var supported = Format(DataFormats.UnicodeText);
        var unspecified = new FORMATETC { cfFormat = 0, dwAspect = DVASPECT.DVASPECT_CONTENT, lindex = -1, tymed = TYMED.TYMED_HGLOBAL };
        var thumbnail = Format(DataFormats.UnicodeText);
        thumbnail.dwAspect = DVASPECT.DVASPECT_THUMBNAIL;
        var bitmap = Format(DataFormats.UnicodeText, TYMED.TYMED_GDI);
        var absent = Format(DataFormats.Rtf);

        await Assert.That(com.QueryGetData(ref supported)).IsEqualTo(0);
        await Assert.That(com.QueryGetData(ref unspecified)).IsEqualTo(1);
        await Assert.That(com.QueryGetData(ref thumbnail)).IsEqualTo(AspectFailure);
        await Assert.That(com.QueryGetData(ref bitmap)).IsEqualTo(TymedFailure);
        await Assert.That(com.QueryGetData(ref absent)).IsEqualTo(FormatEtcFailure);
    }

    /// <summary>Unsupported requests fail with the OLE data transfer HRESULTs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetDataFailsForUnsupportedRequests()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var absent = Format(DataFormats.Rtf);
        var bitmap = Format(DataFormats.UnicodeText, TYMED.TYMED_GDI);
        var thumbnail = Format(DataFormats.UnicodeText);
        thumbnail.dwAspect = DVASPECT.DVASPECT_THUMBNAIL;

        await Assert.That(FailureOf(() => com.GetData(ref absent, out _))).IsEqualTo(FormatEtcFailure);
        await Assert.That(FailureOf(() => com.GetData(ref bitmap, out _))).IsEqualTo(TymedFailure);
        await Assert.That(FailureOf(() => com.GetData(ref thumbnail, out _))).IsEqualTo(AspectFailure);
    }

    /// <summary>Storing a binary format cannot size its block and is rejected without storing anything.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataRejectsUnsizedFormats()
    {
        var format = Format(DataFormats.WaveAudio);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_HGLOBAL, unionmember = Marshal.AllocHGlobal(1) };
        DataObject data = InDragLoop();
        ComDataObject com = data;
        var failure = FailureOf(() => com.SetData(ref format, ref medium, false));
        Marshal.FreeHGlobal(medium.unionmember);

        await Assert.That(failure).IsEqualTo(FormatEtcFailure);
        await Assert.That(data.GetDataPresent(DataFormats.WaveAudio)).IsFalse();
    }

    /// <summary>As in WPF, a managed data object that is not in the drag loop answers a call to store data with E_NOTIMPL and keeps nothing; the formats of the drag helper are stored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataOutsideTheDragLoopIsNotImplemented()
    {
        var format = Format(DataFormats.UnicodeText);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_HGLOBAL, unionmember = Marshal.StringToHGlobalUni(Text) };
        DataObject data = new();
        ComDataObject com = data;
        var failure = FailureOf(() => com.SetData(ref format, ref medium, false));
        Marshal.FreeHGlobal(medium.unionmember);

        await Assert.That(failure).IsEqualTo(NotImplementedFailure);
        await Assert.That(data.GetDataPresent(DataFormats.UnicodeText)).IsFalse();
    }

    /// <summary>As in WPF, a medium other than global memory is stored in the drag loop rather than rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetDataStoresOtherMediaInTheDragLoop()
    {
        var format = Format(DataFormats.UnicodeText);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_GDI };
        DataObject data = InDragLoop();
        ComDataObject com = data;

        await Assert.That(FailureOf(() => com.SetData(ref format, ref medium, false))).IsEqualTo(0);
        await Assert.That(data.GetDataPresent(DataFormats.UnicodeText)).IsTrue();
    }

    /// <summary>Raw bytes of any format leave as a copied block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BytesRenderAsCopiedBlock()
    {
        byte[] audio = [1, 2, 3, 4];
        DataObject data = new();
        data.SetAudio(audio);
        ComDataObject com = data;
        var format = Format(DataFormats.WaveAudio);
        com.GetData(ref format, out var medium);
        var copy = new byte[audio.Length];
        Marshal.Copy(medium.unionmember, copy, 0, copy.Length);
        Marshal.FreeHGlobal(medium.unionmember);

        await Assert.That(copy.AsSpan().SequenceEqual(audio)).IsTrue();
    }

    /// <summary>The format enumerator lists each transferable format once, supports skip, reset and clone, and rejects the set direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumFormatEtcListsFormats()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var formats = com.EnumFormatEtc(DATADIR.DATADIR_GET);
        var buffer = new FORMATETC[BufferSize];
        var fetched = new int[1];
        var result = formats.Next(buffer.Length, buffer, fetched);

        await Assert.That(result).IsEqualTo(1);
        await Assert.That(fetched[0]).IsEqualTo(UnicodeTextFormatCount);
        await Assert.That(buffer[0].tymed).IsEqualTo(TYMED.TYMED_HGLOBAL);
        await Assert.That(buffer[0].dwAspect).IsEqualTo(DVASPECT.DVASPECT_CONTENT);
        await Assert.That(buffer[0].cfFormat).IsEqualTo((short)DataFormats.GetDataFormat(DataFormats.UnicodeText).Id);
        await Assert.That(formats.Reset()).IsEqualTo(0);
        formats.Clone(out var clone);
        await Assert.That(clone.Skip(1)).IsEqualTo(0);
        await Assert.That(clone.Next(1, buffer, null!)).IsEqualTo(0);
        await Assert.That(clone.Skip(1)).IsEqualTo(1);
        await Assert.That(FailureOf(() => com.EnumFormatEtc(DATADIR.DATADIR_SET))).IsEqualTo(NotImplementedFailure);
    }

    /// <summary>Advisory connections, in-place rendering and canonical formats follow the managed data object contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdvisoryAndInPlaceMembersReportTheirHResults()
    {
        ComDataObject com = new DataObject(DataFormats.UnicodeText, Text);
        var format = Format(DataFormats.UnicodeText);
        var medium = default(STGMEDIUM);

        await Assert.That(com.DAdvise(ref format, ADVF.ADVF_NODATA, null!, out var connection)).IsEqualTo(AdviseFailure);
        await Assert.That(connection).IsEqualTo(0);
        await Assert.That(com.EnumDAdvise(out var advise)).IsEqualTo(AdviseFailure);
        await Assert.That(advise).IsNull();
        await Assert.That(FailureOf(() => com.DUnadvise(1))).IsEqualTo(AdviseFailure);
        await Assert.That(FailureOf(() => com.GetDataHere(ref format, ref medium))).IsEqualTo(NotImplementedFailure);
        await Assert.That(com.GetCanonicalFormatEtc(ref format, out var canonical)).IsEqualTo(0x00040130);
        await Assert.That(canonical.cfFormat).IsEqualTo(format.cfFormat);
        await Assert.That(canonical.ptd).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Builds a content aspect description for a predefined format.</summary>
    /// <param name="name">The format name.</param>
    /// <param name="tymed">The accepted storage media.</param>
    /// <returns>The description.</returns>
    private static FORMATETC Format(string name, TYMED tymed = TYMED.TYMED_HGLOBAL) => new()
    {
        cfFormat = unchecked((short)DataFormats.GetDataFormat(name).Id),
        dwAspect = DVASPECT.DVASPECT_CONTENT,
        lindex = -1,
        ptd = IntPtr.Zero,
        tymed = tymed,
    };

    /// <summary>Creates a data object that the shell drag helper marked as being in the drag loop, which is when WPF takes data that a target sets.</summary>
    /// <returns>The data object.</returns>
    private static DataObject InDragLoop()
    {
        DataObject data = new();
        data.SetData(InShellDragLoopFormat, BitConverter.GetBytes(1), false);
        return data;
    }

    /// <summary>Runs an action and returns the HRESULT of the external exception it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The HRESULT, or zero when nothing was thrown.</returns>
    private static int FailureOf(Action action)
    {
        try
        {
            action();
            return 0;
        }
        catch (Exception failure) when (failure is ExternalException or NotImplementedException)
        {
            return failure.HResult;
        }
    }
}
