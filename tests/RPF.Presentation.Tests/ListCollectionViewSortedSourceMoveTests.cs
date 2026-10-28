// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks native WPF sorted source moves and repeated-reference occurrences.</summary>
[NotInParallel]
public sealed class ListCollectionViewSortedSourceMoveTests
{
    /// <summary>Checks source moves, deferred changes, payload identities, and currency against native WPF.</summary>
    /// <param name="live">Whether live sorting is enabled.</param>
    /// <param name="count">The occurrence count.</param>
    /// <param name="duplicate">Whether the last occurrence repeats the first object.</param>
    /// <param name="initial">The native initial occurrence order.</param>
    /// <param name="events">The native per-stage notification streams.</param>
    /// <param name="positions">The native per-stage current positions.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, 4, false, "i0,i1,i2,i3", "///Move:2>1:i2////", "1,1,1,2,2,2,2,2")]
    [Arguments(false, 4, true, "i0,i1,i2,i0", "///Move:2>1:i2////", "1,1,1,2,2,2,2,2")]
    [Arguments(false, 64, false, "i0,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i33,i47,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i48,i32,i31,i30,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i62,i63", "/Move:0>30:i0//Move:29>30:i32////", "1,0,0,0,0,0,0,0")]
    [Arguments(false, 64, true, "i0,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i33,i47,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i48,i32,i31,i30,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i62,i0", "/Move:0>30:i0//Move:29>30:i32////", "1,0,0,0,0,0,0,0")]
    [Arguments(false, 129, false, "i0,i93,i92,i91,i90,i89,i88,i87,i86,i85,i84,i83,i82,i81,i94,i80,i78,i77,i76,i75,i74,i73,i72,i71,i70,i69,i68,i67,i66,i79,i95,i96,i97,i126,i125,i124,i123,i122,i121,i120,i119,i118,i117,i116,i115,i114,i113,i112,i111,i110,i109,i108,i107,i106,i105,i104,i103,i102,i101,i100,i99,i98,i65,i127,i64,i62,i28,i27,i26,i25,i24,i23,i22,i21,i20,i19,i18,i17,i16,i29,i15,i13,i12,i11,i10,i9,i8,i7,i6,i5,i4,i3,i2,i1,i14,i30,i31,i32,i61,i60,i59,i58,i57,i56,i55,i54,i53,i52,i51,i50,i49,i48,i47,i46,i45,i44,i43,i42,i41,i40,i39,i38,i37,i36,i35,i34,i33,i63,i128", "/Move:0>63:i0//////", "1,0,0,0,0,0,0,0")]
    [Arguments(false, 129, true, "i0,i93,i92,i91,i90,i89,i88,i87,i86,i85,i84,i83,i82,i81,i94,i80,i78,i77,i76,i75,i74,i73,i72,i71,i70,i69,i68,i67,i66,i79,i95,i96,i97,i126,i125,i124,i123,i122,i121,i120,i119,i118,i117,i116,i115,i114,i113,i112,i111,i110,i109,i108,i107,i106,i105,i104,i103,i102,i101,i100,i99,i98,i65,i127,i64,i62,i28,i27,i26,i25,i24,i23,i22,i21,i20,i19,i18,i17,i16,i29,i15,i13,i12,i11,i10,i9,i8,i7,i6,i5,i4,i3,i2,i1,i14,i30,i31,i32,i61,i60,i59,i58,i57,i56,i55,i54,i53,i52,i51,i50,i49,i48,i47,i46,i45,i44,i43,i42,i41,i40,i39,i38,i37,i36,i35,i34,i33,i63,i0", "/Move:0>63:i0//////", "1,0,0,0,0,0,0,0")]
    [Arguments(true, 4, false, "i0,i1,i2,i3", "///Move:2>0:i2//Move:2>3:i1//", "1,1,1,2,2,3,3,3")]
    [Arguments(true, 4, true, "i0,i1,i2,i0", "///Move:2>0:i2//Move:2>3:i1//", "1,1,1,2,2,3,3,3")]
    [Arguments(true, 64, false, "i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i63", "///Move:32>0:i32//Move:2>63:i1//", "1,1,1,2,2,63,63,63")]
    [Arguments(true, 64, true, "i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i0", "///Move:32>0:i32//Move:2>63:i1//", "1,1,1,2,2,63,63,63")]
    [Arguments(true, 129, false, "i64,i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i63,i65,i66,i67,i68,i69,i70,i71,i72,i73,i74,i75,i76,i77,i78,i79,i80,i81,i82,i83,i84,i85,i86,i87,i88,i89,i90,i91,i92,i93,i94,i95,i96,i97,i98,i99,i100,i101,i102,i103,i104,i105,i106,i107,i108,i109,i110,i111,i112,i113,i114,i115,i116,i117,i118,i119,i120,i121,i122,i123,i124,i125,i126,i127,i128", "/Move:1>0:i0//Move:1>0:i64//Move:2>128:i1//", "1,0,0,1,1,1,1,1")]
    [Arguments(true, 129, true, "i64,i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i63,i65,i66,i67,i68,i69,i70,i71,i72,i73,i74,i75,i76,i77,i78,i79,i80,i81,i82,i83,i84,i85,i86,i87,i88,i89,i90,i91,i92,i93,i94,i95,i96,i97,i98,i99,i100,i101,i102,i103,i104,i105,i106,i107,i108,i109,i110,i111,i112,i113,i114,i115,i116,i117,i118,i119,i120,i121,i122,i123,i124,i125,i126,i127,i0", "/Move:1>0:i0//Move:1>0:i64//Move:2>128:i1//", "1,0,0,1,1,1,1,1")]
    public async Task SortedSourceMovesMatchNative(bool live, int count, bool duplicate, string initial, string events, string positions)
    {
        const int changedKey = 2;
        const int middleDivisor = 2;
        const int penultimateOffset = 2;
        var rows = CreateRows(count);
        var source = new ObservableCollection<Row>(rows);
        if (duplicate)
        {
            source[count - 1] = rows[0];
        }

        var view = CreateView(source, live);
        _ = view.MoveCurrentToPosition(1);
        var trace = new Trace(view, rows, initial, events, positions);
        await trace.VerifyAsync();
        source.Move(0, count - 1);
        await trace.VerifyAsync();
        source.Move(count - 1, 0);
        await trace.VerifyAsync();
        source.Move(count / middleDivisor, 1);
        await trace.VerifyAsync();
        rows[1].Key = changedKey;
        await trace.VerifyAsync();
        Pump();
        await trace.VerifyAsync();
        source.Move(1, count - penultimateOffset);
        await trace.VerifyAsync();
        rows[1].Key = 1;
        Pump();
        await trace.VerifyAsync();
        await trace.VerifyIdleAsync();
    }

