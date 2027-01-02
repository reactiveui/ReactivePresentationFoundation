// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using TUnit.Core.Exceptions;
using Com = System.Runtime.InteropServices.ComTypes;

namespace DesktopParity;

/// <summary>Desktop clipboard format and OLE transfer checks.</summary>
public sealed partial class DesktopParityTests
{
    /// <summary>The reader opt-in passed to the clipboard receiver process.</summary>
    private const string TransferReader = "RPF_TRANSFER_READER";

    /// <summary>The name of the private byte stream on the test clipboard.</summary>
    private const string ByteFormat = "Parity.Bytes";

    /// <summary>The native stream format exchanged by the clipboard peers.</summary>
    private const string DragContext = "DragContext";

    /// <summary>The first byte used to detect truncation after a zero byte.</summary>
    private const byte FirstTrailingByte = 3;

    /// <summary>The final byte of the clipboard payload.</summary>
    private const byte LastTrailingByte = 4;

    /// <summary>The first number in the JSON payload.</summary>
    private const int FirstJsonNumber = 5;

    /// <summary>The last number in the JSON payload.</summary>
    private const int LastJsonNumber = 8;

    /// <summary>The maximum wait for the OLE clipboard receiver.</summary>
    private static readonly TimeSpan TransferTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Resolve a native format by ID before looking it up by name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardFormat()
    {
        const string Name = "RPF.DesktopParity.Native";
        var id = NativeMethods.RegisterClipboardFormatW(Name);
        await Assert.That(id).IsGreaterThan(0);
        await Assert.That(DataFormats.GetDataFormat(id).Name).IsEqualTo(Name);
        await Assert.That(DataFormats.GetDataFormat(DragContext).Id).IsEqualTo(NativeMethods.RegisterClipboardFormatW(DragContext));
    }

    /// <summary>Read an OLE publication from a separate STA process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Transfer()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new SkipTestException("Requires the Windows OLE clipboard.");
        }

        if (string.Equals(Environment.GetEnvironmentVariable(TransferReader), "1", StringComparison.Ordinal))
        {
            await ReadTransfer();
            return;
        }

        if (!string.Equals(Environment.GetEnvironmentVariable("RPF_TRANSFER_WRITER"), "1", StringComparison.Ordinal))
        {
            Skip.Test("Requires a disposable or text-only clipboard.");
        }

        var sequence = NativeMethods.GetClipboardSequenceNumber();
        var text = GetRestorableClipboardText();
        await using var bytes = new MemoryStream([1, 0, FirstTrailingByte, LastTrailingByte]);
        var dataObject = new DataObject();
        dataObject.SetData(DataFormats.Rtf, @"{\rtf1\ansi {\colortbl ;\red255\green0\blue0;}\cf1 sample}");
        dataObject.SetData("Parity.Color", System.Drawing.Color.Coral);
        dataObject.SetData(ByteFormat, bytes);
        dataObject.SetDataAsJson<int[]>("Parity.Json", [FirstJsonNumber, LastJsonNumber]);
        if (sequence != NativeMethods.GetClipboardSequenceNumber())
        {
            Skip.Test("Clipboard changed during setup.");
        }

        bool readerSucceeded;
        try
        {
            Clipboard.SetDataObject(dataObject, false);
            readerSucceeded = RunTransferReader();
        }
        finally
        {
            if (Clipboard.ContainsData(ByteFormat))
            {
                if (text is null)
                {
                    Clipboard.Clear();
                }
                else
                {
                    Clipboard.SetDataObject(new DataObject(DataFormats.UnicodeText, text), true);
                }
            }
        }

        await Assert.That(readerSucceeded).IsTrue();
    }

    /// <summary>Read the text to restore and skip when the clipboard holds other formats.</summary>
    /// <returns>The clipboard text, or null when it is empty.</returns>
    private static string? GetRestorableClipboardText()
    {
        var original = Clipboard.GetDataObject();
        foreach (var format in original?.GetFormats(false) ?? [])
        {
            if (format is not ("Text" or "UnicodeText" or "OEMText" or "Locale" or "System.String"))
            {
                Skip.Test("Cannot restore non-text clipboard formats.");
            }
        }

        return Clipboard.ContainsText() ? Clipboard.GetText() : null;
    }

    /// <summary>Verify the published clipboard payload in the receiver process.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [SupportedOSPlatform("windows")]
    private static async Task ReadTransfer()
    {
        var data = (ITypedDataObject)Clipboard.GetDataObject()!;
        var color = data.TryGetData<System.Drawing.Color>("Parity.Color", out var value);
        var json = data.TryGetData<int[]>("Parity.Json", out var numbers);
        var bytes = data.GetData(ByteFormat, false) switch
        {
            MemoryStream stream => stream.ToArray(),
            byte[] array => array,
            _ => [],
        };
        var editor = new RichTextBox();
        var pasted = Show(editor, _ =>
        {
            editor.Paste();
            return new TextRange(editor.Document.ContentStart, editor.Document.ContentEnd).Text.Trim();
        });
        await Assert.That(TransferStream()).IsTrue();
        await Assert.That(pasted).IsEqualTo("sample");
        await Assert.That(bytes is [1, 0, FirstTrailingByte, LastTrailingByte]).IsTrue();
        await Assert.That(color).IsTrue();
        await Assert.That(value).IsEqualTo(System.Drawing.Color.Coral);
        await Assert.That(json).IsTrue();
        await Assert.That(numbers is [FirstJsonNumber, LastJsonNumber]).IsTrue();
    }

    /// <summary>Start the receiver and pump OLE messages while it reads the clipboard.</summary>
    /// <returns>Whether the receiver completed successfully.</returns>
    private static bool RunTransferReader()
    {
        const int PollMilliseconds = 10;
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(start.FileName), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
        }

        start.ArgumentList.Add("--treenode-filter");
        start.ArgumentList.Add($"/*/{nameof(DesktopParity)}/{nameof(DesktopParityTests)}/{nameof(Transfer)}");
        start.ArgumentList.Add("--output");
        start.ArgumentList.Add("Detailed");
        start.Environment[TransferReader] = "1";
        using var child = Process.Start(start)!;
        var started = Stopwatch.GetTimestamp();
        while (!child.WaitForExit(PollMilliseconds) && Stopwatch.GetElapsedTime(started) < TransferTimeout)
        {
            Pump();
        }

        if (!child.HasExited)
        {
            child.Kill(true);
            child.WaitForExit();
            return false;
        }

