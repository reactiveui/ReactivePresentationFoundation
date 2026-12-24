// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks field query results observed on Windows Desktop 11.0.0.</summary>
public sealed class BitmapMetadataNativeFieldsTests
{
    /// <summary>The unknown descriptor field.</summary>
    private const string UnknownQuery = "/Unknown";

    /// <summary>The descriptor width.</summary>
    private const string WidthQuery = "/Width";

    /// <summary>An empty image descriptor accepts queries for unknown fields.</summary>
    /// <param name="query">The absent field.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("/Delay")]
    [Arguments("/delay")]
    [Arguments("/Disposal")]
    [Arguments("/UserInputFlag")]
    [Arguments("/TransparencyFlag")]
    [Arguments("/TransparentColorIndex")]
    public async Task EmptyImageDescriptorUnknownFieldReturnsNull(string query)
    {
        var metadata = new BitmapMetadata("imgdesc");
        await Assert.That(metadata.GetQuery(query)).IsNull();
        await Assert.That(metadata.ContainsQuery(query)).IsFalse();
    }

    /// <summary>A standalone GIF block does not resolve nested block paths.</summary>
    /// <param name="format">The standalone block.</param>
    /// <param name="query">The nested query.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("logscrdesc", "/imgdesc/Width")]
    [Arguments("grctlext", "/grctlext/Delay")]
    [Arguments("grctlext", "/GRCTLEXT/Delay")]
    [Arguments("imgdesc", "/grctlext/Delay")]
    [Arguments("imgdesc", "/GRCTLEXT/Delay")]
    public async Task NestedBlockQueryReturnsNull(string format, string query)
    {
        var metadata = new BitmapMetadata(format);
        await Assert.That(metadata.GetQuery(query)).IsNull();
        await Assert.That(metadata.ContainsQuery(query)).IsFalse();
        await Assert.That(() => metadata.SetQuery(query, (ushort)1)).ThrowsExactly<ArgumentException>();
        metadata.RemoveQuery(query);
    }

    /// <summary>Writing a valid field initializes the descriptor and changes unknown-field handling.</summary>
    /// <param name="format">The GIF descriptor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("logscrdesc")]
    [Arguments("imgdesc")]
    public async Task DescriptorInitializesOnFirstValidWrite(string format)
    {
        var metadata = new BitmapMetadata(format);
        await Assert.That(metadata.GetQuery(UnknownQuery)).IsNull();
        await Assert.That(() => metadata.SetQuery(WidthQuery, "invalid")).ThrowsExactly<ArgumentException>();
        await Assert.That(metadata.ContainsQuery(WidthQuery)).IsFalse();
        metadata.SetQuery(WidthQuery, (ushort)1);
        await Assert.That(metadata.GetQuery("/width")).IsEqualTo((ushort)1);
        await Assert.That(metadata.GetQuery("/Height")).IsEqualTo((ushort)0);
        await Assert.That(() => metadata.GetQuery(UnknownQuery)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.ContainsQuery(UnknownQuery)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => metadata.RemoveQuery(WidthQuery)).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>A logical screen has a six-byte signature and typed defaults in field order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScreenDescriptorHasTypedDefaults()
    {
        const int SignatureLength = 6;
        var metadata = new BitmapMetadata("logscrdesc");
        metadata.SetQuery(WidthQuery, (ushort)1);
        await Assert.That((byte[])metadata.GetQuery("/Signature")).IsEquivalentTo(new byte[SignatureLength]);
        await Assert.That((bool)metadata.GetQuery("/GlobalColorTableFlag")).IsFalse();
        await Assert.That(metadata.GetQuery("/ColorResolution")).IsEqualTo((byte)0);
        await Assert.That(string.Join(",", metadata))
            .IsEqualTo("/Signature,/Width,/Height,/GlobalColorTableFlag,/ColorResolution,/SortFlag,/GlobalColorTableSize,/BackgroundColorIndex,/PixelAspectRatio");
    }
}
