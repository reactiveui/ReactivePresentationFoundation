// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks glyph-run language and device-font metadata against native WPF.</summary>
public sealed class GlyphRunLanguageContractTests
{
    /// <summary>The rendering size used by the controlled fixture.</summary>
    private const double EmSize = 10;

    /// <summary>A sample language tag.</summary>
    private const string EnglishTag = "en-US";

    /// <summary>The metadata properties have public getters and setters and oblivious nullability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataPropertySignatures()
    {
        var type = typeof(GlyphRun);
        var language = type.GetProperty(nameof(GlyphRun.Language))!;
        var deviceFontName = type.GetProperty(nameof(GlyphRun.DeviceFontName))!;
        var context = new NullabilityInfoContext();
        await Assert.That(language.PropertyType).IsEqualTo(typeof(XmlLanguage));
        await Assert.That(deviceFontName.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(language.GetMethod!.IsPublic && language.SetMethod!.IsPublic).IsTrue();
        await Assert.That(deviceFontName.GetMethod!.IsPublic && deviceFontName.SetMethod!.IsPublic).IsTrue();
        await Assert.That(context.Create(language).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(language).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(deviceFontName).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(deviceFontName).WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Metadata is gated by the initialization lifecycle and retains supplied references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataInitializationLifecycle()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        var language = XmlLanguage.GetLanguage(EnglishTag);
        var name = new string(['D', 'e', 'v', 'i', 'c', 'e']);
        await AssertUnreadable(run);
        await AssertUnwritable(run, language, name);
        init.BeginInit();
        run.Language = language;
        run.DeviceFontName = name;
        await AssertUnreadable(run);
        SetRequired(run);
        init.EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.Language.IetfLanguageTag).IsEqualTo("en-us");
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(name);
        await AssertUnwritable(run, language, name);
    }

    /// <summary>Omitted and explicitly null metadata are retained as null after initialization.</summary>
    /// <param name="assignNull">Whether null is explicitly assigned.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializedMetadataDefaultsToNull(bool assignNull)
    {
        var run = Activator.CreateInstance<GlyphRun>();
        var init = (ISupportInitialize)run;
        init.BeginInit();
        if (assignNull)
        {
            run.Language = null!;
            run.DeviceFontName = null!;
        }

        SetRequired(run);
        init.EndInit();
        await Assert.That(run.Language).IsNull();
        await Assert.That(run.DeviceFontName).IsNull();
    }

    /// <summary>Full construction accepts null or supplied metadata.</summary>
    /// <param name="assignNull">Whether null metadata is supplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FullConstructorPreservesMetadata(bool assignNull)
    {
        var language = assignNull ? null : XmlLanguage.GetLanguage("fr-CA");
        var name = assignNull ? null : new string(['F', 'o', 'n', 't']);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var run = new GlyphRun(face, 0, false, EmSize, 1, [1], default, [1], null, null, name, null, null, language);
        await Assert.That(run.Language).IsSameReferenceAs(language);
        await Assert.That(run.DeviceFontName).IsSameReferenceAs(name);
        if (language is not null)
        {
            await Assert.That(run.Language.IetfLanguageTag).IsEqualTo("fr-ca");
        }

        await AssertUnwritable(run, XmlLanguage.GetLanguage(EnglishTag), "replacement");
    }

    /// <summary>Basic validation failure leaves the attempt open, and terminal validation failure closes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationControlsMetadataAccess()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        var first = XmlLanguage.GetLanguage(EnglishTag);
        var second = XmlLanguage.GetLanguage("de-DE");
        init.BeginInit();
        SetRequired(run);
        run.Language = first;
        run.DeviceFontName = "first";
        run.AdvanceWidths = [1, 1];
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("advanceWidths");
        await AssertUnreadable(run);
        run.Language = second;
        run.DeviceFontName = "second";
        run.AdvanceWidths = [1];
        run.BidiLevel = 1;
        run.IsSideways = true;
        await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await AssertUnreadable(run);
        await AssertUnwritable(run, first, "replacement");
        init.BeginInit();
        run.IsSideways = false;
        init.EndInit();
        await Assert.That(run.Language).IsSameReferenceAs(second);
        await Assert.That(run.DeviceFontName).IsEqualTo("second");
    }

    /// <summary>Supplies the mandatory run fields.</summary>
    /// <param name="run">The initializing glyph run.</param>
    private static void SetRequired(GlyphRun run)
    {
        run.GlyphTypeface = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        run.GlyphIndices = [1];
        run.AdvanceWidths = [1];
        run.FontRenderingEmSize = EmSize;
    }

    /// <summary>Checks reads before completion.</summary>
    /// <param name="run">The initializing glyph run.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnreadable(GlyphRun run)
    {
        await Assert.That(() => run.Language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks that writes are rejected outside initialization.</summary>
    /// <param name="run">The glyph run.</param>
    /// <param name="language">A non-null language.</param>
    /// <param name="name">A non-null font name.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnwritable(GlyphRun run, XmlLanguage language, string name)
    {
        await Assert.That(() => run.Language = language).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = name).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.Language = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.DeviceFontName = null!).ThrowsExactly<InvalidOperationException>();
    }
}
