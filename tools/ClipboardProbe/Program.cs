// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using RPF.Clipboard.Tests;
using RPF.Platform.Rust;

const int ProbeTimeoutSeconds = 60;

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(ProbeTimeoutSeconds));

if (args.Length != 2)
{
    throw new ArgumentException("Expected write|read and a nonce.");
}

if (args[0] is "write-windowed" or "read-windowed")
{
    RunWindowed(args[0][..^"-windowed".Length], args[1]);
    return;
}

var backend = new RustClipboardBackend();

if (args[0] == "write")
{
    var data = new DataObject();
    foreach (var entry in ClipboardPayload.Create(args[1]))
    {
        data.SetData(entry.Key, entry.Key == DataFormats.Bitmap || entry.Key == DataFormats.XamlPackage ? entry.Value : Encoding.UTF8.GetString(entry.Value), false);
    }

    backend.SetDataObject(data, false);
    await Console.Out.WriteLineAsync("READY");
    await Console.Out.FlushAsync(timeout.Token);
    if (await Console.In.ReadLineAsync(timeout.Token) != "RELEASE")
    {
        throw new InvalidOperationException("The reader did not release clipboard ownership.");
    }
}
else if (args[0] == "read")
{
    var data = backend.GetDataObject();
    foreach (var format in ClipboardPayload.Create(args[1]).Keys)
    {
        var value = data.GetData(format, false);
        var bytes = value switch
        {
            string text => Encoding.UTF8.GetBytes(text),
            byte[] buffer => buffer,
            _ => throw new InvalidOperationException($"Native clipboard is missing {format}."),
        };
        await Console.Out.WriteLineAsync($"{format}\t{Convert.ToBase64String(bytes)}");
    }

    VerifyStandardImage(ClipboardPayload.Create(args[1])["Bitmap"]);
    await Console.Out.WriteLineAsync("STANDARD_IMAGE_OK");
}
else
{
    throw new ArgumentException("Expected write|read.");
}

static void RunWindowed(string mode, string nonce)
{
    using var window = new ClipboardProbeWindow($"RPF core Wayland clipboard {mode}");
    WriteLine("WINDOW_READY");
    window.WaitForClick(TimeSpan.FromSeconds(ProbeTimeoutSeconds), TimeProvider.System);
    var backend = new RustClipboardBackend();
    if (mode == "write")
    {
        backend.SetDataObject(CreateDataObject(nonce), false);
        WriteLine("READY");
        if (Console.ReadLine() != "RELEASE")
        {
            throw new InvalidOperationException("The reader did not release clipboard ownership.");
        }

        return;
    }

    if (mode != "read")
    {
        throw new ArgumentException("Expected write-windowed or read-windowed.");
    }

    WriteRepresentations(backend, nonce);
}

static DataObject CreateDataObject(string nonce)
{
    var data = new DataObject();
    foreach (var entry in ClipboardPayload.Create(nonce))
    {
        data.SetData(entry.Key, entry.Key == DataFormats.Bitmap || entry.Key == DataFormats.XamlPackage ? entry.Value : Encoding.UTF8.GetString(entry.Value), false);
    }

    return data;
}

static void WriteRepresentations(RustClipboardBackend backend, string nonce)
{
    var data = backend.GetDataObject();
    foreach (var format in ClipboardPayload.Create(nonce).Keys)
    {
        var value = data.GetData(format, false);
        var bytes = value switch
        {
            string text => Encoding.UTF8.GetBytes(text),
            byte[] buffer => buffer,
            _ => throw new InvalidOperationException($"Native clipboard is missing {format}."),
        };
        WriteLine($"{format}\t{Convert.ToBase64String(bytes)}");
    }

    VerifyStandardImage(ClipboardPayload.Create(nonce)["Bitmap"]);
    WriteLine("STANDARD_IMAGE_OK");
}

static void WriteLine(string value) => Console.Out.WriteLineAsync(value).GetAwaiter().GetResult();

static void VerifyStandardImage(byte[] fixture)
{
    const int ImageHeaderBytes = 2 * sizeof(uint);
    const int SinglePixelPacketBytes = ImageHeaderBytes + 4;
    var result = NativeMethods.GetImage(out var pointer, out var length);
    if (result != 0 || pointer == IntPtr.Zero)
    {
        throw new InvalidOperationException($"Native clipboard image retrieval failed with status {result}.");
    }

    try
    {
        if (length < SinglePixelPacketBytes)
        {
            throw new InvalidOperationException("Native clipboard image packet is truncated.");
        }

        var packet = new byte[checked((int)length)];
        Marshal.Copy(pointer, packet, 0, packet.Length);
        var width = BinaryPrimitives.ReadUInt32LittleEndian(packet);
        var height = BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(sizeof(uint)));
        if (width != 1 || height != 1 || packet.Length != SinglePixelPacketBytes)
        {
            throw new InvalidOperationException($"Expected a 1x1 RGBA image; received {width}x{height} with {packet.Length - ImageHeaderBytes} pixel bytes.");
        }

        using var expected = SkiaSharp.SKBitmap.Decode(fixture)
            ?? throw new InvalidOperationException("The standard image fixture could not be decoded.");
        var color = expected.GetPixel(0, 0);
        ReadOnlySpan<byte> expectedPixel = [color.Red, color.Green, color.Blue, color.Alpha];
        if (!packet.AsSpan(ImageHeaderBytes).SequenceEqual(expectedPixel))
        {
            throw new InvalidOperationException("The native image pixel did not match the decoded clipboard fixture.");
        }
    }
    finally
    {
        NativeMethods.Free(pointer, length);
    }
}
