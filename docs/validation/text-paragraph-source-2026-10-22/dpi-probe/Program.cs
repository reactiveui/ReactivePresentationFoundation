// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

/// <summary>Runs one isolated-process probe for the managed text DPI defaults.</summary>
internal static class Program
{
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";
    private const double DefaultScale = 1.0;

    /// <summary>Checks construction-time defaults and explicit per-instance behavior.</summary>
    /// <param name="args">One of: scale, late, invalid, unavailable.</param>
    /// <returns>Zero when the selected probe passes.</returns>
    private static int Main(string[] args)
    {
        if (args.Length != 1)
        {
            return 2;
        }

        switch (args[0])
        {
            case "scale":
                AppContext.SetData(SystemPixelsPerDipKey, 1.5d);
                return CheckNewInstances(1.5d);
            case "late":
            {
                var earlyProperties = new ProbeTextRunProperties();
                var earlySource = new ProbeTextSource();
                AppContext.SetData(SystemPixelsPerDipKey, 1.5d);
                if (!IsScale(earlyProperties.PixelsPerDip, DefaultScale) || !IsScale(earlySource.PixelsPerDip, DefaultScale))
                {
                    return 3;
                }

                return CheckNewInstances(1.5d);
            }
            case "invalid":
                AppContext.SetData(SystemPixelsPerDipKey, double.NaN);
                return CheckNewInstances(DefaultScale);
            case "zero":
                AppContext.SetData(SystemPixelsPerDipKey, 0D);
                return CheckNewInstances(DefaultScale);
            case "negative":
                AppContext.SetData(SystemPixelsPerDipKey, -1D);
                return CheckNewInstances(DefaultScale);
            case "infinite":
                AppContext.SetData(SystemPixelsPerDipKey, double.PositiveInfinity);
                return CheckNewInstances(DefaultScale);
            case "wrong-type":
                AppContext.SetData(SystemPixelsPerDipKey, "1.5");
                return CheckNewInstances(DefaultScale);
            case "unavailable":
                return CheckNewInstances(DefaultScale);
            default:
                return 2;
        }
    }

    /// <summary>Checks both new object defaults and the public explicit setter.</summary>
    /// <param name="expectedScale">The expected default pixels-per-DIP value.</param>
    /// <returns>Zero on success; otherwise a distinct failure code.</returns>
    private static int CheckNewInstances(double expectedScale)
    {
        var properties = new ProbeTextRunProperties();
        var source = new ProbeTextSource();
        if (!IsScale(properties.PixelsPerDip, expectedScale) || !IsScale(source.PixelsPerDip, expectedScale))
        {
            return 4;
        }

        properties.PixelsPerDip = 2.25d;
        source.PixelsPerDip = 2.25d;
        return IsScale(properties.PixelsPerDip, 2.25d) && IsScale(source.PixelsPerDip, 2.25d) ? 0 : 5;
    }

    /// <summary>Compares scale values without introducing a tolerance.</summary>
    /// <param name="actual">The observed value.</param>
    /// <param name="expected">The expected value.</param>
    /// <returns>True when the values match exactly.</returns>
    private static bool IsScale(double actual, double expected) => actual.Equals(expected);

    /// <summary>Provides the abstract text properties required by the DPI probe.</summary>
    private sealed class ProbeTextRunProperties : TextRunProperties
    {
        /// <inheritdoc/>
        public override Typeface Typeface => new("Example");

        /// <inheritdoc/>
        public override double FontRenderingEmSize => 12.0d;

        /// <inheritdoc/>
        public override double FontHintingEmSize => 12.0d;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => new();

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null;
    }

    /// <summary>Provides the abstract text source members required by the DPI probe.</summary>
    private sealed class ProbeTextSource : TextSource
    {
        /// <inheritdoc/>
        public override TextRun GetTextRun(int textSourceCharacterIndex) => null;

        /// <inheritdoc/>
        public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) => null;

        /// <inheritdoc/>
        public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
    }
}