    /// <summary>Checks repeated occurrences with a key change before or after the source moves.</summary>
    /// <param name="live">Whether live sorting is enabled.</param>
    /// <param name="count">The occurrence count.</param>
    /// <param name="pending">Whether the key changes before the source moves.</param>
    /// <param name="initial">The native initial occurrence order.</param>
    /// <param name="events">The native per-stage notification streams.</param>
    /// <param name="positions">The native per-stage current positions.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, 4, false, "i0,i1,i2,i0", "//////", "0,0,0,0,0,0,0")]
    [Arguments(false, 4, true, "i0,i1,i2,i0", "/Move:0>2:i0/////", "0,2,2,2,2,2,2")]
    [Arguments(false, 64, false, "i0,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i33,i47,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i48,i32,i31,i30,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i62,i0", "/Move:0>30:i0/////", "0,30,30,30,30,30,30")]
    [Arguments(false, 64, true, "i0,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i33,i47,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i48,i32,i31,i30,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i62,i0", "/Move:0>62:i0/////", "0,62,62,62,62,62,62")]
    [Arguments(false, 129, false, "i0,i93,i92,i91,i90,i89,i88,i87,i86,i85,i84,i83,i82,i81,i94,i80,i78,i77,i76,i75,i74,i73,i72,i71,i70,i69,i68,i67,i66,i79,i95,i96,i97,i126,i125,i124,i123,i122,i121,i120,i119,i118,i117,i116,i115,i114,i113,i112,i111,i110,i109,i108,i107,i106,i105,i104,i103,i102,i101,i100,i99,i98,i65,i127,i64,i62,i28,i27,i26,i25,i24,i23,i22,i21,i20,i19,i18,i17,i16,i29,i15,i13,i12,i11,i10,i9,i8,i7,i6,i5,i4,i3,i2,i1,i14,i30,i31,i32,i61,i60,i59,i58,i57,i56,i55,i54,i53,i52,i51,i50,i49,i48,i47,i46,i45,i44,i43,i42,i41,i40,i39,i38,i37,i36,i35,i34,i33,i63,i0", "/Move:0>63:i0/////", "0,63,63,63,63,63,63")]
    [Arguments(false, 129, true, "i0,i93,i92,i91,i90,i89,i88,i87,i86,i85,i84,i83,i82,i81,i94,i80,i78,i77,i76,i75,i74,i73,i72,i71,i70,i69,i68,i67,i66,i79,i95,i96,i97,i126,i125,i124,i123,i122,i121,i120,i119,i118,i117,i116,i115,i114,i113,i112,i111,i110,i109,i108,i107,i106,i105,i104,i103,i102,i101,i100,i99,i98,i65,i127,i64,i62,i28,i27,i26,i25,i24,i23,i22,i21,i20,i19,i18,i17,i16,i29,i15,i13,i12,i11,i10,i9,i8,i7,i6,i5,i4,i3,i2,i1,i14,i30,i31,i32,i61,i60,i59,i58,i57,i56,i55,i54,i53,i52,i51,i50,i49,i48,i47,i46,i45,i44,i43,i42,i41,i40,i39,i38,i37,i36,i35,i34,i33,i63,i0", "/Move:0>127:i0/////", "0,127,127,127,127,127,127")]
    [Arguments(true, 4, false, "i0,i1,i2,i0", "////Move:0>2:i0/Move:2>0:i0|Move:3>1:i0/", "0,0,0,0,2,0,0")]
    [Arguments(true, 4, true, "i0,i1,i2,i0", "////Move:0>2:i0/Move:2>0:i0|Move:3>1:i0/", "0,0,0,0,2,0,0")]
    [Arguments(true, 64, false, "i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i0", "////Move:0>62:i0/Move:62>0:i0|Move:63>1:i0/", "0,0,0,0,62,0,0")]
    [Arguments(true, 64, true, "i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i0", "////Move:0>62:i0/Move:62>0:i0|Move:63>1:i0/", "0,0,0,0,62,0,0")]
    [Arguments(true, 129, false, "i64,i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i63,i65,i66,i67,i68,i69,i70,i71,i72,i73,i74,i75,i76,i77,i78,i79,i80,i81,i82,i83,i84,i85,i86,i87,i88,i89,i90,i91,i92,i93,i94,i95,i96,i97,i98,i99,i100,i101,i102,i103,i104,i105,i106,i107,i108,i109,i110,i111,i112,i113,i114,i115,i116,i117,i118,i119,i120,i121,i122,i123,i124,i125,i126,i127,i0", "/Move:1>0:i0///Move:0>127:i0/Move:127>0:i0|Move:128>1:i0/", "0,1,1,1,0,2,2")]
    [Arguments(true, 129, true, "i64,i0,i1,i2,i3,i4,i5,i6,i7,i8,i9,i10,i11,i12,i13,i14,i15,i16,i17,i18,i19,i20,i21,i22,i23,i24,i25,i26,i27,i28,i29,i30,i31,i32,i33,i34,i35,i36,i37,i38,i39,i40,i41,i42,i43,i44,i45,i46,i47,i48,i49,i50,i51,i52,i53,i54,i55,i56,i57,i58,i59,i60,i61,i62,i63,i65,i66,i67,i68,i69,i70,i71,i72,i73,i74,i75,i76,i77,i78,i79,i80,i81,i82,i83,i84,i85,i86,i87,i88,i89,i90,i91,i92,i93,i94,i95,i96,i97,i98,i99,i100,i101,i102,i103,i104,i105,i106,i107,i108,i109,i110,i111,i112,i113,i114,i115,i116,i117,i118,i119,i120,i121,i122,i123,i124,i125,i126,i127,i0", "/Move:1>127:i0////Move:127>0:i0|Move:128>1:i0/", "0,0,0,0,0,2,2")]
    public async Task DuplicateSourceMovesMatchNative(bool live, int count, bool pending, string initial, string events, string positions)
    {
        const int changedKey = 2;
        var rows = CreateRows(count);
        var source = new ObservableCollection<Row>(rows);
        source[count - 1] = rows[0];
        var view = CreateView(source, live);
        _ = view.MoveCurrentTo(rows[0]);
        var trace = new Trace(view, rows, initial, events, positions, rows[0]);
        await trace.VerifyAsync();
        if (pending)
        {
            rows[0].Key = changedKey;
        }

        source.Move(count - 1, 1);
        await trace.VerifyAsync();
        source.Move(0, count - 1);
        await trace.VerifyAsync();
        source.Move(count - 1, 0);
        await trace.VerifyAsync();
        if (!pending)
        {
            rows[0].Key = changedKey;
        }

        Pump();
        await trace.VerifyAsync();
        rows[0].Key = 0;
        Pump();
        await trace.VerifyAsync();
        rows[0].Key = 1;
        Pump();
        await trace.VerifyAsync();
        await trace.VerifyIdleAsync();
    }

