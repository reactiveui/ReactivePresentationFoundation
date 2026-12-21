// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the system font catalogue: its member count, its default values, and the identity of its resource keys.</summary>
public sealed class SystemFontsTests
{
    /// <summary>The number of public static members that the system font catalogue exposes.</summary>
    private const int ExpectedMemberCount = 60;

    /// <summary>The default system font size, in device-independent units.</summary>
    private const double DefaultFontSize = 12;

    /// <summary>The standard AppKit system font size in points.</summary>
    private const double MacSystemFontSize = 13;

    /// <summary>The number of public static members is the WPF count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CatalogueExposesTheWpfMemberCount()
    {
        var count = typeof(SystemFonts).GetProperties(BindingFlags.Public | BindingFlags.Static).Length;
        await Assert.That(count).IsEqualTo(ExpectedMemberCount);
    }

    /// <summary>The caption font follows the host defaults, including the semibold AppKit caption.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptionFontHasTheDefaultSettings()
    {
        var mac = OperatingSystem.IsMacOS();
        await Assert.That(SystemFonts.CaptionFontFamily.Source).IsEqualTo(mac ? "Helvetica Neue" : "Segoe UI");
        await Assert.That(SystemFonts.CaptionFontSize).IsEqualTo(mac ? MacSystemFontSize : DefaultFontSize);
        await Assert.That(SystemFonts.CaptionFontStyle).IsEqualTo(FontStyles.Normal);
        await Assert.That(SystemFonts.CaptionFontWeight).IsEqualTo(mac ? FontWeights.SemiBold : FontWeights.Normal);
        await Assert.That(SystemFonts.CaptionFontTextDecorations.Count).IsEqualTo(0);
    }

    /// <summary>A resource key reports the name of the property it identifies, and the same key is returned on each read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceKeysCarryTheirPropertyName()
    {
        await Assert.That(SystemFonts.MessageFontSizeKey.ToString()).IsEqualTo(nameof(SystemFonts.MessageFontSize));
        await Assert.That(SystemFonts.MessageFontSizeKey).IsSameReferenceAs(SystemFonts.MessageFontSizeKey);
    }
}
