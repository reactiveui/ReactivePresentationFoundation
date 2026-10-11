// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies independent clipboard representations and snapshot ownership.</summary>
public sealed class ClipboardDataTests
{
    /// <summary>The expected number of independently advertised formats.</summary>
    private const int ExpectedFormatCount = 5;

    /// <summary>The first source payload byte.</summary>
    private const byte OriginalFirstByte = 1;

    /// <summary>The second source payload byte.</summary>
    private const byte OriginalSecondByte = 2;

    /// <summary>The third source payload byte.</summary>
    private const byte OriginalThirdByte = 3;

    /// <summary>The caller's replacement payload byte.</summary>
    private const byte MutatedPayloadByte = 9;

    /// <summary>The original independent payload.</summary>
    private static readonly byte[] InitialPayload =
    [
        OriginalFirstByte,
        OriginalSecondByte,
        OriginalThirdByte,
    ];

    /// <summary>Publishing formats does not replace other representations.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MultipleFormatsRemainIndependent()
    {
        var data = new DataObject(DataFormats.UnicodeText, "Hello 世界 😀");
        data.SetData(DataFormats.Rtf, "{\\rtf1 Hello}");
        data.SetData(DataFormats.Html, "<b>Hello</b>");
        data.SetData(DataFormats.Xaml, "<FlowDocument />");
        data.SetData(DataFormats.XamlPackage, InitialPayload);
        await Assert.That(data.GetData(DataFormats.UnicodeText)).IsEqualTo("Hello 世界 😀");
        await Assert.That(data.GetData(DataFormats.Rtf)).IsEqualTo("{\\rtf1 Hello}");
        await Assert.That(data.GetData(DataFormats.Html)).IsEqualTo("<b>Hello</b>");
        await Assert.That(data.GetFormats(false).Length).IsEqualTo(ExpectedFormatCount);
    }

    /// <summary>Text aliases respect conversion opt-out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextConversionCanBeDisabled()
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, "text", false);
        await Assert.That(data.GetDataPresent(DataFormats.Text)).IsFalse();
        var snapshot = new DataObject(data);
        await Assert.That(snapshot.GetDataPresent(DataFormats.Text)).IsFalse();
        data.SetData(DataFormats.UnicodeText, "text", true);
        await Assert.That(data.GetData(DataFormats.Text)).IsEqualTo("text");
        await Assert.That(data.GetDataPresent(DataFormats.Text, false)).IsFalse();
    }

    /// <summary>Caller byte-array changes cannot mutate stored or returned payloads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BytePayloadsHaveSnapshotOwnership()
    {
        var bytes = (byte[])InitialPayload.Clone();
        var data = new DataObject(DataFormats.XamlPackage, bytes);
        bytes[0] = MutatedPayloadByte;
        var first = await Assert.That(data.GetData(DataFormats.XamlPackage)).IsTypeOf<byte[]>()
            ?? throw new InvalidOperationException("The stored payload must be a byte array.");
        first[1] = MutatedPayloadByte;
        var second = await Assert.That(data.GetData(DataFormats.XamlPackage)).IsTypeOf<byte[]>()
            ?? throw new InvalidOperationException("The returned payload must be a byte array.");
        await Assert.That(second[0]).IsEqualTo(OriginalFirstByte);
        await Assert.That(second[1]).IsEqualTo(OriginalSecondByte);
    }
}
