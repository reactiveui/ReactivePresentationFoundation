// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>
/// Turns the stream offsets that deferred content records store into references to the records they point at, so that the
/// offsets can be recomputed when records change size or order.
/// </summary>
internal static class BamlAnchorResolver
{
    /// <summary>Resolves the content size of every deferrable content block and the value position of every dictionary key.</summary>
    /// <param name="records">The records in stream order.</param>
    /// <param name="offsets">The start offset of every record followed by the length of the stream.</param>
    internal static void Resolve(List<BamlRecord> records, List<long> offsets)
    {
        for (var index = 0; index < records.Count; index++)
        {
            if (records[index].Type == BamlRecordType.DeferableContentStart && index + 1 < records.Count)
            {
                ResolveBlock(records, offsets, index);
            }
        }
    }

    /// <summary>
    /// Moves every anchor that points at a map table record to the next record that is not a map table record, for records
    /// whose map table records are written ahead of all other records.
    /// </summary>
    /// <param name="records">The records in stream order.</param>
    internal static void SkipTableRecords(List<BamlRecord> records)
    {
        Dictionary<BamlRecord, int> indexes = [with(capacity: records.Count, comparer: ReferenceEqualityComparer.Instance)];
        for (var index = 0; index < records.Count; index++)
        {
            indexes[records[index]] = index;
        }

        foreach (var record in records)
        {
            if (record.Anchor is null || record.AnchorBase is null)
            {
                continue;
            }

            record.Anchor = NextNonTable(records, indexes, record.Anchor);
            if (record.Type != BamlRecordType.DeferableContentStart)
            {
                record.AnchorBase = NextNonTable(records, indexes, record.AnchorBase);
            }
        }
    }

    /// <summary>Skips a record together with the records nested inside it.</summary>
    /// <param name="records">The records.</param>
    /// <param name="index">The index of the record.</param>
    /// <returns>The index of the record after the skipped records.</returns>
    internal static int SkipNested(List<BamlRecord> records, int index)
    {
        var depth = 0;
        var position = index;
        while (position < records.Count)
        {
            var type = records[position].Type;
            position++;
            depth += NestingChange(type);
            if (depth <= 0)
            {
                break;
            }
        }

        return position;
    }

    /// <summary>Gets how a record changes the depth of nesting.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>One for a record that opens a scope, minus one for a record that closes one, otherwise zero.</returns>
    internal static int NestingChange(BamlRecordType type)
    {
        if (IsOpening(type))
        {
            return 1;
        }

        return IsClosing(type) ? -1 : 0;
    }

    /// <summary>Determines whether a record type is a dictionary key.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record is a key.</returns>
    internal static bool IsKey(BamlRecordType type) =>
        type is BamlRecordType.DefAttributeKeyString or BamlRecordType.DefAttributeKeyType or BamlRecordType.KeyElementStart;

    /// <summary>Finds the first record at or after a record that is not a map table record.</summary>
    /// <param name="records">The records.</param>
    /// <param name="indexes">The index of every record.</param>
    /// <param name="record">The record to start from.</param>
    /// <returns>The record.</returns>
    private static BamlRecord NextNonTable(List<BamlRecord> records, Dictionary<BamlRecord, int> indexes, BamlRecord record)
    {
        if (!indexes.TryGetValue(record, out var index))
        {
            return record;
        }

        while (index < records.Count - 1 && BamlRecordLayout.IsTable(records[index].Type))
        {
            index++;
        }

        return records[index];
    }

    /// <summary>Resolves the size of a block and the keys that precede its values.</summary>
    /// <param name="records">The records.</param>
    /// <param name="offsets">The record offsets.</param>
    /// <param name="start">The index of the DeferableContentStart record.</param>
    private static void ResolveBlock(List<BamlRecord> records, List<long> offsets, int start)
    {
        var block = records[start];
        var first = start + 1;
        var end = IndexAt(offsets, records.Count, offsets[first] + block.Numbers[0]);
        if (end >= 0)
        {
            block.AnchorBase = block;
            block.Anchor = records[end];
        }

        ResolveKeys(records, offsets, first);
    }

