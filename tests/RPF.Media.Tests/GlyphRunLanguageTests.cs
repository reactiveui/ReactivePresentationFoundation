// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the language and device font initialization contract.</summary>
public sealed class GlyphRunLanguageTests
{
    /// <summary>Accessors enforce the initialization state before accepting even null values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessorsRequireTheirInitializationState()
    {
        var run = new GlyphRun(1);
        await Assert.That(() => run.Language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.Language = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = null!).ThrowsExactly<InvalidOperationException>();

        ((ISupportInitialize)run).BeginInit();
        run.Language = null!;
        run.DeviceFontName = null!;
        await Assert.That(() => run.Language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Unset optional values remain null after initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OptionalValuesDefaultToNull()
    {
        var run = CreateInitializingRun();
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Language).IsNull();
        await Assert.That(run.DeviceFontName).IsNull();
        await Assert.That(() => run.Language = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = null!).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Assigned references and empty device font names are preserved.</summary>
    /// <param name="deviceFontName">The device font name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" Device\0Font ")]
    public async Task StoresOptionalReferences(string deviceFontName)
    {
        var run = CreateInitializingRun();
        var language = XmlLanguage.GetLanguage("en-US");
        run.Language = language;
        run.DeviceFontName = deviceFontName;
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(deviceFontName);
        await Assert.That(() => run.Language = XmlLanguage.Empty).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = string.Empty).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Null assignments replace prior optional values without validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAssignmentsReplaceValues()
    {
        var run = CreateInitializingRun();
        run.Language = XmlLanguage.Empty;
        run.DeviceFontName = "device";
        run.Language = null!;
        run.DeviceFontName = null!;
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Language).IsNull();
        await Assert.That(run.DeviceFontName).IsNull();
    }

    /// <summary>A failed validation keeps both optional properties writable for repair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationAllowsReplacingValues()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.Language = XmlLanguage.Empty;
        run.DeviceFontName = "original";
        await Assert.That(init.EndInit).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => run.Language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName).ThrowsExactly<InvalidOperationException>();
        var language = XmlLanguage.GetLanguage("fr");
        run.Language = language;
        run.DeviceFontName = "replacement";
        SetRequiredProperties(run);
        init.EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsEqualTo("replacement");
    }

    /// <summary>A recoverable failure preserves the optional references through a successful retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationRetainsValues()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        var language = XmlLanguage.GetLanguage("de");
        var deviceFontName = new string('x', 1);
        run.Language = language;
        run.DeviceFontName = deviceFontName;
        await Assert.That(init.EndInit).ThrowsExactly<ArgumentNullException>();
        SetRequiredProperties(run);
        init.EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(deviceFontName);
    }

    /// <summary>A direction failure closes initialization but retains metadata for another initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectionFailureRetainsValuesAcrossNewInitialization()
    {
        var run = CreateInitializingRun();
        var init = (ISupportInitialize)run;
        var language = XmlLanguage.GetLanguage("ar");
        var deviceFontName = new string('y', 1);
        run.Language = language;
        run.DeviceFontName = deviceFontName;
        run.IsSideways = true;
        run.BidiLevel = 1;
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
        await Assert.That(() => run.Language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.Language = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = null!).ThrowsExactly<InvalidOperationException>();
        init.BeginInit();
        run.IsSideways = false;
        init.EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(deviceFontName);
    }

    /// <summary>The optional properties preserve WPF's oblivious reference annotations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullabilityMatchesWpf()
    {
        var context = new NullabilityInfoContext();
        foreach (var name in new[] { nameof(GlyphRun.Language), nameof(GlyphRun.DeviceFontName) })
        {
            var property = typeof(GlyphRun).GetProperty(name)!;
            var information = context.Create(property);
            await Assert.That(information.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(information.WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Creates a valid run with initialization in progress.</summary>
    /// <returns>The initializing run.</returns>
    private static GlyphRun CreateInitializingRun()
    {
        var run = new GlyphRun(1);
        ((ISupportInitialize)run).BeginInit();
        SetRequiredProperties(run);
        return run;
    }

    /// <summary>Supplies the mandatory font and glyph data.</summary>
    /// <param name="run">The initializing run.</param>
    private static void SetRequiredProperties(GlyphRun run)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        run.GlyphTypeface = new(fixture.Uri);
        run.GlyphIndices = [1];
        run.AdvanceWidths = [1];
        run.FontRenderingEmSize = 1;
    }
}
