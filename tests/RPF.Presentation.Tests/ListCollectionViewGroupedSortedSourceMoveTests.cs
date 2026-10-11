// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Native WPF grouped sorted source move trace parity.</summary>
[NotInParallel]
public sealed class ListCollectionViewGroupedSortedSourceMoveTests
{
    /// <summary>Checks group and view callbacks against native WPF, including stale currency.</summary>
    /// <param name="live">Whether live sorting is enabled.</param>
    /// <param name="duplicate">Whether occurrence two repeats occurrence zero.</param>
    /// <param name="count">The source size.</param>
    /// <param name="from">The old source index.</param>
    /// <param name="to">The new source index.</param>
    /// <param name="expected">The native callback and final-state trace.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, 4, 0, 3, NativeTraces.Case00)]
    [Arguments(false, false, 4, 3, 0, NativeTraces.Case01)]
    [Arguments(false, false, 4, 1, 2, NativeTraces.Case02)]
    [Arguments(false, false, 8, 0, 3, NativeTraces.Case03)]
    [Arguments(false, false, 8, 3, 0, NativeTraces.Case04)]
    [Arguments(false, false, 8, 1, 2, NativeTraces.Case05)]
    [Arguments(false, false, 40, 0, 3, NativeTraces.Case06)]
    [Arguments(false, false, 40, 3, 0, NativeTraces.Case07)]
    [Arguments(false, false, 40, 1, 2, NativeTraces.Case08)]
    [Arguments(false, false, 70, 0, 3, NativeTraces.Case09)]
    [Arguments(false, false, 70, 3, 0, NativeTraces.Case10)]
    [Arguments(false, false, 70, 1, 2, NativeTraces.Case11)]
    [Arguments(false, true, 4, 0, 3, NativeTraces.Case12)]
    [Arguments(false, true, 4, 3, 0, NativeTraces.Case13)]
    [Arguments(false, true, 4, 1, 2, NativeTraces.Case14)]
    [Arguments(false, true, 8, 0, 3, NativeTraces.Case15)]
    [Arguments(false, true, 8, 3, 0, NativeTraces.Case16)]
    [Arguments(false, true, 8, 1, 2, NativeTraces.Case17)]
    [Arguments(false, true, 40, 0, 3, NativeTraces.Case18)]
    [Arguments(false, true, 40, 3, 0, NativeTraces.Case19)]
    [Arguments(false, true, 40, 1, 2, NativeTraces.Case20)]
    [Arguments(false, true, 70, 0, 3, NativeTraces.Case21)]
    [Arguments(false, true, 70, 3, 0, NativeTraces.Case22)]
    [Arguments(false, true, 70, 1, 2, NativeTraces.Case23)]
    [Arguments(true, false, 4, 0, 3, NativeTraces.Case24)]
    [Arguments(true, false, 4, 3, 0, NativeTraces.Case25)]
    [Arguments(true, false, 4, 1, 2, NativeTraces.Case26)]
    [Arguments(true, false, 8, 0, 3, NativeTraces.Case27)]
    [Arguments(true, false, 8, 3, 0, NativeTraces.Case28)]
    [Arguments(true, false, 8, 1, 2, NativeTraces.Case29)]
    [Arguments(true, false, 40, 0, 3, NativeTraces.Case30)]
    [Arguments(true, false, 40, 3, 0, NativeTraces.Case31)]
    [Arguments(true, false, 40, 1, 2, NativeTraces.Case32)]
    [Arguments(true, false, 70, 0, 3, NativeTraces.Case33)]
    [Arguments(true, false, 70, 3, 0, NativeTraces.Case34)]
    [Arguments(true, false, 70, 1, 2, NativeTraces.Case35)]
    [Arguments(true, true, 4, 0, 3, NativeTraces.Case36)]
    [Arguments(true, true, 4, 3, 0, NativeTraces.Case37)]
    [Arguments(true, true, 4, 1, 2, NativeTraces.Case38)]
    [Arguments(true, true, 8, 0, 3, NativeTraces.Case39)]
    [Arguments(true, true, 8, 3, 0, NativeTraces.Case40)]
    [Arguments(true, true, 8, 1, 2, NativeTraces.Case41)]
    [Arguments(true, true, 40, 0, 3, NativeTraces.Case42)]
    [Arguments(true, true, 40, 3, 0, NativeTraces.Case43)]
    [Arguments(true, true, 40, 1, 2, NativeTraces.Case44)]
    [Arguments(true, true, 70, 0, 3, NativeTraces.Case45)]
    [Arguments(true, true, 70, 3, 0, NativeTraces.Case46)]
    [Arguments(true, true, 70, 1, 2, NativeTraces.Case47)]
    public Task GroupedSortedSourceMoveMatchesNative(bool live, bool duplicate, int count, int from, int to, string expected) =>
        VerifyMoveAsync(live, duplicate, count, from, to, expected);

