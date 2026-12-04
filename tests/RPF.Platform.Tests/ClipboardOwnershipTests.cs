// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Platform.Tests;

/// <summary>Checks that the managed clipboard backend asks a backend that knows its ownership instead of comparing packets.</summary>
public sealed class ClipboardOwnershipTests
{
    /// <summary>The text another application put on the clipboard.</summary>
    private const string Foreign = "foreign";

    /// <summary>The number of reads of the lost ownership test.</summary>
    private const int TwoReads = 2;

    /// <summary>The bytes of the foreign text.</summary>
    private static readonly byte[] ForeignBytes = "foreign"u8.ToArray();

    /// <summary>The native packet holds other data, but the backend says the published data is still current: the published object is returned without reading.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CurrentOwnershipReturnsThePublishedObjectWithoutReading()
    {
        var native = new OwnedClipboardBackend();
        var backend = new PlatformClipboardBackend(native);
        var data = new DataObject(DataFormats.UnicodeText, "one");
        backend.SetDataObject(data, false);
        native.Current = true;
        native.Packet = ClipboardPacket.Encode([("UnicodeText", ForeignBytes)]);
        native.Reads = 0;

        var current = backend.GetDataObject();

        await Assert.That(ReferenceEquals(current, data)).IsTrue();
        await Assert.That(native.Reads).IsEqualTo(0);
    }

    /// <summary>A backend that says the data is no longer current is read, and a flushed copy that still has the same packet returns the published object.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task LostOwnershipReadsTheClipboard()
    {
        var native = new OwnedClipboardBackend();
        var backend = new PlatformClipboardBackend(native);
        var data = new DataObject(DataFormats.UnicodeText, "one");
        backend.SetDataObject(data, true);
        native.Current = false;

        var flushed = backend.GetDataObject();
        native.Packet = ClipboardPacket.Encode([("UnicodeText", ForeignBytes)]);
        var replaced = backend.GetDataObject();

        await Assert.That(ReferenceEquals(flushed, data)).IsTrue();
        await Assert.That(ReferenceEquals(replaced, data)).IsFalse();
        await Assert.That(replaced.GetData(DataFormats.UnicodeText)).IsEqualTo(Foreign);
        await Assert.That(native.Reads).IsEqualTo(TwoReads);
    }

    /// <summary>A native backend whose clipboard is a packet held in memory and whose ownership is scripted.</summary>
    private sealed class OwnedClipboardBackend : InertWindowBackend, INativeWindowBackend, INativeClipboardOwnership
    {
        /// <summary>The status of a clipboard that holds nothing.</summary>
        private const int Empty = -2;

        /// <summary>Gets or sets the stored packet, or null when empty.</summary>
        internal byte[]? Packet { get; set; }

        /// <summary>Gets or sets a value indicating whether the published data is still current.</summary>
        internal bool Current { get; set; }

        /// <summary>Gets or sets the number of times the packet was read.</summary>
        internal int Reads { get; set; }

        /// <inheritdoc />
        public new int GetClipboard(out byte[]? packet)
        {
            Reads++;
            packet = Packet;
            return Packet is null ? Empty : 0;
        }

        /// <inheritdoc />
        public new int SetClipboard(ReadOnlySpan<byte> packet, bool persist)
        {
            Packet = packet.ToArray();
            return 0;
        }

        /// <inheritdoc />
        public new int ClearClipboard()
        {
            Packet = null;
            return 0;
        }

        /// <inheritdoc />
        public bool IsClipboardCurrent() => Current;
    }
}
