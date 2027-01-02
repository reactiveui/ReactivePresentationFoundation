// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks glyph-run text lists against native WPF.</summary>
public sealed class GlyphRunTextListsContractTests
{
    /// <summary>The second glyph index in the fixture.</summary>
    private const ushort SecondGlyph = 2;

    /// <summary>The rendering size of the fixture.</summary>
    private const double EmSize = 10;

    /// <summary>Text lists expose public read/write IList properties with oblivious nullability.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextListPropertySignatures()
    {
        var context = new NullabilityInfoContext();
        foreach (var (name, type) in new (string, Type)[]
        {
            (nameof(GlyphRun.Characters), typeof(IList<char>)),
            (nameof(GlyphRun.ClusterMap), typeof(IList<ushort>)),
            (nameof(GlyphRun.CaretStops), typeof(IList<bool>)),
        })
        {
            var property = typeof(GlyphRun).GetProperty(name)!;
            await Assert.That(property.PropertyType).IsEqualTo(type);
            await Assert.That(property.GetMethod!.IsPublic && property.SetMethod!.IsPublic).IsTrue();
            await Assert.That(context.Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(context.Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Text lists are read only after initialization and assigned only during it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextListInitializationAndIdentity()
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        var characters = new List<char> { 'a', 'b', 'c' };
        var clusters = new List<ushort> { 0, 1, 1 };
        var carets = new List<bool> { true, false, true, true };
        await AssertUnreadable(run);
        await AssertUnwritable(run);
        init.BeginInit();
        SetRequired(run);
        run.Characters = characters;
        run.ClusterMap = clusters;
        run.CaretStops = carets;
        await AssertUnreadable(run);
        init.EndInit();
        await Assert.That(run.Characters).IsSameReferenceAs(characters);
        await Assert.That(run.ClusterMap).IsSameReferenceAs(clusters);
        await Assert.That(run.CaretStops).IsSameReferenceAs(carets);
        characters[0] = 'z';
        clusters[1] = 0;
        carets[0] = false;
        await Assert.That(run.Characters[0]).IsEqualTo('z');
        await Assert.That(run.ClusterMap[1]).IsEqualTo((ushort)0);
        await Assert.That(run.CaretStops[0]).IsFalse();
        await AssertUnwritable(run);
    }

    /// <summary>Omitted or explicitly null lists remain null.</summary>
    /// <param name="assignNull">Whether to explicitly assign null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TextListsDefaultToNull(bool assignNull)
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        SetRequired(run);
        if (assignNull)
        {
            run.Characters = null!;
            run.ClusterMap = null!;
            run.CaretStops = null!;
        }

        init.EndInit();
        await Assert.That(run.Characters).IsNull();
        await Assert.That(run.ClusterMap).IsNull();
        await Assert.That(run.CaretStops).IsNull();
    }

    /// <summary>Cluster and caret validation rejects mismatches, invalid first entries, ordering and range.</summary>
    /// <param name="characters">The character count, or -1 for null.</param>
    /// <param name="clusters">The optional cluster map.</param>
    /// <param name="carets">The optional caret list.</param>
    /// <param name="parameter">The invalid parameter name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, null, null, "clusterMap")]
    [Arguments(3, null, null, "clusterMap")]
    [Arguments(3, new ushort[] { 0, 1 }, null, "clusterMap")]
    [Arguments(1, new ushort[] { 0, 1 }, null, "clusterMap")]
    [Arguments(2, new ushort[] { 1, 1 }, null, "clusterMap")]
    [Arguments(3, new ushort[] { 0, 1, 0 }, null, "clusterMap")]
    [Arguments(2, new ushort[] { 0, 2 }, null, "clusterMap")]
    [Arguments(2, new ushort[] { 0, 1 }, new bool[] { true, true }, "caretStops")]
    [Arguments(2, new ushort[] { 0, 1 }, new bool[] { true, true, true, true }, "caretStops")]
    public async Task InvalidTextListsCanBeCorrectedAndRetried(int characters, ushort[]? clusters, bool[]? carets, string parameter)
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        SetRequired(run);
        run.Characters = new char[characters];
        run.ClusterMap = clusters!;
        run.CaretStops = carets!;
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo(parameter);
        await AssertUnreadable(run);
        await AssertUnwritable(run);
        await Assert.That(init.EndInit).ThrowsExactly<InvalidOperationException>();
        init.BeginInit();
        run.Characters = ['a', 'b'];
        run.ClusterMap = [0, 1];
        run.CaretStops = [true, false, true];
        init.EndInit();
        await Assert.That(run.Characters.Count).IsEqualTo(SecondGlyph);
    }

    /// <summary>Null or empty caret lists are hit-testable; otherwise any true entry controls the live result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsHitTestableTracksCaretListMutations()
    {
        foreach (var characters in new char[]?[] { null, [], ['a', 'b'] })
        {
            foreach (var empty in new[] { false, true })
            {
                var run = CreateRun(characters, empty ? [] : null);
                await Assert.That(run.IsHitTestable).IsTrue();
            }

            var carets = new List<bool> { false, false, false };
            var mutable = CreateRun(characters, carets);
            await Assert.That(mutable.IsHitTestable).IsFalse();
            carets[1] = true;
            await Assert.That(mutable.IsHitTestable).IsTrue();
            carets[1] = false;
            await Assert.That(mutable.IsHitTestable).IsFalse();
        }
    }

    /// <summary>A cluster map determines the character count when characters are null or empty.</summary>
    /// <param name="emptyCharacters">Whether characters are empty instead of null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClusterCountControlsCaretLengthWithoutCharacters(bool emptyCharacters)
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        SetRequired(run);
        run.Characters = emptyCharacters ? [] : null!;
        run.ClusterMap = [0, 1, 1];
        run.CaretStops = [true, false, true];
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("caretStops");
        init.BeginInit();
        run.CaretStops = [true, false, true, true];
        init.EndInit();
        await Assert.That(run.ClusterMap.Count).IsEqualTo(SecondGlyph + 1);
        await Assert.That(run.IsHitTestable).IsTrue();
    }

    /// <summary>Creates a run with optional text and caret data.</summary>
    /// <param name="characters">The character list.</param>
    /// <param name="carets">The caret list.</param>
    /// <returns>The initialized run.</returns>
    private static GlyphRun CreateRun(char[]? characters, IList<bool>? carets)
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        SetRequired(run);
        run.Characters = characters!;
        run.CaretStops = carets!;
        init.EndInit();
        return run;
    }

    /// <summary>Sets the mandatory glyph and font data.</summary>
    /// <param name="run">The initializing run.</param>
    private static void SetRequired(GlyphRun run)
    {
        run.GlyphTypeface = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        run.GlyphIndices = [1, SecondGlyph];
        run.AdvanceWidths = [1, 1];
        run.FontRenderingEmSize = EmSize;
    }

    /// <summary>Checks access before initialization completes.</summary>
    /// <param name="run">The uninitialized run.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnreadable(GlyphRun run)
    {
        await Assert.That(() => run.Characters).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.IsHitTestable).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Checks assignments outside initialization.</summary>
    /// <param name="run">The run outside initialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUnwritable(GlyphRun run)
    {
        await Assert.That(() => run.Characters = ['a']).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap = [0]).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops = [true]).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.Characters = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops = null!).ThrowsExactly<InvalidOperationException>();
    }
}