    /// <summary>Creates the grouped view and checks the source mutation.</summary>
    /// <param name="live">Whether live sorting is enabled.</param>
    /// <param name="duplicate">Whether the source repeats an object.</param>
    /// <param name="count">The source size.</param>
    /// <param name="from">The old source index.</param>
    /// <param name="to">The new source index.</param>
    /// <param name="expected">The native trace.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyMoveAsync(bool live, bool duplicate, int count, int from, int to, string expected)
    {
        const int duplicateIndex = 2;
        var rows = CreateRows(count);
        if (duplicate)
        {
            rows[duplicateIndex] = rows[0];
        }

        var source = new ObservableCollection<Row>(rows);
        var view = new ListCollectionView(source);
        view.SortDescriptions.Add(new(nameof(Row.Key), ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Group)));
        view.IsLiveSorting = live;
        _ = view.MoveCurrentToPosition(1);
        var current = view.CurrentItem;
        var trace = new Trace(view, rows[from]);
        source.Move(from, to);
        await Assert.That(trace.Result).IsEqualTo(expected);
        await Assert.That(trace.ValidPayloads).IsTrue();
        await Assert.That(ReferenceEquals(view.CurrentItem, current)).IsTrue();
        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(view.Count).IsEqualTo(count);
        var flat = new List<object>();
        foreach (var entry in view.Groups!)
        {
            var group = (CollectionViewGroup)entry;
            flat.AddRange(group.Items);
        }

