// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;

namespace RPF.FontOracle;

/// <summary>Checks caret hit testing against the native WPF glyph-run contract.</summary>
public sealed class GlyphRunCaretContractTests
{
    /// <summary>The fixture value Two.</summary>
    private const int Two = 2;

    /// <summary>The fixture value Three.</summary>
    private const int Three = 3;

    /// <summary>The fixture value Four.</summary>
    private const int Four = 4;

    /// <summary>The fixture value Six.</summary>
    private const int Six = 6;

    /// <summary>The fixture value Seven.</summary>
    private const int Seven = 7;

    /// <summary>The fixture value Eight.</summary>
    private const int Eight = 8;

    /// <summary>The fixture value Nine.</summary>
    private const int Nine = 9;

    /// <summary>The fixture value Ten.</summary>
    private const int Ten = 10;

    /// <summary>The fixture value Eleven.</summary>
    private const int Eleven = 11;

    /// <summary>The fixture value Fifteen.</summary>
    private const int Fifteen = 15;

    /// <summary>The fixture value CharacterHitParameter.</summary>
    private const string CharacterHitParameter = "characterHit";

    /// <summary>Simple advances use logical distances for both text directions.</summary>
    /// <param name="bidi">The bidirectional level.</param>
    /// <param name="distance">The distance from the run origin.</param>
    /// <param name="first">The expected character index.</param>
    /// <param name="trailing">The expected trailing length.</param>
    /// <param name="inside">Whether the distance is inside the run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, -1, 0, 0, false)]
    [Arguments(0, 0, 0, 0, true)]
    [Arguments(0, Two, 0, 0, true)]
    [Arguments(0, Three, 0, 1, true)]
    [Arguments(0, Four, 1, 0, true)]
    [Arguments(0, Seven, 1, 0, true)]
    [Arguments(0, Eight, 1, 1, true)]
    [Arguments(0, Ten, 1, 1, false)]
    [Arguments(0, Eleven, 1, 1, false)]
    [Arguments(1, -1, 0, 0, false)]
    [Arguments(1, Two, 0, 0, true)]
    [Arguments(1, Three, 0, 1, true)]
    [Arguments(1, Seven, 1, 0, true)]
    [Arguments(1, Ten, 1, 1, false)]
    public async Task DistanceToHitUsesLogicalAdvances(int bidi, double distance, int first, int trailing, bool inside)
    {
        var run = CreateRun([Four, Six], bidi);
        var hit = run.GetCaretCharacterHitFromDistance(distance, out var actualInside);
        await Assert.That(hit).IsEqualTo(new(first, trailing));
        await Assert.That(actualInside).IsEqualTo(inside);
    }