    /// <summary>Creates distinct rows with equal initial keys.</summary>
    /// <param name="count">The row count.</param>
    /// <returns>The distinct row objects.</returns>
    private static Row[] CreateRows(int count)
    {
        var rows = new Row[count];
        for (var index = 0; index < count; index++)
        {
            rows[index] = new($"i{index}");
        }

        return rows;
    }

    /// <summary>Creates a sorted view with the requested live setting.</summary>
    /// <param name="source">The source occurrences.</param>
    /// <param name="live">Whether live sorting is enabled.</param>
    /// <returns>The sorted view.</returns>
    private static ListCollectionView CreateView(ObservableCollection<Row> source, bool live)
    {
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.IsLiveSorting = live;
        return view;
    }

    /// <summary>Drains pending live shaping without creating a window.</summary>
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Replays fixed native notifications to check every projected object and currency position.</summary>
    private sealed class Trace
    {
        /// <summary>The observed sorted view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The original objects indexed by identifier.</summary>
        private readonly Dictionary<string, Row> _rows;

        /// <summary>The expected projected occurrences.</summary>
        private readonly List<Row> _expected;

        /// <summary>The fixed native notification streams.</summary>
        private readonly string[] _stages;

        /// <summary>The fixed native current positions.</summary>
        private readonly int[] _positions;

