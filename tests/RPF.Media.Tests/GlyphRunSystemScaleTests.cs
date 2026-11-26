// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that the constructors that take no display scale use the system scale the platform published for the process.</summary>
[NotInParallel]
public sealed class GlyphRunSystemScaleTests
{
    /// <summary>The key under which the platform publishes the system scale.</summary>
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>The number of parameters of the legacy constructor.</summary>
    private const int LegacyParameterCount = 13;

    /// <summary>A display scale of 150 percent.</summary>
    private const double PublishedScale = 1.5;

    /// <summary>The default constructor takes the published system scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConstructorUsesTheSystemScale()
    {
        var previous = AppContext.GetData(SystemPixelsPerDipKey);
        AppContext.SetData(SystemPixelsPerDipKey, PublishedScale);
        try
        {
            await Assert.That(ReadDefaultScale()).IsEqualTo((float)PublishedScale);
        }
        finally
        {
            AppContext.SetData(SystemPixelsPerDipKey, previous);
        }
    }

    /// <summary>The default constructor uses a scale of one before a platform published a scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultConstructorUsesOneWithoutAPublishedScale()
    {
        var previous = AppContext.GetData(SystemPixelsPerDipKey);
        AppContext.SetData(SystemPixelsPerDipKey, null);
        try
        {
            await Assert.That(ReadDefaultScale()).IsEqualTo(1F);
        }
        finally
        {
            AppContext.SetData(SystemPixelsPerDipKey, previous);
        }
    }

    /// <summary>The legacy constructor with thirteen parameters takes the published system scale.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyConstructorUsesTheSystemScale()
    {
        var previous = AppContext.GetData(SystemPixelsPerDipKey);
        AppContext.SetData(SystemPixelsPerDipKey, PublishedScale);
        try
        {
            var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.Create()).Uri);
            ushort[] glyphs = [1];
            double[] advances = [1];
            object?[] arguments = [face, 0, false, 1D, glyphs, default(Point), advances, null, null, null, null, null, (XmlLanguage?)null];
            var constructor = Array.Find(typeof(GlyphRun).GetConstructors(), static candidate => candidate.GetParameters().Length == LegacyParameterCount)!;

            var run = (GlyphRun)constructor.Invoke(arguments);

            await Assert.That(run.PixelsPerDip).IsEqualTo((float)PublishedScale);
        }
        finally
        {
            AppContext.SetData(SystemPixelsPerDipKey, previous);
        }
    }

    /// <summary>Creates a run with the obsolete default constructor and reads its display scale after initialization.</summary>
    /// <returns>The display scale.</returns>
    private static float ReadDefaultScale()
    {
        const double size = 10;
        var run = (GlyphRun)typeof(GlyphRun).GetConstructor(Type.EmptyTypes)!.Invoke(null);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        run.GlyphIndices = [1];
        run.AdvanceWidths = [1];
        run.FontRenderingEmSize = size;
        init.EndInit();
        return run.PixelsPerDip;
    }
}
