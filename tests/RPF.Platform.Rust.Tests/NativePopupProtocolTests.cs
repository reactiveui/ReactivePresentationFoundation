// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Checks fixed-width popup ABI packets and rejection without native allocation.</summary>
public sealed class NativePopupProtocolTests
{
    /// <summary>The version rejected by the version-one popup ABI.</summary>
    private const uint IncompatibleVersion = 2;

    /// <summary>The version rejected by the version-two geometry ABI.</summary>
    private const uint IncompatibleGeometryVersion = 3;

    /// <summary>The native packet incompatibility result.</summary>
    private const int IncompatiblePacket = -2;

    /// <summary>Checks managed and native geometry packet compatibility.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeometryPacketsRejectIncompatibleAndForeignRequests()
    {
        const uint PacketSize = 80;
        await Assert.That(Unsafe.SizeOf<NativeWindowGeometry>()).IsEqualTo((int)PacketSize);
        await Assert.That(NativeMethods.GetGeometry(ulong.MaxValue, IncompatibleGeometryVersion, PacketSize, out _)).IsEqualTo(IncompatiblePacket);
        await Assert.That(NativeMethods.GetGeometry(ulong.MaxValue, 1, PacketSize - 1, out _)).IsEqualTo(IncompatiblePacket);
        await Assert.That(NativeMethods.GetGeometry(ulong.MaxValue, 1, PacketSize, out _)).IsEqualTo(-1);
        await Assert.That(NativeMethods.SupportsPopup(ulong.MaxValue)).IsEqualTo(-1);
    }

    /// <summary>Rejects bad configuration fields before acquiring any OS surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupPacketsRejectMalformedCreation()
    {
        const uint PacketSize = 48;
        const double PopupWidth = 100;
        const double PopupHeight = 50;
        await Assert.That(Unsafe.SizeOf<NativePopupConfiguration>()).IsEqualTo((int)PacketSize);
        var configuration = new NativePopupConfiguration { Version = 1, Width = PopupWidth, Height = PopupHeight };
        byte[] title = "popup"u8.ToArray();
        await Assert.That(NativeMethods.CreatePopup(ulong.MaxValue, title, (uint)title.Length, IncompatibleVersion, PacketSize, in configuration, out _)).IsEqualTo(IncompatiblePacket);
        configuration.Reserved = 1;
        await Assert.That(NativeMethods.CreatePopup(ulong.MaxValue, title, (uint)title.Length, 1, PacketSize, in configuration, out _)).IsEqualTo(IncompatiblePacket);
        configuration.Reserved = 0;
        configuration.X = double.NaN;
        await Assert.That(NativeMethods.CreatePopup(ulong.MaxValue, title, (uint)title.Length, 1, PacketSize, in configuration, out _)).IsEqualTo(-1);
    }
}