        /// <summary>The expected current object.</summary>
        private readonly object? _current;

        /// <summary>The current notification batch.</summary>
        private readonly List<string> _actual = [];

        /// <summary>Whether all observed moves retain their single object payload.</summary>
        private bool _validPayloads = true;

        /// <summary>The next native stage to verify.</summary>
        private int _stage;

        /// <summary>Initializes a new instance of the <see cref="Trace"/> class.</summary>
        /// <param name="sourceView">The observed view.</param>
        /// <param name="sourceRows">The original objects.</param>
        /// <param name="initial">The native initial occurrence order.</param>
        /// <param name="events">The native notification streams.</param>
        /// <param name="nativePositions">The native currency positions.</param>
        /// <param name="expectedCurrent">The explicitly selected object, when supplied.</param>
        public Trace(ListCollectionView sourceView, Row[] sourceRows, string initial, string events, string nativePositions, Row? expectedCurrent = null)
        {
            _view = sourceView;
            _rows = [with(comparer: StringComparer.Ordinal)];
            foreach (var row in sourceRows)
            {
                _rows.Add(row.Id, row);
            }

            _expected = [];
            foreach (var id in initial.Split(','))
            {
                _expected.Add(_rows[id]);
            }

            _stages = events.Split('/');
            var nativePositionParts = nativePositions.Split(',');
            _positions = new int[nativePositionParts.Length];
            for (var index = 0; index < nativePositionParts.Length; index++)
            {
                _positions[index] = int.Parse(nativePositionParts[index], CultureInfo.InvariantCulture);
            }

            _current = expectedCurrent ?? _expected[_positions[0]];
            ((INotifyCollectionChanged)_view).CollectionChanged += (_, change) =>
            {
                _actual.Add($"{change.Action}:{change.OldStartingIndex}>{change.NewStartingIndex}:{Names(change.NewItems ?? change.OldItems ?? Array.Empty<Row>())}");
                _validPayloads &= change.Action == NotifyCollectionChangedAction.Move
                    && change.OldItems?.Count == 1
                    && change.NewItems?.Count == 1
                    && ReferenceEquals(change.OldItems[0], change.NewItems[0]);
            };
        }

