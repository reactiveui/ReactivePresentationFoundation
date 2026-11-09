// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows.Media.Converters;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the optional text lists and their initialization contract.</summary>
public sealed class GlyphRunTextListsTests
{
    /// <summary>The second glyph in the fixture.</summary>
    private const ushort SecondGlyph = 2;

    /// <summary>The number of caret positions for two characters.</summary>
    private const int TwoCharacterCaretCount = 3;

    /// <summary>All list accessors enforce the initialization state, including null assignments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessorsRequireInitializationState()
    {
        var run = new GlyphRun(1);
        await Assert.That(() => run.Characters).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.Characters = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops = null!).ThrowsExactly<InvalidOperationException>();
        ((ISupportInitialize)run).BeginInit();
        run.Characters = null!;
        run.ClusterMap = null!;
        run.CaretStops = null!;
        await Assert.That(() => run.Characters).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Optional lists default to null and become immutable as properties after initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAreNull()
    {
        var run = CreateRun();
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Characters).IsNull();
        await Assert.That(run.ClusterMap).IsNull();
        await Assert.That(run.CaretStops).IsNull();
        await Assert.That(() => run.Characters = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.ClusterMap = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(() => run.CaretStops = null!).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>The lists retain their identity and permit live mutations after initialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsLiveReferences()
    {
        var run = CreateRun();
        List<char> characters = ['a', 'b', 'c'];
        List<ushort> clusters = [0, 1, 1];
        List<bool> carets = [true, false, true, true];
        run.Characters = characters;
        run.ClusterMap = clusters;
        run.CaretStops = carets;
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Characters).IsSameReferenceAs(characters);
        await Assert.That(run.ClusterMap).IsSameReferenceAs(clusters);
        await Assert.That(run.CaretStops).IsSameReferenceAs(carets);
        characters.Clear();
        clusters.Clear();
        carets.Clear();
        await Assert.That(run.Characters.Count).IsEqualTo(0);
        await Assert.That(run.ClusterMap.Count).IsEqualTo(0);
        await Assert.That(run.CaretStops.Count).IsEqualTo(0);
    }

