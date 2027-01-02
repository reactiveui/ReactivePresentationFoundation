// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace RPF.FontOracle;

/// <summary>Checks how WPF derives the public font version from OpenType naming records.</summary>
public sealed class GlyphTypefaceVersionContractTests
{
    /// <summary>The value parsed from the common fixture version name.</summary>
    private const double NamedVersion = 2.75;

    /// <summary>The common version name for the fixture's name ID 5 record.</summary>
    private const string VersionName = "Version 2.75";

    /// <summary>Version requires a completed initialization transaction.</summary>
    /// <param name="begin">Whether initialization has started.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VersionRequiresCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => face.Version).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>The name record determines Version independently of the head revision.</summary>
    /// <param name="revision">The raw 16.16 head revision.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0x00010000U)]
    [Arguments(0x00098000U)]
    public async Task NameRecordSuppliesVersionForDifferentHeadRevisions(uint revision)
    {
        var face = CreateFace(revision, new ControlledTrueTypeFont.VersionName(VersionName));
        await Assert.That(face.Version).IsEqualTo(NamedVersion);
    }

    /// <summary>A missing version name yields zero even when the head declares a revision.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task MissingVersionNameYieldsZero()
    {
        var face = CreateFace(0x00098000);
        await Assert.That(face.Version).IsEqualTo(0D);
    }

    /// <summary>Version parses the suffix following the final ASCII space using invariant floating-point syntax.</summary>
    /// <param name="version">The complete Windows English version record.</param>
    /// <param name="expected">The observed native version.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Culture("fr-FR")]
    [Arguments("3.25", 3.25)]
    [Arguments("7", 0D)]
    [Arguments("Version 7", 7D)]
    [Arguments("Version 12", 12D)]
    [Arguments("Version  3.25", 3.25)]
    [Arguments("Version 3.25 ", 0D)]
    [Arguments("Version\t3.25", 0D)]
    [Arguments("Version 3.25\t", 3.25)]
    [Arguments("Version\u00a03.25", 0D)]
    [Arguments("Version 3,25", 0D)]
    [Arguments("Version 1,234.5", 0D)]
    [Arguments("7\0tail", 0D)]
    [Arguments("Version 12\0tail", 12D)]
    [Arguments("Version 3.25;", 0D)]
    [Arguments("Version 3.25; Build 4.5", 4.5)]
    [Arguments("Build -3.25e+2", -325D)]
    [Arguments("Version Infinity", double.PositiveInfinity)]
    [Arguments("Version -Infinity", double.NegativeInfinity)]
    [Arguments("Version 1e1000", double.PositiveInfinity)]
    public async Task VersionNameUsesInvariantFloatingPointSuffix(string version, double expected)
    {
        var face = CreateFace(0x00010000, new ControlledTrueTypeFont.VersionName(version));
        await Assert.That(face.Version).IsEqualTo(expected);
    }

    /// <summary>A NaN suffix retains its floating-point value.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task NaNVersionSuffixYieldsNaN()
    {
        var face = CreateFace(0x00010000, new ControlledTrueTypeFont.VersionName("Version NaN"));
        await Assert.That(double.IsNaN(face.Version)).IsTrue();
    }

    /// <summary>Duplicate records for the same platform, encoding, and language use the first physical record.</summary>
    /// <param name="first">The numeric suffix of the first record.</param>
    /// <param name="second">The numeric suffix of the second record.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(2.5, 6.5)]
    [Arguments(6.5, 2.5)]
    public async Task DuplicateVersionNamesUseTheFirstRecord(double first, double second)
    {
        var face = CreateFace(
            0x00010000,
            new ControlledTrueTypeFont.VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {first}")),
            new ControlledTrueTypeFont.VersionName(string.Create(CultureInfo.InvariantCulture, $"Version {second}")));
        await Assert.That(face.Version).IsEqualTo(first);
    }

    /// <summary>A Macintosh English version name supplies the version when no Windows name exists.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task MacintoshEnglishVersionNameSuppliesVersion()
    {
        var face = CreateFace(0x00010000, new ControlledTrueTypeFont.VersionName(VersionName, Platform: 1, Encoding: 0, Language: 0));
        await Assert.That(face.Version).IsEqualTo(NamedVersion);
    }

    /// <summary>Windows English version names take precedence over Mac English names in either order.</summary>
    /// <param name="windowsFirst">Whether the Windows record appears first.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WindowsEnglishVersionNameTakesPrecedenceOverMacEnglish(bool windowsFirst)
    {
        const double windowsVersion = 2.5;
        var windows = new ControlledTrueTypeFont.VersionName("Version 2.5");
        var mac = new ControlledTrueTypeFont.VersionName("Version 6.5", Platform: 1, Encoding: 0, Language: 0);
        var face = CreateFace(0x00010000, windowsFirst ? [windows, mac] : [mac, windows]);
        await Assert.That(face.Version).IsEqualTo(windowsVersion);
    }

    /// <summary>Version names remain usable with an unrecognized name table format.</summary>
    /// <param name="nameFormat">The raw name table format field.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(0xFFFF)]
    public async Task UnrecognizedNameTableFormatPreservesVersionName(int nameFormat)
    {
        var bytes = ControlledTrueTypeFont.CreateVersion(0x00010000, nameFormat, new ControlledTrueTypeFont.VersionName(VersionName));
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        await Assert.That(face.Version).IsEqualTo(NamedVersion);
    }

    /// <summary>An incomplete UTF-16 code unit at the end of a version name is ignored.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OddVersionNameLengthDiscardsTrailingByte()
    {
        const int trailingByteCount = 1;
        var face = CreateFace(
            0x00010000,
            new ControlledTrueTypeFont.VersionName($"{VersionName}X", DeclaredLength: (VersionName.Length * sizeof(char)) + trailingByteCount));
        await Assert.That(face.Version).IsEqualTo(NamedVersion);
    }

    /// <summary>A version name with no complete UTF-16 code unit still takes precedence over a later duplicate.</summary>
    /// <param name="declaredLength">The declared byte length of the first version name.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task EmptyVersionNameTakesPrecedenceOverLaterDuplicate(int declaredLength)
    {
        var face = CreateFace(
            0x00010000,
            new ControlledTrueTypeFont.VersionName("X", DeclaredLength: declaredLength),
            new ControlledTrueTypeFont.VersionName(VersionName));
        await Assert.That(face.Version).IsEqualTo(0D);
    }

    /// <summary>A later duplicate supplies the version when the first record exceeds string storage.</summary>
    /// <param name="declaredLength">An optional override for the first record's byte length.</param>
    /// <param name="declaredOffset">An optional override for the first record's string offset.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0xFFFF, null)]
    [Arguments(null, 0xFFFF)]
    public async Task OutOfBoundsVersionNameIsSkipped(int? declaredLength, int? declaredOffset)
    {
        var face = CreateFace(
            0x00010000,
            new ControlledTrueTypeFont.VersionName("Version 6.5", DeclaredLength: declaredLength, DeclaredOffset: declaredOffset),
            new ControlledTrueTypeFont.VersionName(VersionName));
        await Assert.That(face.Version).IsEqualTo(NamedVersion);
    }

    /// <summary>Writes an independently named font for the native font-cache lifetime.</summary>
    /// <param name="revision">The raw 16.16 head revision.</param>
    /// <param name="versions">The replacement name ID 5 records.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(uint revision, params ControlledTrueTypeFont.VersionName[] versions) =>
        new(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateVersion(revision, versions)).Uri);
}
