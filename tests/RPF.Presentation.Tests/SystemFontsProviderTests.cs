// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
namespace RPF.Presentation.Tests;

/// <summary>Verifies the system fonts follow the fonts of the desktop and resolve to families that are installed.</summary>
[NotInParallel]
public sealed class SystemFontsProviderTests
{
    /// <summary>A family the test machines have, which the font collection of the system lists.</summary>
    private const string InstalledFamily = "DejaVu Sans";

    /// <summary>A family no machine has.</summary>
    private const string MissingFamily = "No Such Family For Tests";

    /// <summary>The family of the portable default fonts.</summary>
    private const string DefaultFamily = "Segoe UI";

    /// <summary>The size the portable default fonts have.</summary>
    private const double DefaultSize = 12;

    /// <summary>The number of decorations of an underlined and struck-through font.</summary>
    private const int TwoDecorations = 2;

    /// <summary>The size of the caption font the tests report.</summary>
    private const double CaptionSize = 15;

    /// <summary>The size of the message font the tests report.</summary>
    private const double MessageSize = 14;

    /// <summary>Verifies each font follows its description: family, size, weight, style and decorations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontsFollowTheirDescription()
    {
        var source = new FakeMetricsSource();
        source.SetFont(SystemFontRole.Caption, new(InstalledFamily, CaptionSize, FontWeights.Bold, FontStyles.Normal));
        source.SetFont(SystemFontRole.Message, new(InstalledFamily, MessageSize, FontWeights.Light, FontStyles.Italic, IsUnderlined: true, IsStrikethrough: true));
        string captionFamily;
        double captionSize;
        FontWeight captionWeight;
        FontStyle messageStyle;
        TextDecorationCollection messageDecorations;
        TextDecorationCollection captionDecorations;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            captionFamily = SystemFonts.CaptionFontFamily.Source;
            captionSize = SystemFonts.CaptionFontSize;
            captionWeight = SystemFonts.CaptionFontWeight;
            messageStyle = SystemFonts.MessageFontStyle;
            messageDecorations = SystemFonts.MessageFontTextDecorations;
            captionDecorations = SystemFonts.CaptionFontTextDecorations;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(captionFamily).IsEqualTo(InstalledFamily);
        await Assert.That(captionSize).IsEqualTo(CaptionSize);
        await Assert.That(captionWeight).IsEqualTo(FontWeights.Bold);
        await Assert.That(messageStyle).IsEqualTo(FontStyles.Italic);
        await Assert.That(messageDecorations.Count).IsEqualTo(TwoDecorations);
        await Assert.That(captionDecorations.Count).IsEqualTo(0);
        await Assert.That(messageDecorations.IsFrozen).IsTrue();
    }

    /// <summary>Verifies a family the system does not have gives the portable default family and a font the source does not have gives the portable default font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFamilyAndMissingFontGiveThePortableDefaults()
    {
        var source = new FakeMetricsSource();
        source.SetFont(SystemFontRole.Menu, new(MissingFamily, MessageSize, FontWeights.Normal, FontStyles.Normal));
        string menuFamily;
        double menuSize;
        string statusFamily;
        double statusSize;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            menuFamily = SystemFonts.MenuFontFamily.Source;
            menuSize = SystemFonts.MenuFontSize;
            statusFamily = SystemFonts.StatusFontFamily.Source;
            statusSize = SystemFonts.StatusFontSize;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(menuFamily).IsEqualTo(DefaultFamily);
        await Assert.That(menuSize).IsEqualTo(MessageSize);
        await Assert.That(statusFamily).IsEqualTo(DefaultFamily);
        await Assert.That(statusSize).IsEqualTo(DefaultSize);
    }

    /// <summary>Verifies a font is the same object until the desktop changes it, and the resource keys follow the change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontIsTheSameObjectUntilItChangesAndTheKeysFollow()
    {
        var source = new FakeMetricsSource();
        source.SetFont(SystemFontRole.Message, new(InstalledFamily, MessageSize, FontWeights.Normal, FontStyles.Normal));
        FontFamily first;
        FontFamily again;
        object? sizeBefore;
        object? sizeAfter;
        double changedSize;
        try
        {
            PresentationRuntime.SystemMetricsSource = source;
            first = SystemFonts.MessageFontFamily;
            again = SystemFonts.MessageFontFamily;
            sizeBefore = new Border().TryFindResource(SystemFonts.MessageFontSizeKey);
            source.SetFont(SystemFontRole.Message, new(InstalledFamily, CaptionSize, FontWeights.Normal, FontStyles.Normal));
            PresentationRuntime.NotifySystemSettingsChanged();
            sizeAfter = new Border().TryFindResource(SystemFonts.MessageFontSizeKey);
            changedSize = SystemFonts.MessageFontSize;
        }
        finally
        {
            PresentationRuntime.SystemMetricsSource = null;
        }

        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(sizeBefore).IsEqualTo(MessageSize);
        await Assert.That(sizeAfter).IsEqualTo(CaptionSize);
        await Assert.That(changedSize).IsEqualTo(CaptionSize);
    }
}
#endif
