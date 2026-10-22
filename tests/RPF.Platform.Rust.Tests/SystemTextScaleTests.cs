// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.TextFormatting;

namespace RPF.Platform.Rust.Tests;

/// <summary>Checks the native system-scale query and text-default bootstrap integration.</summary>
public sealed class SystemTextScaleTests
{
    /// <summary>Identifies the private process-scale bridge.</summary>
    private const string ScaleKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>Indicates that no system display scale is available.</summary>
    private const int Unavailable = -4;

    /// <summary>The query works without constructing or identifying a window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeQueryRequiresNoWindow()
    {
        var status = NativeMethods.GetSystemScale(out var scale);
        await Assert.That(status is 0 or Unavailable).IsTrue();
        if (status == Unavailable)
        {
            return;
        }

        await Assert.That(double.IsFinite(scale) && scale > 0).IsTrue();
    }

    /// <summary>Bootstrap publishes the native scale before future text objects are constructed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BootstrapSuppliesTextConstructionDefaults()
    {
        var status = NativeMethods.GetSystemScale(out var scale);
        await Assert.That(status is 0 or Unavailable).IsTrue();
        var expected = status == 0 ? scale : 1;
        RustWpfBootstrap.Initialize();
        await Assert.That((double)AppContext.GetData(ScaleKey)!).IsEqualTo(expected);
        await Assert.That(new Source().PixelsPerDip).IsEqualTo(expected);
        await Assert.That(new Properties().PixelsPerDip).IsEqualTo(expected);
    }

    /// <summary>Supplies the abstract callbacks without invoking a formatter.</summary>
    private sealed class Source : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => new TextEndOfLine(1);

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) => new(0, new(CultureInfo.InvariantCulture, default));

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }

    /// <summary>Supplies the abstract run-property slots for construction-time DPI checks.</summary>
    private sealed class Properties : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => 1;

        /// <inheritdoc/>
        public override double FontHintingEmSize => 1;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations { get; } = new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => Brushes.Transparent;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects { get; } = new();
    }
}