        await Assert.That(Names(flat)).IsEqualTo(Names(view));
    }

    /// <summary>Creates stable identities with alternating group membership.</summary>
    /// <param name="count">The source size.</param>
    /// <returns>The source rows.</returns>
    private static Row[] CreateRows(int count)
    {
        const int groupCount = 2;
        var rows = new Row[count];
        for (var index = 0; index < count; index++)
        {
            rows[index] = new($"i{index.ToString(CultureInfo.InvariantCulture)}", index % groupCount == 0 ? "A" : "B");
        }

        return rows;
    }

    /// <summary>Gets the occurrence identifiers of a sequence.</summary>
    /// <param name="items">The sequence.</param>
    /// <returns>The comma-separated identifiers.</returns>
    private static string Names(IEnumerable items)
    {
        var names = new List<string>();
        foreach (var item in items)
        {
            names.Add(item.ToString()!);
        }

        return string.Join(",", names);
    }

    /// <summary>Captured native WPF traces for the parameterized cases.</summary>
    private static class NativeTraces
    {
        /// <summary>Native observation Case00.</summary>
        public const string Case00 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nAFTER V[i0,i2,i1,i3] G[A:i0,i2;B:i1,i3] C[i2@1]";

        /// <summary>Native observation Case01.</summary>
        public const string Case01 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nGB Move 1>0 V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]\nV Move 3>2 V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]" +
            "\nAFTER V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]";

        /// <summary>Native observation Case02.</summary>
        public const string Case02 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nAFTER V[i0,i2,i1,i3] G[A:i0,i2;B:i1,i3] C[i2@1]";

        /// <summary>Native observation Case03.</summary>
        public const string Case03 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nGA Move 0>1 V[i2,i0,i4,i6,i1,i3,i5,i7] G[A:i2,i0,i4,i6;B:i1,i3,i5,i7] C[i2@1]\nV Move 0>1 V[i2," +
            "i0,i4,i6,i1,i3,i5,i7] G[A:i2,i0,i4,i6;B:i1,i3,i5,i7] C[i2@1]\nAFTER V[i2,i0,i4,i6,i1,i3,i5,i7] G[A:i2,i0,i4,i6;B:i1,i3,i5,i7] C[i2@1]";

        /// <summary>Native observation Case04.</summary>
        public const string Case04 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i1,i3,i5,i7] G[A:i0,i2,i4,i6;B:i1,i3,i5,i7] C[i2@1]";

        /// <summary>Native observation Case05.</summary>
        public const string Case05 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i1,i3,i5,i7] G[A:i0,i2,i4,i6;B:i1,i3,i5,i7] C[i2@1]";

        /// <summary>Native observation Case06.</summary>
        public const string Case06 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGA Move 0>9 V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29" +
            ",i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i2" +
            "3,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 0>9 V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18," +
            "i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36," +
            "i30,i20,i0,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAFTER" +
            " V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13" +
            ",i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3" +
            ",i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case07.</summary>
        public const string Case07 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGB Move 11>9 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i2" +
            "9,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i" +
            "23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 31>29 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i" +
            "18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i3" +
            "4,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAF" +
            "TER V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11," +
            "i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19" +
            ",i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case08.</summary>
        public const string Case08 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGB Move 10>9 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i2" +
            "9,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i" +
            "23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 30>29 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i" +
            "18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i3" +
            "4,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAF" +
            "TER V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11," +
            "i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i2,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19" +
            ",i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case09.</summary>
        public const string Case09 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGA Move 0>16 V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i3" +
            "0,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23" +
            ",i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i28" +
            ",i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i2" +
            "1,i19,i25,i69] C[i38@1]\nV Move 0>16 V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2,i68,i1" +
            "6,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29" +
            ",i27,i17,i23,i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18" +
            ",i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i2" +
            "7,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2," +
            "i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i" +
            "31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i2,i68,i" +
            "16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31," +
            "i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case10.</summary>
        public const string Case10 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGB Move 23>17 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i" +
            "30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29,i27,i17,i2" +
            "3,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i2" +
            "8,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29,i27,i17,i23,i" +
            "21,i19,i25,i69] C[i38@1]\nV Move 58>52 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68," +
            "i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i" +
            "29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i" +
            "18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29," +
            "i27,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i" +
            "2,i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7" +
            ",i31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68" +
            ",i16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i3" +
            "1,i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case11.</summary>
        public const string Case11 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGB Move 24>17 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i" +
            "30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29,i27,i17,i2" +
            "3,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i18,i32,i30,i2" +
            "8,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29,i27,i17,i23,i" +
            "21,i19,i25,i69] C[i38@1]\nV Move 59>52 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68," +
            "i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i" +
            "29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68,i16,i" +
            "18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29," +
            "i27,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i" +
            "2,i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7" +
            ",i31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i2,i68" +
            ",i16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i3" +
            "1,i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case12.</summary>
        public const string Case12 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nAFTER V[i0,i0,i1,i3] G[A:i0,i0;B:i1,i3] C[i0@1]";

        /// <summary>Native observation Case13.</summary>
        public const string Case13 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nGB Move 1>0 V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]\nV Move 3>2 V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]" +
            "\nAFTER V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]";

        /// <summary>Native observation Case14.</summary>
        public const string Case14 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nAFTER V[i0,i0,i1,i3] G[A:i0,i0;B:i1,i3] C[i0@1]";

        /// <summary>Native observation Case15.</summary>
        public const string Case15 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nGA Move 0>1 V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]\nV Move 0>1 V[i0," +
            "i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]\nAFTER V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]";

        /// <summary>Native observation Case16.</summary>
        public const string Case16 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]";

        /// <summary>Native observation Case17.</summary>
        public const string Case17 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]";

        /// <summary>Native observation Case18.</summary>
        public const string Case18 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGA Move 0>9 V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29" +
            ",i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i2" +
            "3,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 0>9 V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18," +
            "i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36," +
            "i30,i20,i0,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAFTER" +
            " V[i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11,i13" +
            ",i15,i17,i39] G[A:i22,i24,i26,i28,i32,i34,i36,i30,i20,i0,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3" +
            ",i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case19.</summary>
        public const string Case19 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGB Move 11>9 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i2" +
            "9,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i" +
            "23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 31>29 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i" +
            "18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i3" +
            "4,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAF" +
            "TER V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19,i1,i5,i7,i9,i11," +
            "i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i3,i19" +
            ",i1,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case20.</summary>
        public const string Case20 =
            "BEFORE i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i19,i1,i3,i5,i7,i9,i11" +
            ",i13,i15,i17,i39 CURRENT i22@1\nGB Move 10>9 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i2" +
            "9,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i" +
            "23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nV Move 30>29 V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i" +
            "18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i3" +
            "4,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]\nAF" +
            "TER V[i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38,i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19,i3,i5,i7,i9,i11," +
            "i13,i15,i17,i39] G[A:i0,i22,i24,i26,i28,i32,i34,i36,i30,i20,i18,i0,i4,i6,i8,i10,i12,i14,i16,i38;B:i23,i25,i27,i21,i29,i31,i33,i35,i37,i1,i19" +
            ",i3,i5,i7,i9,i11,i13,i15,i17,i39] C[i22@1]";

        /// <summary>Native observation Case21.</summary>
        public const string Case21 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGA Move 0>16 V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i3" +
            "0,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23" +
            ",i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i28" +
            ",i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i2" +
            "1,i19,i25,i69] C[i38@1]\nV Move 0>16 V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0,i68,i1" +
            "6,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29" +
            ",i27,i17,i23,i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18" +
            ",i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i2" +
            "7,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0," +
            "i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i" +
            "31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i0,i34,i14,i12,i10,i8,i6,i4,i0,i68,i" +
            "16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31," +
            "i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case22.</summary>
        public const string Case22 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGB Move 23>17 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i" +
            "30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29,i27,i17,i2" +
            "3,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i2" +
            "8,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29,i27,i17,i23,i" +
            "21,i19,i25,i69] C[i38@1]\nV Move 58>52 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68," +
            "i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i" +
            "29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i" +
            "18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i31,i29," +
            "i27,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i" +
            "0,i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7" +
            ",i31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68" +
            ",i16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i3,i33,i13,i11,i9,i15,i5,i1,i7,i3" +
            "1,i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case23.</summary>
        public const string Case23 =
            "BEFORE i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i28,i26,i24,i22,i2" +
            "0,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i33,i13,i11,i9,i15,i5,i3,i1,i7,i31,i29,i27,i17,i23,i21,i19,i25,i69 CUR" +
            "RENT i38@1\nGB Move 24>17 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i" +
            "30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29,i27,i17,i2" +
            "3,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i18,i32,i30,i2" +
            "8,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29,i27,i17,i23,i" +
            "21,i19,i25,i69] C[i38@1]\nV Move 59>52 V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68," +
            "i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i" +
            "29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68,i16,i" +
            "18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i31,i29," +
            "i27,i17,i23,i21,i19,i25,i69] C[i38@1]\nAFTER V[i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i" +
            "0,i68,i16,i18,i32,i30,i28,i26,i24,i22,i20,i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7" +
            ",i31,i29,i27,i17,i23,i21,i19,i25,i69] G[A:i0,i38,i40,i42,i44,i46,i48,i50,i52,i66,i64,i62,i36,i58,i56,i54,i60,i34,i14,i12,i10,i8,i6,i4,i0,i68" +
            ",i16,i18,i32,i30,i28,i26,i24,i22,i20;B:i37,i39,i41,i43,i45,i47,i49,i51,i53,i67,i65,i63,i61,i59,i57,i55,i35,i1,i33,i13,i11,i9,i15,i5,i3,i7,i3" +
            "1,i29,i27,i17,i23,i21,i19,i25,i69] C[i38@1]";

        /// <summary>Native observation Case24.</summary>
        public const string Case24 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nAFTER V[i0,i2,i1,i3] G[A:i0,i2;B:i1,i3] C[i2@1]";

        /// <summary>Native observation Case25.</summary>
        public const string Case25 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nGB Move 1>0 V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]\nV Move 3>2 V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]" +
            "\nAFTER V[i0,i2,i3,i1] G[A:i0,i2;B:i3,i1] C[i2@1]";

        /// <summary>Native observation Case26.</summary>
        public const string Case26 =
            "BEFORE i0,i2,i1,i3 CURRENT i2@1\nAFTER V[i0,i2,i1,i3] G[A:i0,i2;B:i1,i3] C[i2@1]";

        /// <summary>Native observation Case27.</summary>
        public const string Case27 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i1,i3,i5,i7] G[A:i0,i2,i4,i6;B:i1,i3,i5,i7] C[i2@1]";

        /// <summary>Native observation Case28.</summary>
        public const string Case28 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nGB Move 1>0 V[i0,i2,i4,i6,i3,i1,i5,i7] G[A:i0,i2,i4,i6;B:i3,i1,i5,i7] C[i2@1]\nV Move 5>4 V[i0," +
            "i2,i4,i6,i3,i1,i5,i7] G[A:i0,i2,i4,i6;B:i3,i1,i5,i7] C[i2@1]\nAFTER V[i0,i2,i4,i6,i3,i1,i5,i7] G[A:i0,i2,i4,i6;B:i3,i1,i5,i7] C[i2@1]";

        /// <summary>Native observation Case29.</summary>
        public const string Case29 =
            "BEFORE i0,i2,i4,i6,i1,i3,i5,i7 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i1,i3,i5,i7] G[A:i0,i2,i4,i6;B:i1,i3,i5,i7] C[i2@1]";

        /// <summary>Native observation Case30.</summary>
        public const string Case30 =
            "BEFORE i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15" +
            ",i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i1,i3,i5," +
            "i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i2@1]";

        /// <summary>Native observation Case31.</summary>
        public const string Case31 =
            "BEFORE i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i2@1\nGB Move 1>0 V[i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i" +
            "13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3," +
            "i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i2@1]\nV Move 21>20 V[i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22," +
            "i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i2,i4,i6,i8,i10,i12,i14,i" +
            "16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i2@1]\nAFTER " +
            "V[i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33," +
            "i35,i37,i39] G[A:i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25" +
            ",i27,i29,i31,i33,i35,i37,i39] C[i2@1]";

        /// <summary>Native observation Case32.</summary>
        public const string Case32 =
            "BEFORE i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i2@1\nAFTER V[i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15" +
            ",i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i1,i3,i5," +
            "i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i2@1]";

        /// <summary>Native observation Case33.</summary>
        public const string Case33 =
            "BEFORE i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nGA Move 1>0 V[i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56," +
            "i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i" +
            "63,i65,i67,i69] G[A:i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i" +
            "60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63," +
            "i65,i67,i69] C[i0@1]\nV Move 1>0 V[i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i5" +
            "2,i54,i56,i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57" +
            ",i59,i61,i63,i65,i67,i69] G[A:i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54" +
            ",i56,i58,i60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i5" +
            "9,i61,i63,i65,i67,i69] C[i0@1]\nAFTER V[i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i" +
            "50,i52,i54,i56,i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i5" +
            "5,i57,i59,i61,i63,i65,i67,i69] G[A:i0,i64,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i5" +
            "2,i54,i56,i58,i60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i" +
            "57,i59,i61,i63,i65,i67,i69] C[i0@1]";

        /// <summary>Native observation Case34.</summary>
        public const string Case34 =
            "BEFORE i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nGB Move 1>0 V[i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56," +
            "i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i" +
            "63,i65,i67,i69] G[A:i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i" +
            "60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63," +
            "i65,i67,i69] C[i0@1]\nV Move 36>35 V[i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50," +
            "i52,i54,i56,i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i" +
            "57,i59,i61,i63,i65,i67,i69] G[A:i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i" +
            "54,i56,i58,i60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57," +
            "i59,i61,i63,i65,i67,i69] C[i0@1]\nAFTER V[i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48" +
            ",i50,i52,i54,i56,i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53," +
            "i55,i57,i59,i61,i63,i65,i67,i69] G[A:i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50," +
            "i52,i54,i56,i58,i60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55" +
            ",i57,i59,i61,i63,i65,i67,i69] C[i0@1]";

        /// <summary>Native observation Case35.</summary>
        public const string Case35 =
            "BEFORE i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nAFTER V[i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i6" +
            "0,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65" +
            ",i67,i69] G[A:i64,i0,i2,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62" +
            ",i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i6" +
            "7,i69] C[i0@1]";

        /// <summary>Native observation Case36.</summary>
        public const string Case36 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nAFTER V[i0,i0,i1,i3] G[A:i0,i0;B:i1,i3] C[i0@1]";

        /// <summary>Native observation Case37.</summary>
        public const string Case37 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nGB Move 1>0 V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]\nV Move 3>2 V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]" +
            "\nAFTER V[i0,i0,i3,i1] G[A:i0,i0;B:i3,i1] C[i0@1]";

        /// <summary>Native observation Case38.</summary>
        public const string Case38 =
            "BEFORE i0,i0,i1,i3 CURRENT i0@1\nAFTER V[i0,i0,i1,i3] G[A:i0,i0;B:i1,i3] C[i0@1]";

        /// <summary>Native observation Case39.</summary>
        public const string Case39 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]";

        /// <summary>Native observation Case40.</summary>
        public const string Case40 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nGB Move 1>0 V[i0,i0,i4,i6,i3,i1,i5,i7] G[A:i0,i0,i4,i6;B:i3,i1,i5,i7] C[i0@1]\nV Move 5>4 V[i0," +
            "i0,i4,i6,i3,i1,i5,i7] G[A:i0,i0,i4,i6;B:i3,i1,i5,i7] C[i0@1]\nAFTER V[i0,i0,i4,i6,i3,i1,i5,i7] G[A:i0,i0,i4,i6;B:i3,i1,i5,i7] C[i0@1]";

        /// <summary>Native observation Case41.</summary>
        public const string Case41 =
            "BEFORE i0,i0,i4,i6,i1,i3,i5,i7 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i1,i3,i5,i7] G[A:i0,i0,i4,i6;B:i1,i3,i5,i7] C[i0@1]";

        /// <summary>Native observation Case42.</summary>
        public const string Case42 =
            "BEFORE i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15" +
            ",i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i1,i3,i5," +
            "i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i0@1]";

        /// <summary>Native observation Case43.</summary>
        public const string Case43 =
            "BEFORE i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i0@1\nGB Move 1>0 V[i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i" +
            "13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3," +
            "i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i0@1]\nV Move 21>20 V[i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22," +
            "i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i0,i4,i6,i8,i10,i12,i14,i" +
            "16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i0@1]\nAFTER " +
            "V[i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33," +
            "i35,i37,i39] G[A:i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25" +
            ",i27,i29,i31,i33,i35,i37,i39] C[i0@1]";

        /// <summary>Native observation Case44.</summary>
        public const string Case44 =
            "BEFORE i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31" +
            ",i33,i35,i37,i39 CURRENT i0@1\nAFTER V[i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i1,i3,i5,i7,i9,i11,i13,i15" +
            ",i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] G[A:i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38;B:i1,i3,i5," +
            "i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39] C[i0@1]";

        /// <summary>Native observation Case45.</summary>
        public const string Case45 =
            "BEFORE i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nGA Move 1>0 V[i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56," +
            "i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i" +
            "63,i65,i67,i69] G[A:i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i" +
            "60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63," +
            "i65,i67,i69] C[i0@1]\nV Move 1>0 V[i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i5" +
            "2,i54,i56,i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57" +
            ",i59,i61,i63,i65,i67,i69] G[A:i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54" +
            ",i56,i58,i60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i5" +
            "9,i61,i63,i65,i67,i69] C[i0@1]\nAFTER V[i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i" +
            "50,i52,i54,i56,i58,i60,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i5" +
            "5,i57,i59,i61,i63,i65,i67,i69] G[A:i0,i64,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i5" +
            "2,i54,i56,i58,i60,i62,i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i" +
            "57,i59,i61,i63,i65,i67,i69] C[i0@1]";

        /// <summary>Native observation Case46.</summary>
        public const string Case46 =
            "BEFORE i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nGB Move 1>0 V[i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56," +
            "i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i" +
            "63,i65,i67,i69] G[A:i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i" +
            "60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63," +
            "i65,i67,i69] C[i0@1]\nV Move 36>35 V[i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50," +
            "i52,i54,i56,i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i" +
            "57,i59,i61,i63,i65,i67,i69] G[A:i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i" +
            "54,i56,i58,i60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57," +
            "i59,i61,i63,i65,i67,i69] C[i0@1]\nAFTER V[i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48" +
            ",i50,i52,i54,i56,i58,i60,i62,i66,i68,i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53," +
            "i55,i57,i59,i61,i63,i65,i67,i69] G[A:i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50," +
            "i52,i54,i56,i58,i60,i62,i66,i68;B:i3,i1,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55" +
            ",i57,i59,i61,i63,i65,i67,i69] C[i0@1]";

        /// <summary>Native observation Case47.</summary>
        public const string Case47 =
            "BEFORE i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62,i66,i6" +
            "8,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i67,i69 CUR" +
            "RENT i0@1\nAFTER V[i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i6" +
            "0,i62,i66,i68,i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65" +
            ",i67,i69] G[A:i64,i0,i0,i4,i6,i8,i10,i12,i14,i16,i18,i20,i22,i24,i26,i28,i30,i32,i34,i36,i38,i40,i42,i44,i46,i48,i50,i52,i54,i56,i58,i60,i62" +
            ",i66,i68;B:i1,i3,i5,i7,i9,i11,i13,i15,i17,i19,i21,i23,i25,i27,i29,i31,i33,i35,i37,i39,i41,i43,i45,i47,i49,i51,i53,i55,i57,i59,i61,i63,i65,i6" +
            "7,i69] C[i0@1]";
    }

    /// <summary>Records callbacks while the grouped projection is observable.</summary>
    private sealed class Trace
    {
        /// <summary>The observed view.</summary>
        private readonly ListCollectionView _view;

        /// <summary>The moved source identity.</summary>
        private readonly object _moved;

        /// <summary>The callback snapshots.</summary>
        private readonly List<string> _events = [];

        /// <summary>Initializes a new instance of the <see cref="Trace"/> class.</summary>
        /// <param name="view">The view.</param>
        /// <param name="moved">The moved source object.</param>
        public Trace(ListCollectionView view, object moved)
        {
            _view = view;
            _moved = moved;
            _events.Add($"BEFORE {Names(view)} CURRENT {view.CurrentItem}@{view.CurrentPosition}");
            foreach (var entry in view.Groups!)
            {
                var group = (CollectionViewGroup)entry;
                ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, e) =>
                {
                    Validate(e);
                    _events.Add($"G{group.Name} {e.Action} {e.OldStartingIndex}>{e.NewStartingIndex} {State()}");
                };
            }

            ((INotifyCollectionChanged)view).CollectionChanged += (_, e) =>
            {
                Validate(e);
                _events.Add($"V {e.Action} {e.OldStartingIndex}>{e.NewStartingIndex} {State()}");
            };
            view.CurrentChanged += (_, _) => _events.Add($"CC {State()}");
            ((INotifyPropertyChanged)view).PropertyChanged += (_, e) => _events.Add($"P {e.PropertyName} {State()}");
        }

        /// <summary>Gets a value indicating whether callbacks carry the moved source identity.</summary>
        public bool ValidPayloads { get; private set; } = true;

        /// <summary>Gets all callbacks followed by the final projection state.</summary>
        public string Result => $"{string.Join("\n", _events)}\nAFTER {State()}";

        /// <summary>Validates an occurrence move payload.</summary>
        /// <param name="e">The callback payload.</param>
        private void Validate(NotifyCollectionChangedEventArgs e) =>
            ValidPayloads &= e.Action == NotifyCollectionChangedAction.Move
                && e.NewItems?.Count == 1 && e.OldItems?.Count == 1
                && ReferenceEquals(e.NewItems[0], e.OldItems[0])
                && ReferenceEquals(e.NewItems[0], _moved);

        /// <summary>Gets the projection and currency visible inside each callback.</summary>
        /// <returns>The state snapshot.</returns>
        private string State()
        {
            var groups = new List<string>();
            foreach (var entry in _view.Groups!)
            {
                var group = (CollectionViewGroup)entry;
                groups.Add($"{group.Name}:{Names(group.Items)}");
            }

            return $"V[{Names(_view)}] G[{string.Join(";", groups)}] C[{_view.CurrentItem}@{_view.CurrentPosition}]";
        }
    }

    /// <summary>A stable source identity supporting live sorting subscriptions.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="group">The group name.</param>
    private sealed class Row(string id, string group) : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { }
            remove { }
        }

        /// <summary>Gets the stable identifier.</summary>
        public string Id { get; } = id;

        /// <summary>Gets the constant sort key.</summary>
        public int Key => 0;

        /// <summary>Gets the group name.</summary>
        public string Group { get; } = group;

        /// <inheritdoc />
        public override string ToString() => Id;
    }
}