#if NET11_0_OR_GREATER
        var status = child.WaitForExitStatus();
        return !status.Canceled && status.Signal is null && status.ExitCode == 0;
#else
        return child.ExitCode == 0;
#endif
    }

    /// <summary>Round-trip an IStream through the data object on the OLE clipboard.</summary>
    /// <returns>Whether the receiver read the expected bytes.</returns>
    [SupportedOSPlatform("windows")]
    private static bool TransferStream()
    {
        const byte FirstStreamByte = 17;
        const byte LastStreamByte = 42;
        Marshal.ThrowExceptionForHR(NativeMethods.OleGetClipboard(out var pointer));
        try
        {
            var target = (Com.IDataObject)Marshal.GetObjectForIUnknown(pointer);
            SetDragLoopMarker(target);
            var format = Format(DragContext, Com.TYMED.TYMED_ISTREAM);
            Marshal.ThrowExceptionForHR(NativeMethods.CreateStreamOnHGlobal(0, 1, out var stream));
            try
            {
                var input = (Com.IStream)Marshal.GetObjectForIUnknown(stream);
                byte[] payload = [FirstStreamByte, LastStreamByte];
                input.Write(payload, payload.Length, 0);
                input.Seek(0, 0, 0);
                var medium = new Com.STGMEDIUM { tymed = format.tymed, unionmember = stream };
                target.SetData(ref format, ref medium, false);
                target.GetData(ref format, out var returned);
                try
                {
                    if (returned.tymed != Com.TYMED.TYMED_ISTREAM)
                    {
                        return false;
                    }

                    var output = (Com.IStream)Marshal.GetObjectForIUnknown(returned.unionmember);
                    var bytes = new byte[payload.Length];
                    output.Read(bytes, bytes.Length, 0);
                    return bytes is [FirstStreamByte, LastStreamByte];
                }
                finally
                {
                    if (returned.pUnkForRelease is null && returned.unionmember != 0)
                    {
                        Span<nint> native = [(nint)returned.tymed, returned.unionmember, 0];
                        NativeMethods.ReleaseStgMedium(native);
                    }
                }
            }
            finally
            {
                _ = Marshal.Release(stream);
            }
        }
        finally
        {
            _ = Marshal.Release(pointer);
        }
    }

    /// <summary>Mark the OLE data object as participating in a shell drag loop.</summary>
    /// <param name="target">The OLE data object to mark.</param>
    private static void SetDragLoopMarker(Com.IDataObject target)
    {
        var flag = Format("InShellDragLoop", Com.TYMED.TYMED_HGLOBAL);
        var memory = Marshal.AllocHGlobal(sizeof(int));
        try
        {
            Marshal.WriteInt32(memory, 1);
            var marker = new Com.STGMEDIUM { tymed = flag.tymed, unionmember = memory };
            target.SetData(ref flag, ref marker, false);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }
    }

    /// <summary>Create a COM format descriptor for the requested storage type.</summary>
    /// <param name="name">The registered clipboard format name.</param>
    /// <param name="kind">The storage type.</param>
    /// <returns>The COM format descriptor.</returns>
    private static Com.FORMATETC Format(string name, Com.TYMED kind) => new()
    {
        cfFormat = unchecked((short)DataFormats.GetDataFormat(name).Id),
        dwAspect = Com.DVASPECT.DVASPECT_CONTENT,
        lindex = -1,
        tymed = kind,
    };
}