    /// <summary>Resolves the value positions of the keys that start at an index.</summary>
    /// <param name="records">The records.</param>
    /// <param name="offsets">The record offsets.</param>
    /// <param name="first">The index of the first record after the block start.</param>
    private static void ResolveKeys(List<BamlRecord> records, List<long> offsets, int first)
    {
        List<int> keys = [];
        var index = first;
        var keysEnd = first;
        while (index < records.Count)
        {
            var type = records[index].Type;
            if (IsKey(type))
            {
                keys.Add(index);
                index = SkipNested(records, index);
                keysEnd = index;
            }
            else if (type is BamlRecordType.StaticResourceStart or BamlRecordType.OptimizedStaticResource)
            {
                index = SkipNested(records, index);
                keysEnd = index;
            }
            else if (BamlRecordLayout.IsTable(type))
            {
                index++;
            }
            else
            {
                break;
            }
        }

        if (keys.Count == 0 || keysEnd >= records.Count)
        {
            return;
        }

        AssignKeyAnchors(records, offsets, keys, keysEnd);
    }

    /// <summary>Points each key at its value, or leaves every key of the block unanchored when one does not resolve.</summary>
    /// <param name="records">The records.</param>
    /// <param name="offsets">The record offsets.</param>
    /// <param name="keys">The indexes of the key records.</param>
    /// <param name="keysEnd">The index of the record that the value positions are measured from.</param>
    private static void AssignKeyAnchors(List<BamlRecord> records, List<long> offsets, List<int> keys, int keysEnd)
    {
        var anchors = new BamlRecord[keys.Count];
        var lowest = long.MaxValue;
        for (var index = 0; index < keys.Count; index++)
        {
            var key = records[keys[index]];
            var position = key.Numbers[BamlRecordLayout.PositionIndex(key.Type)];
            lowest = Math.Min(lowest, position);
            var target = IndexAt(offsets, records.Count, offsets[keysEnd] + position);
            if (target < 0)
            {
                return;
            }

            anchors[index] = records[target];
        }

        if (lowest != 0)
        {
            return;
        }

        for (var index = 0; index < keys.Count; index++)
        {
            records[keys[index]].AnchorBase = records[keysEnd];
            records[keys[index]].Anchor = anchors[index];
        }
    }

    /// <summary>Finds the record that starts at an offset.</summary>
    /// <param name="offsets">The record offsets followed by the stream length.</param>
    /// <param name="count">The number of records.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The index of the record, or -1 when no record starts there.</returns>
    private static int IndexAt(List<long> offsets, int count, long offset)
    {
        var index = offsets.BinarySearch(offset);
        return index >= 0 && index < count ? index : -1;
    }

    /// <summary>Determines whether a record type opens a nested scope.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record opens a scope.</returns>
    private static bool IsOpening(BamlRecordType type) =>
        type is BamlRecordType.ElementStart or BamlRecordType.StaticResourceStart or BamlRecordType.KeyElementStart
            or BamlRecordType.NamedElementStart or BamlRecordType.ConstructorParametersStart or BamlRecordType.PropertyComplexStart
            or BamlRecordType.PropertyArrayStart or BamlRecordType.PropertyIListStart or BamlRecordType.PropertyIDictionaryStart;

    /// <summary>Determines whether a record type closes a nested scope.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record closes a scope.</returns>
    private static bool IsClosing(BamlRecordType type) =>
        type is BamlRecordType.ElementEnd or BamlRecordType.StaticResourceEnd or BamlRecordType.KeyElementEnd
            or BamlRecordType.ConstructorParametersEnd or BamlRecordType.PropertyComplexEnd or BamlRecordType.PropertyArrayEnd
            or BamlRecordType.PropertyIListEnd or BamlRecordType.PropertyIDictionaryEnd;
}