        /// <summary>Checks a native notification stage and its resulting projection.</summary>
        /// <returns>The assertion task.</returns>
        public async Task VerifyAsync()
        {
            await Assert.That(string.Join('|', _actual)).IsEqualTo(_stages[_stage]);
            foreach (var move in _stages[_stage].Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = move.Split(':');
                var indices = parts[1].Split('>');
                var oldIndex = int.Parse(indices[0], CultureInfo.InvariantCulture);
                var newIndex = int.Parse(indices[1], CultureInfo.InvariantCulture);
                await Assert.That(ReferenceEquals(_expected[oldIndex], _rows[parts[2]])).IsTrue();
                var item = _expected[oldIndex];
                _expected.RemoveAt(oldIndex);
                _expected.Insert(newIndex, item);
            }

            await VerifyProjectionAsync(_positions[_stage]);
            _actual.Clear();
            _stage++;
        }

        /// <summary>Checks a second pump has no additional notifications or moves.</summary>
        /// <returns>The assertion task.</returns>
        public async Task VerifyIdleAsync()
        {
            await Assert.That(_stage).IsEqualTo(_stages.Length);
            Pump();
            await Assert.That(_actual.Count).IsEqualTo(0);
            await VerifyProjectionAsync(_positions[^1]);
        }

        /// <summary>Formats identifiers while retaining duplicate occurrences.</summary>
        /// <param name="items">The projected occurrences.</param>
        /// <returns>The comma-separated identifiers.</returns>
        private static string Names(IEnumerable items)
        {
            var names = new List<string>();
            foreach (Row row in items)
            {
                names.Add(row.Id);
            }

            return string.Join(',', names);
        }

        /// <summary>Checks every projected identity and currency property.</summary>
        /// <param name="position">The expected current position.</param>
        /// <returns>The assertion task.</returns>
        private async Task VerifyProjectionAsync(int position)
        {
            await Assert.That(Names(_view)).IsEqualTo(Names(_expected));
            await Assert.That(_view.Count).IsEqualTo(_expected.Count);
            for (var index = 0; index < _expected.Count; index++)
            {
                await Assert.That(ReferenceEquals(_view.GetItemAt(index), _expected[index])).IsTrue();
            }

            await Assert.That(_validPayloads).IsTrue();
            await Assert.That(ReferenceEquals(_view.CurrentItem, _current)).IsTrue();
            await Assert.That(_view.CurrentPosition).IsEqualTo(position);
            await Assert.That(_view.IsCurrentBeforeFirst).IsFalse();
            await Assert.That(_view.IsCurrentAfterLast).IsFalse();
        }
    }

    /// <summary>A stable identity with a notifying sort key.</summary>
    /// <param name="id">The stable identifier.</param>
    private sealed class Row(string id) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the stable identifier.</summary>
        public string Id { get; } = id;

        /// <summary>Gets or sets the live sort key.</summary>
        public int Key
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Key)));
            }
        } = 1;
    }
}
