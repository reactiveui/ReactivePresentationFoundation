// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks WPF embedding-rights decoding against independent SFNT fixtures.</summary>
public sealed class GlyphTypefaceEmbeddingContractTests
{
    /// <summary>Permissions prefer editable, then preview/print, then restricted; restricted ignores modifiers.</summary>
    /// <param name="flags">The independent OS/2 fsType word.</param>
    /// <param name="expected">The observed WPF rights.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x0000, FontEmbeddingRight.Installable)]
    [Arguments(0x0002, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0004, FontEmbeddingRight.PreviewAndPrint)]
    [Arguments(0x0006, FontEmbeddingRight.PreviewAndPrint)]
    [Arguments(0x0008, FontEmbeddingRight.Editable)]
    [Arguments(0x000A, FontEmbeddingRight.Editable)]
    [Arguments(0x000C, FontEmbeddingRight.Editable)]
    [Arguments(0x000E, FontEmbeddingRight.Editable)]
    [Arguments(0x0100, FontEmbeddingRight.InstallableButNoSubsetting)]
    [Arguments(0x0102, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0104, FontEmbeddingRight.PreviewAndPrintButNoSubsetting)]
    [Arguments(0x0106, FontEmbeddingRight.PreviewAndPrintButNoSubsetting)]
    [Arguments(0x0108, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x010A, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x010C, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x010E, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x0200, FontEmbeddingRight.InstallableButWithBitmapsOnly)]
    [Arguments(0x0202, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0204, FontEmbeddingRight.PreviewAndPrintButWithBitmapsOnly)]
    [Arguments(0x0206, FontEmbeddingRight.PreviewAndPrintButWithBitmapsOnly)]
    [Arguments(0x0208, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x020A, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x020C, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x020E, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x0300, FontEmbeddingRight.InstallableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0302, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0304, FontEmbeddingRight.PreviewAndPrintButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0306, FontEmbeddingRight.PreviewAndPrintButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0308, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x030A, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x030C, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x030E, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0001, FontEmbeddingRight.Installable)]
    [Arguments(0x8000, FontEmbeddingRight.Installable)]
    [Arguments(0xFCF1, FontEmbeddingRight.Installable)]
    [Arguments(0xFFFF, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    public async Task EmbeddingFlagsMatchNativePermissionsAndModifiers(int flags, FontEmbeddingRight expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateEmbedding(flags));
        await Assert.That(face.EmbeddingRights).IsEqualTo(expected);
    }

    /// <summary>Absent OS/2 data retains the restricted default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingOs2TableUsesRestrictedLicense()
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateEmbedding(0, tableLength: null));
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.RestrictedLicense);
    }

    /// <summary>OS/2 tables ending before the high fsType byte retain the restricted default.</summary>
    /// <param name="length">The independent declared and physical table size before alignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    [Arguments(7)]
    [Arguments(8)]
    public async Task TruncatedOs2TableUsesRestrictedLicense(int length)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateEmbedding(0x0308, tableLength: length));
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.RestrictedLicense);
    }

    /// <summary>A nine-byte table reads the physical alignment byte as the low fsType byte.</summary>
    /// <param name="flags">The surviving high fsType byte.</param>
    /// <param name="padding">The independent physical low byte outside the declared table.</param>
    /// <param name="expected">The observed native rights.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x0000, 0x00, FontEmbeddingRight.Installable)]
    [Arguments(0x0000, 0x01, FontEmbeddingRight.Installable)]
    [Arguments(0x0000, 0x02, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0000, 0x04, FontEmbeddingRight.PreviewAndPrint)]
    [Arguments(0x0000, 0x08, FontEmbeddingRight.Editable)]
    [Arguments(0x0000, 0x0E, FontEmbeddingRight.Editable)]
    [Arguments(0x0000, 0xFF, FontEmbeddingRight.Editable)]
    [Arguments(0x0100, 0x00, FontEmbeddingRight.InstallableButNoSubsetting)]
    [Arguments(0x0100, 0x01, FontEmbeddingRight.InstallableButNoSubsetting)]
    [Arguments(0x0100, 0x02, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0100, 0x04, FontEmbeddingRight.PreviewAndPrintButNoSubsetting)]
    [Arguments(0x0100, 0x08, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x0100, 0x0E, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x0100, 0xFF, FontEmbeddingRight.EditableButNoSubsetting)]
    [Arguments(0x0200, 0x00, FontEmbeddingRight.InstallableButWithBitmapsOnly)]
    [Arguments(0x0200, 0x01, FontEmbeddingRight.InstallableButWithBitmapsOnly)]
    [Arguments(0x0200, 0x02, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0200, 0x04, FontEmbeddingRight.PreviewAndPrintButWithBitmapsOnly)]
    [Arguments(0x0200, 0x08, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x0200, 0x0E, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x0200, 0xFF, FontEmbeddingRight.EditableButWithBitmapsOnly)]
    [Arguments(0x0300, 0x00, FontEmbeddingRight.InstallableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0300, 0x01, FontEmbeddingRight.InstallableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0300, 0x02, FontEmbeddingRight.RestrictedLicense)]
    [Arguments(0x0300, 0x04, FontEmbeddingRight.PreviewAndPrintButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0300, 0x08, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0300, 0x0E, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x0300, 0xFF, FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly)]
    [Arguments(0x030E, 0x00, FontEmbeddingRight.InstallableButNoSubsettingAndWithBitmapsOnly)]
    public async Task NineByteOs2TableUsesPhysicalPadding(int flags, int padding, FontEmbeddingRight expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateEmbedding(flags, tableLength: 9, paddingByte: checked((byte)padding)));
        await Assert.That(face.EmbeddingRights).IsEqualTo(expected);
    }

    /// <summary>Complete fsType bytes suffice even when a version-four table is shorter than its formal layout.</summary>
    /// <param name="length">The independent declared OS/2 byte length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(10)]
    [Arguments(11)]
    [Arguments(12)]
    [Arguments(78)]
    [Arguments(96)]
    [Arguments(100)]
    public async Task ShortVersionFourTableWithCompleteFlagsIsDecoded(int length)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateEmbedding(0x030E, tableLength: length));
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.EditableButNoSubsettingAndWithBitmapsOnly);
    }

    /// <summary>Previously read embedding rights remain attached to the face after its source path is replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedEmbeddingRightsSurviveSourceReplacement()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateEmbedding(0x0008));
        var face = new GlyphTypeface(fixture.Uri);

        // WPF can reopen the original file on the first rights read, so read it before moving the file.
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-embedding-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, ControlledTrueTypeFont.CreateEmbedding(0x0002));
        await Assert.That(face.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
    }

    /// <summary>Reading embedding rights requires a completed initialization transaction.</summary>
    /// <param name="begin">Whether initialization has started.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmbeddingRightsRequireCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => face.EmbeddingRights).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Writes an independently named font and retains its file for native font-cache lifetime.</summary>
    /// <param name="bytes">The independent fixture bytes.</param>
    /// <returns>The initialized font face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