    /// <summary>Navigation preserves leading and trailing forms and rejects out-of-range first indices.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitDistanceAndNavigationUseCharacterHitForms()
    {
        var run = CreateRun([Four, Six]);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(0, 0))).IsEqualTo(0D);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(0, 1))).IsEqualTo(Four);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Four);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 1))).IsEqualTo(Ten);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 0))).IsEqualTo(Ten);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 1))).IsEqualTo(0D);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(0, Two))).IsEqualTo(Four);
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(1, 1));
        await Assert.That(run.GetNextCaretCharacterHit(new(1, 1))).IsEqualTo(new(1, 1));
        await Assert.That(run.GetPreviousCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 0));
        await Assert.That(run.GetPreviousCaretCharacterHit(new(1, 0))).IsEqualTo(new(0, 0));
        await Assert.That(run.GetPreviousCaretCharacterHit(new(1, 1))).IsEqualTo(new(1, 0));
        var bad = new CharacterHit(Ten, 0);
        var distanceError = await Assert.That(() => run.GetDistanceFromCaretCharacterHit(bad)).ThrowsExactly<ArgumentOutOfRangeException>();
        var nextError = await Assert.That(() => run.GetNextCaretCharacterHit(bad)).ThrowsExactly<ArgumentOutOfRangeException>();
        var previousError = await Assert.That(() => run.GetPreviousCaretCharacterHit(bad)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(distanceError!.ParamName).IsEqualTo(CharacterHitParameter);
        await Assert.That(nextError!.ParamName).IsEqualTo(CharacterHitParameter);
        await Assert.That(previousError!.ParamName).IsEqualTo(CharacterHitParameter);
    }

    /// <summary>Clusters interpolate character positions and disabled stops join adjacent positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClusterMapAndCaretStopsDetermineHitBoundaries()
    {
        var clusters = new List<ushort> { 0, 0, Two };
        var characters = new List<char> { 'a', 'b', 'c' };
        var run = CreateRun([Two, Four, Nine], characters: characters, clusters: clusters);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(0, 0))).IsEqualTo(0D);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Three);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 0))).IsEqualTo(Six);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 1))).IsEqualTo(Fifteen);

        var stops = new List<bool> { true, false, true, true };
        run = CreateRun([Two, Four, Nine], characters: characters, clusters: clusters, stops: stops);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(0D);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(0, 1))).IsEqualTo(Six);
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, Two));
        await Assert.That(run.GetPreviousCaretCharacterHit(new(Two, 0))).IsEqualTo(new(0, 0));
        var tie = run.GetCaretCharacterHitFromDistance(Three, out var inside);
        await Assert.That(tie).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsTrue();
        var pastTie = run.GetCaretCharacterHitFromDistance(Four, out inside);
        await Assert.That(pastTie).IsEqualTo(new(0, Two));
        await Assert.That(inside).IsTrue();
        stops[1] = true;
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Three);
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        clusters[1] = 1;
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Two);
    }

    /// <summary>Zero advances, NaN and an all-false caret list have distinct boundary behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyExtentAndDisabledStopsAreOutside()
    {
        var zero = CreateRun([0, 0]);
        var atZero = zero.GetCaretCharacterHitFromDistance(0, out var inside);
        await Assert.That(atZero).IsEqualTo(new(1, 1));
        await Assert.That(inside).IsFalse();
        var beforeZero = zero.GetCaretCharacterHitFromDistance(-1, out inside);
        await Assert.That(beforeZero).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsFalse();
        var nan = zero.GetCaretCharacterHitFromDistance(double.NaN, out inside);
        await Assert.That(nan).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsFalse();
        var disabled = CreateRun([Four, Six], characters: ['a', 'b', 'c'], clusters: [0, 0, 1], stops: [false, false, false, false]);
        var hit = disabled.GetCaretCharacterHitFromDistance(Four, out inside);
        await Assert.That(hit).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsFalse();
        await Assert.That(disabled.GetDistanceFromCaretCharacterHit(new(0, 1))).IsEqualTo(0D);
        await Assert.That(disabled.GetNextCaretCharacterHit(new(0, 1))).IsEqualTo(new(0, 1));
        await Assert.That(disabled.GetPreviousCaretCharacterHit(new(0, 1))).IsEqualTo(new(0, 1));
    }

    /// <summary>An empty map is different from an omitted map for distance queries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyClusterMapThrowsForDistanceQueries()
    {
        var run = CreateRun([Four, Six], clusters: []);
        var fromDistance = await Assert.That(() => run.GetCaretCharacterHitFromDistance(0, out _)).ThrowsExactly<ArgumentOutOfRangeException>();
        var fromHit = await Assert.That(() => run.GetDistanceFromCaretCharacterHit(new(0, 0))).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(fromDistance!.ParamName).IsEqualTo("index");
        await Assert.That(fromHit!.ParamName).IsEqualTo("index");
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        await Assert.That(run.GetPreviousCaretCharacterHit(new(1, 0))).IsEqualTo(new(0, 0));
    }

    /// <summary>Initialization copies advances, while each distance query observes edits to the run list.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DistancePositionsTrackMutationsToTheRunAdvanceList()
    {
        var advances = new List<double> { Four, Six };
        var run = CreateRun(advances);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Four);
        advances[0] = Eight;
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Four);
        run.AdvanceWidths[0] = Eight;
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Eight);
        var hit = run.GetCaretCharacterHitFromDistance(Three, out var inside);
        await Assert.That(hit).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsTrue();
    }

    /// <summary>Growing the live stop list extends the implicit map beyond the glyph count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrowingCaretStopsExtendsImplicitClusterMap()
    {
        var stops = new List<bool> { true, true, true };
        var run = CreateRun([Four, Six], stops: stops);
        stops.Add(true);
        var end = run.GetCaretCharacterHitFromDistance(Ten, out var inside);
        await Assert.That(end).IsEqualTo(new(Two, 1));
        await Assert.That(inside).IsFalse();
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 0))).IsEqualTo(Ten);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(Two, 1))).IsEqualTo(Ten + Six);
        await Assert.That(run.GetNextCaretCharacterHit(new(1, 1))).IsEqualTo(new(Two, 1));
        var error = await Assert.That(() => run.GetDistanceFromCaretCharacterHit(new(Three, 0))).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo(CharacterHitParameter);
    }

    /// <summary>The full constructor retains its advance list for later hit testing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullConstructorUsesLiveAdvanceList()
    {
        var advances = new List<double> { Four, Six };
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture().Uri);
        var run = new GlyphRun(face, 0, false, Ten, 1, [1, Two], default, advances, null, null, null, null, null, null);
        await Assert.That(run.AdvanceWidths).IsSameReferenceAs(advances);
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Four);
        advances[0] = Eight;
        await Assert.That(run.GetDistanceFromCaretCharacterHit(new(1, 0))).IsEqualTo(Eight);
        var hit = run.GetCaretCharacterHitFromDistance(Three, out var inside);
        await Assert.That(hit).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsTrue();
    }

    /// <summary>Explicit caret and cluster lists avoid querying the character count during inverse hit testing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitMappingsDoNotReadCharacterCountForDistanceHit()
    {
        var characters = new CountSensitiveList<char>(['a', 'b']);
        var run = CreateRun([Four, Six], characters: characters, clusters: [0, 1], stops: [true, true, true]);
        characters.ThrowOnCount = true;
        var hit = run.GetCaretCharacterHitFromDistance(1, out var inside);
        await Assert.That(hit).IsEqualTo(new(0, 0));
        await Assert.That(inside).IsTrue();
    }

    /// <summary>Backward caret scanning does not query the caret list count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackwardCaretSearchAvoidsExtraCountReads()
    {
        var stops = new CountSensitiveList<bool>([true, true, true]);
        var run = CreateRun([Four, Six], stops: stops);
        stops.CountReads = 0;
        stops.CountReadLimit = Three;
        await Assert.That(run.GetNextCaretCharacterHit(new(0, 0))).IsEqualTo(new(0, 1));
        await Assert.That(stops.CountReads).IsEqualTo(Three);
    }

    /// <summary>Creates a run using the controlled font fixture.</summary>
    /// <param name="advances">The glyph advances.</param>
    /// <param name="bidi">The bidirectional level.</param>
    /// <param name="characters">The character list.</param>
    /// <param name="clusters">The character-to-glyph map.</param>
    /// <param name="stops">The caret-stop list.</param>
    /// <returns>The initialized run.</returns>
    private static GlyphRun CreateRun(List<double> advances, int bidi = 0, IList<char>? characters = null, IList<ushort>? clusters = null, IList<bool>? stops = null)
    {
        var run = new GlyphRun(1);
        var init = (ISupportInitialize)run;
        init.BeginInit();
        run.GlyphTypeface = new(new GlyphTypefaceContractTests.FontFixture().Uri);
        run.GlyphIndices = advances.Count == Three ? [1, Two, Three] : [1, Two];
        run.AdvanceWidths = advances;
        run.FontRenderingEmSize = Ten;
        run.BidiLevel = bidi;
        run.Characters = characters!;
        run.ClusterMap = clusters!;
        run.CaretStops = stops!;
        init.EndInit();
        return run;
    }

    /// <summary>A list that can reject unexpected count queries after initialization.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The initial items.</param>
    private sealed class CountSensitiveList<T>(List<T> items) : IList<T>
    {
        /// <summary>The backing items.</summary>
        private readonly List<T> _items = items;

        /// <summary>Gets or sets a value indicating whether count access is forbidden.</summary>
        public bool ThrowOnCount { get; set; }

        /// <summary>Gets or sets the maximum permitted count reads.</summary>
        public int CountReadLimit { get; set; } = int.MaxValue;

        /// <summary>Gets or sets the number of count reads.</summary>
        public int CountReads { get; set; }

        /// <inheritdoc/>
        public int Count
        {
            get
            {
                CountReads++;
                return ThrowOnCount || CountReads > CountReadLimit ? throw new InvalidOperationException() : _items.Count;
            }
        }

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public T this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <inheritdoc/>
        public int IndexOf(T item) => _items.IndexOf(item);

        /// <inheritdoc/>
        public void Insert(int index, T item) => _items.Insert(index, item);

        /// <inheritdoc/>
        public void RemoveAt(int index) => _items.RemoveAt(index);

        /// <inheritdoc/>
        public void Add(T item) => _items.Add(item);

        /// <inheritdoc/>
        public void Clear() => _items.Clear();

        /// <inheritdoc/>
        public bool Contains(T item) => _items.Contains(item);

        /// <inheritdoc/>
        public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

        /// <inheritdoc/>
        public bool Remove(T item) => _items.Remove(item);

        /// <inheritdoc/>
        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        /// <inheritdoc/>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