    /// <summary>Empty optional lists remain the original empty references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainsEmptyReferences()
    {
        var run = CreateRun();
        List<char> characters = [];
        List<ushort> clusters = [];
        List<bool> carets = [];
        run.Characters = characters;
        run.ClusterMap = clusters;
        run.CaretStops = carets;
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.Characters).IsSameReferenceAs(characters);
        await Assert.That(run.ClusterMap).IsSameReferenceAs(clusters);
        await Assert.That(run.CaretStops).IsSameReferenceAs(carets);
    }

    /// <summary>Hit testing reads the current caret list, accepting missing and empty lists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestabilityTracksLiveCaretList()
    {
        var run = CreateRun();
        await Assert.That(() => run.IsHitTestable).ThrowsExactly<InvalidOperationException>();
        List<bool> carets = [false, false, false];
        run.CaretStops = carets;
        ((ISupportInitialize)run).EndInit();
        await Assert.That(run.IsHitTestable).IsFalse();
        carets[1] = true;
        await Assert.That(run.IsHitTestable).IsTrue();
        carets[1] = false;
        await Assert.That(run.IsHitTestable).IsFalse();
        carets.Clear();
        await Assert.That(run.IsHitTestable).IsTrue();
        var defaultRun = CreateRun();
        ((ISupportInitialize)defaultRun).EndInit();
        await Assert.That(defaultRun.IsHitTestable).IsTrue();
    }

    /// <summary>Cluster validation precedes caret validation, which precedes sideways-direction validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextValidationPrecedesSidewaysDirection()
    {
        var run = CreateRun();
        run.Characters = ['a'];
        run.CaretStops = [true];
        run.IsSideways = true;
        run.BidiLevel = 1;
        var init = (ISupportInitialize)run;
        var clusterError = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(clusterError!.ParamName).IsEqualTo("clusterMap");
        init.BeginInit();
        run.Characters = ['a', 'b'];
        var caretError = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(caretError!.ParamName).IsEqualTo("caretStops");
        init.BeginInit();
        run.CaretStops = null!;
        var directionError = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(directionError!.ParamName).IsNull();
    }

    /// <summary>Cluster maps validate character counts, their origin, ordering and glyph bounds.</summary>
    /// <param name="scenario">The invalid cluster-map case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("missing")]
    [Arguments("empty")]
    [Arguments("short")]
    [Arguments("long")]
    [Arguments("origin")]
    [Arguments("descending")]
    [Arguments("range")]
    public async Task RejectsInvalidClusterMaps(string scenario)
    {
        var run = CreateRun();
        run.Characters = scenario == "descending" ? ['a', 'b', 'c'] : ['a'];
        run.ClusterMap = scenario switch
        {
            "missing" => null!,
            "empty" => [],
            "long" => [0, 1],
            "origin" => [1],
            "descending" => [0, 1, 0],
            "range" => [0, SecondGlyph],
            "short" => [0],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
        };
        if (scenario == "short")
        {
            run.Characters = ['a', 'b', 'c'];
            run.ClusterMap = [0, 1];
        }
        else if (scenario == "range")
        {
            run.Characters = ['a', 'b'];
        }

        var init = (ISupportInitialize)run;
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("clusterMap");
        await Assert.That(() => run.Characters = null!).ThrowsExactly<InvalidOperationException>();
        await Assert.That(init.EndInit).ThrowsExactly<InvalidOperationException>();
        init.BeginInit();
        run.Characters = null!;
        init.EndInit();
    }

    /// <summary>Cluster entries are ignored without characters, while caret counts use the first populated list.</summary>
    /// <param name="charactersPresent">Whether characters are supplied.</param>
    /// <param name="clustersPresent">Whether clusters are supplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CaretCountUsesFirstPopulatedList(bool charactersPresent, bool clustersPresent)
    {
        var run = CreateRun();
        run.Characters = charactersPresent ? ['a', 'b'] : [];
        ushort[] clusters = charactersPresent ? [0, 1] : [ushort.MaxValue];
        run.ClusterMap = clustersPresent ? clusters : [];
        var count = !charactersPresent && clustersPresent ? SecondGlyph : TwoCharacterCaretCount;
        run.CaretStops = new bool[count - 1];
        var init = (ISupportInitialize)run;
        var error = await Assert.That(init.EndInit).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("caretStops");
        init.BeginInit();
        run.CaretStops = new bool[count];
        init.EndInit();
        await Assert.That(run.CaretStops.Count).IsEqualTo(count);
    }

    /// <summary>The public list metadata preserves the WPF converters, CLS flags and oblivious annotations.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="converter">The WPF converter type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(GlyphRun.Characters), typeof(CharIListConverter))]
    [Arguments(nameof(GlyphRun.ClusterMap), typeof(UShortIListConverter))]
    [Arguments(nameof(GlyphRun.CaretStops), typeof(BoolIListConverter))]
    public async Task PreservesPropertyMetadata(string name, Type converter)
    {
        var property = typeof(GlyphRun).GetProperty(name)!;
        await Assert.That(property.GetCustomAttribute<CLSCompliantAttribute>()!.IsCompliant).IsFalse();
        await Assert.That(property.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).IsEqualTo(converter.AssemblyQualifiedName);
        var nullability = new NullabilityInfoContext().Create(property);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Creates a valid two-glyph run with initialization in progress.</summary>
    /// <returns>The initializing glyph run.</returns>
    private static GlyphRun CreateRun()
    {
        var run = new GlyphRun(1);
        ((ISupportInitialize)run).BeginInit();
        run.GlyphTypeface = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        run.GlyphIndices = [1, SecondGlyph];
        run.AdvanceWidths = [1, 1];
        run.FontRenderingEmSize = 1;
        return run;
    }
}
