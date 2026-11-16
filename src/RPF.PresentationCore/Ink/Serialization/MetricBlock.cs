// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MetricEntry.cs.
using System.Windows.Input;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Holds the metric entries that describe the properties of the points of strokes.</summary>
internal sealed class MetricBlock
{
    /// <summary>Stores the entries, in the order they were added.</summary>
    private readonly List<MetricEntry> _entries = [];

    /// <summary>Stores the number of bytes that the entries take when they are written, without the size of the block.</summary>
    private uint _size;

    /// <summary>Gets the entries of the block, in the order they were added.</summary>
    internal List<MetricEntry> Entries => _entries;

    /// <summary>Gets the number of entries of the block.</summary>
    internal int MetricEntryCount => _entries.Count;

    /// <summary>Gets the number of bytes that the block takes when it is written, including its size.</summary>
    internal uint Size => _size + SerializationHelper.VarSize(_size);

    /// <summary>Adds an entry that was read from a stream.</summary>
    /// <param name="newEntry">The entry to add.</param>
    internal void AddMetricEntry(MetricEntry newEntry)
    {
        ArgumentNullException.ThrowIfNull(newEntry);
        _entries.Add(newEntry);
        _size += newEntry.Size + SerializationHelper.VarSize(newEntry.Size) + SerializationHelper.VarSize(newEntry.Tag);
    }

    /// <summary>Adds the entry of a stylus point property, unless it holds the default metrics.</summary>
    /// <param name="property">The metrics of the property.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <returns>When the metrics of the property are written.</returns>
    internal MetricEntryType AddMetricEntry(StylusPointPropertyInfo property, uint tag)
    {
        var entry = new MetricEntry();
        var type = entry.CreateMetricEntry(property, tag);
        if (entry.Size == 0)
        {
            return type;
        }

        AddMetricEntry(entry);
        return type;
    }

    /// <summary>Writes the block.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal uint Pack(Stream strm)
    {
        var written = SerializationHelper.Encode(strm, _size);
        foreach (var entry in _entries)
        {
            written += SerializationHelper.Encode(strm, entry.Tag);
            written += SerializationHelper.Encode(strm, entry.Size);
            strm.Write(entry.Data, 0, (int)entry.Size);
            written += entry.Size;
        }

        return written;
    }

    /// <summary>Tells whether one of this block and another block holds all the entries of the other.</summary>
    /// <param name="metricColl">The block to compare with.</param>
    /// <param name="setType">Receives whether the other block holds more entries than this one.</param>
    /// <returns>Whether the blocks hold the same entries or one of them holds all entries of the other.</returns>
    internal bool CompareMetricBlock(MetricBlock metricColl, out SetType setType)
    {
        setType = SetType.SubSet;
        if (metricColl is null)
        {
            return false;
        }

        if (_entries.Count == 0)
        {
            return metricColl._entries.Count == 0;
        }

        if (metricColl._entries.Count == 0)
        {
            return false;
        }

        var outside = metricColl._entries;
        var inside = _entries;
        if (metricColl._entries.Count > _entries.Count)
        {
            outside = _entries;
            inside = metricColl._entries;
            setType = SetType.SuperSet;
        }

        foreach (var entry in outside)
        {
            if (!Contains(inside, entry))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reports whether a list holds an entry equal to another entry.</summary>
    /// <param name="entries">The list to search.</param>
    /// <param name="wanted">The entry to find.</param>
    /// <returns>Whether an equal entry is in the list.</returns>
    private static bool Contains(List<MetricEntry> entries, MetricEntry wanted)
    {
        foreach (var entry in entries)
        {
            if (wanted.Compare(entry))
            {
                return true;
            }
        }

        return false;
    }
}

#nullable restore annotations
