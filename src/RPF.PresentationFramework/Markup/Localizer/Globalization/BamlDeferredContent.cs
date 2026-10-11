// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlRecordWriter.cs
// (WriteDeferableContent and WritePropertyWithExtension).
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Follows the deferred content that the writer writes, and lays it out as WPF's BAML writer does when the records of a value were changed:
/// the map table records come before the keys, each key is followed by the static resources of its value, and a value refers to its resources
/// by their number in the order in which the value uses them.
/// </summary>
internal sealed class BamlDeferredContent
{
    /// <summary>The records that the writer has written, which this class lays out.</summary>
    private readonly List<BamlRecord> _records;

    /// <summary>The deferred contents that are open, the innermost last.</summary>
    private readonly List<Scope> _scopes = [];

    /// <summary>The records that stand for a static resource of a value, by the inline record.</summary>
    private readonly Dictionary<BamlRecord, Hoisted> _hoisted = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>The number of records that were followed.</summary>
    private int _scanned;

    /// <summary>The number of records that are open.</summary>
    private int _depth;

    /// <summary>Initializes a new instance of the <see cref="BamlDeferredContent"/> class.</summary>
    /// <param name="records">The records of the writer, which receives the changes of the layout.</param>
    internal BamlDeferredContent(List<BamlRecord> records) => _records = records;

    /// <summary>Gets a value indicating whether the records written so far end inside a value of a deferred content.</summary>
    internal bool InValue => _scopes.Count > 0 && _scopes[^1].ValueIndex >= 0 && _depth > _scopes[^1].Depth;

    /// <summary>Follows the records that were written since the last call, and lays out a deferred content that the last record closed.</summary>
    internal void Advance()
    {
        while (_scanned < _records.Count)
        {
            var index = _scanned;
            var type = _records[index].Type;
            _scanned++;
            if (type == BamlRecordType.DeferableContentStart)
            {
                _scopes.Add(new(index, _depth));
            }
            else if (_scopes.Count > 0 && _scopes[^1].Depth == _depth)
            {
                _scopes[^1].Observe(type);
            }

            _depth += BamlAnchorResolver.NestingChange(type);
            if (_scopes.Count > 0 && _depth < _scopes[^1].Depth)
            {
                Close(index);
            }
        }
    }

    /// <summary>Notes that the value that is open lost a reference to a static resource, so that its list of resources is written again.</summary>
    internal void MarkChanged()
    {
        if (InValue)
        {
            _scopes[^1].Changed[_scopes[^1].ValueIndex] = true;
        }
    }

    /// <summary>Replaces a property of the value that is open with a reference to a static resource of the key of the value.</summary>
    /// <param name="inline">The record that the value holds, whose number is set when the content is laid out.</param>
    /// <param name="resource">The record of the resource, which is written after the key of the value.</param>
    /// <param name="fallback">The record that the property is when the content cannot be laid out.</param>
    internal void AddResource(BamlRecord inline, BamlRecord resource, BamlRecord fallback)
    {
        _hoisted[inline] = new(resource, fallback);
        MarkChanged();
    }

    /// <summary>Lays out the content that a record closed, when a value of it changed its static resources.</summary>
    /// <param name="end">The index of the record that closed the node that holds the content.</param>
    private void Close(int end)
    {
        var scope = _scopes[^1];
        _scopes.RemoveAt(_scopes.Count - 1);
        if (!scope.HasChanges() || end != _records.Count - 1)
        {
            return;
        }

        var layout = Layout.Read(_records, scope.Start + 1, end);
        layout.Apply(scope.Changed, _hoisted);
        _records.RemoveRange(scope.Start + 1, end - scope.Start - 1);
        _records.InsertRange(scope.Start + 1, layout.ToRecords());
        _scanned = _records.Count;
    }

    /// <summary>A resource that a value of a deferred content uses.</summary>
    /// <param name="Resource">The record of the resource.</param>
    /// <param name="Fallback">The record that replaces the reference when the content cannot be laid out.</param>
    private readonly record struct Hoisted(BamlRecord Resource, BamlRecord Fallback);

    /// <summary>A deferred content that is open.</summary>
    private sealed class Scope
    {
        /// <summary>Initializes a new instance of the <see cref="Scope"/> class.</summary>
        /// <param name="start">The index of the DeferableContentStart record.</param>
        /// <param name="depth">The number of open nodes that hold the content.</param>
        internal Scope(int start, int depth)
        {
            Start = start;
            Depth = depth;
        }

        /// <summary>Gets the index of the DeferableContentStart record.</summary>
        internal int Start { get; }

        /// <summary>Gets the number of open nodes that hold the content.</summary>
        internal int Depth { get; }

        /// <summary>Gets the number of the value that is open, or -1 before the first value.</summary>
        internal int ValueIndex { get; private set; } = -1;

        /// <summary>Gets whether each value changed its static resources.</summary>
        internal List<bool> Changed { get; } = [];

        /// <summary>Notes a record that is a direct child of the node that holds the content.</summary>
        /// <param name="type">The type of the record.</param>
        internal void Observe(BamlRecordType type)
        {
            if (type is BamlRecordType.ElementStart or BamlRecordType.NamedElementStart)
            {
                ValueIndex++;
                Changed.Add(false);
            }
        }

        /// <summary>Determines whether a value changed its static resources.</summary>
        /// <returns>Whether any value did.</returns>
        internal bool HasChanges() => Changed.Contains(true);
    }

    /// <summary>The records of a deferred content, split into the map table records, the keys with their resources, and the values.</summary>
    private sealed class Layout
    {
        /// <summary>The map table records, which come first.</summary>
        private readonly List<BamlRecord> _tables = [];

        /// <summary>The records before the first key.</summary>
        private readonly List<BamlRecord> _leading = [];

        /// <summary>The keys.</summary>
        private readonly List<Key> _keys = [];

        /// <summary>The records of the values.</summary>
        private readonly List<BamlRecord> _values = [];

        /// <summary>The index in <see cref="_values"/> of the first record of each value.</summary>
        private readonly List<int> _starts = [];

        /// <summary>Splits the records of a deferred content.</summary>
        /// <param name="records">The records.</param>
        /// <param name="first">The index of the first record after the DeferableContentStart record.</param>
        /// <param name="end">The index of the record that ends the node that holds the content.</param>
        /// <returns>The layout.</returns>
        internal static Layout Read(List<BamlRecord> records, int first, int end)
        {
            Layout layout = new();
            var index = layout.ReadKeys(records, first, end);
            layout.ReadValues(records, index, end);
            return layout;
        }

        /// <summary>Gives each value the resources that it uses, in the order in which it uses them, and the numbers to refer to them.</summary>
        /// <param name="changed">Whether each value changed its static resources.</param>
        /// <param name="hoisted">The resources that values added.</param>
        internal void Apply(List<bool> changed, Dictionary<BamlRecord, Hoisted> hoisted)
        {
            var matches = _keys.Count == _starts.Count;
            for (var value = 0; value < _starts.Count; value++)
            {
                var stop = value + 1 < _starts.Count ? _starts[value + 1] : _values.Count;
                if (matches && value < changed.Count && changed[value])
                {
                    ApplyValue(_keys[value], _starts[value], stop, hoisted);
                }
                else
                {
                    Restore(_starts[value], stop, hoisted);
                }
            }
        }

        /// <summary>Gets the records in the order of the stream.</summary>
        /// <returns>The map table records, the keys with their resources, and the values.</returns>
        internal List<BamlRecord> ToRecords()
        {
            List<BamlRecord> records = [.. _tables, .. _leading];
            for (var index = 0; index < _keys.Count; index++)
            {
                _keys[index].AddTo(records);
            }

            records.AddRange(_values);
            return records;
        }

        /// <summary>Gives a reference to a resource the number that the resource has in the new list.</summary>
        /// <param name="record">The reference.</param>
        /// <param name="old">The resources of the key before the change.</param>
        /// <param name="groups">The resources of the key after the change, which receives the resource when it is first used.</param>
        /// <param name="numbers">The new number of each old number that was used.</param>
        /// <returns>The reference, which is a copy when its number changed.</returns>
        private static BamlRecord Renumber(BamlRecord record, List<List<BamlRecord>> old, List<List<BamlRecord>> groups, Dictionary<long, int> numbers)
        {
            var field = record.Type == BamlRecordType.StaticResourceId ? 0 : 1;
            var oldNumber = record.Numbers[field];
            if (!numbers.TryGetValue(oldNumber, out var number))
            {
                if (oldNumber < 0 || oldNumber >= old.Count)
                {
                    return record;
                }

                number = groups.Count;
                numbers[oldNumber] = number;
                groups.Add(old[(int)oldNumber]);
            }

            if (number == oldNumber)
            {
                return record;
            }

            var copy = record.Copy();
            copy.Numbers[field] = number;
            return copy;
        }

        /// <summary>Reads the keys and the resources that follow each key.</summary>
        /// <param name="records">The records.</param>
        /// <param name="first">The index of the first record.</param>
        /// <param name="end">The index at which the records end.</param>
        /// <returns>The index of the first record of the values.</returns>
        private int ReadKeys(List<BamlRecord> records, int first, int end)
        {
            var index = first;
            while (index < end)
            {
                var record = records[index];
                var type = record.Type;
                if (type is BamlRecordType.ElementStart or BamlRecordType.NamedElementStart)
                {
                    break;
                }

                var next = BamlAnchorResolver.SkipNested(records, index);
                if (BamlRecordLayout.IsTable(type))
                {
                    _tables.Add(record);
                }
                else if (BamlAnchorResolver.IsKey(type))
                {
                    _keys.Add(new(records.GetRange(index, next - index)));
                }
                else if (_keys.Count > 0 && type is BamlRecordType.OptimizedStaticResource or BamlRecordType.StaticResourceStart)
                {
                    _keys[^1].Groups.Add(records.GetRange(index, next - index));
                }
                else
                {
                    (_keys.Count > 0 ? _keys[^1].Rest : _leading).Add(record);
                    next = index + 1;
                }

                index = next;
            }

            return index;
        }

        /// <summary>Reads the values, which come after the keys.</summary>
        /// <param name="records">The records.</param>
        /// <param name="first">The index of the first record of the values.</param>
        /// <param name="end">The index at which the records end.</param>
        private void ReadValues(List<BamlRecord> records, int first, int end)
        {
            var depth = 0;
            for (var index = first; index < end; index++)
            {
                var record = records[index];
                if (BamlRecordLayout.IsTable(record.Type))
                {
                    _tables.Add(record);
                    continue;
                }

                if (depth == 0 && record.Type is BamlRecordType.ElementStart or BamlRecordType.NamedElementStart)
                {
                    _starts.Add(_values.Count);
                }

                _values.Add(record);
                depth += BamlAnchorResolver.NestingChange(record.Type);
            }
        }

        /// <summary>Replaces the references of a value that was not laid out with the records that they were written as.</summary>
        /// <param name="start">The index of the first record.</param>
        /// <param name="stop">The index after the last record.</param>
        /// <param name="hoisted">The resources that values added.</param>
        private void Restore(int start, int stop, Dictionary<BamlRecord, Hoisted> hoisted)
        {
            for (var index = start; index < stop; index++)
            {
                if (hoisted.TryGetValue(_values[index], out var resource))
                {
                    _values[index] = resource.Fallback;
                }
            }
        }

        /// <summary>Builds the list of resources of the key of a value in the order in which the value uses them.</summary>
        /// <param name="key">The key of the value.</param>
        /// <param name="start">The index of the first record of the value.</param>
        /// <param name="stop">The index after the last record of the value.</param>
        /// <param name="hoisted">The resources that values added.</param>
        private void ApplyValue(Key key, int start, int stop, Dictionary<BamlRecord, Hoisted> hoisted)
        {
            List<List<BamlRecord>> groups = [];
            Dictionary<long, int> numbers = [];
            for (var index = start; index < stop; index++)
            {
                var record = _values[index];
                if (hoisted.TryGetValue(record, out var added))
                {
                    record.Numbers[1] = groups.Count;
                    groups.Add([added.Resource]);
                }
                else if (record.Type is BamlRecordType.PropertyWithStaticResourceId or BamlRecordType.StaticResourceId)
                {
                    _values[index] = Renumber(record, key.Groups, groups, numbers);
                }
            }

            key.Groups = groups;
        }
    }

    /// <summary>A key of a deferred content with the resources of its value.</summary>
    private sealed class Key
    {
        /// <summary>Initializes a new instance of the <see cref="Key"/> class.</summary>
        /// <param name="records">The records of the key.</param>
        internal Key(List<BamlRecord> records) => Records = records;

        /// <summary>Gets the records of the key.</summary>
        internal List<BamlRecord> Records { get; }

        /// <summary>Gets or sets the resources of the value of the key, each as the records of one resource.</summary>
        internal List<List<BamlRecord>> Groups { get; set; } = [];

        /// <summary>Gets the other records that follow the key.</summary>
        internal List<BamlRecord> Rest { get; } = [];

        /// <summary>Adds the records of the key, its resources and the other records to a list.</summary>
        /// <param name="records">The list.</param>
        internal void AddTo(List<BamlRecord> records)
        {
            records.AddRange(Records);
            for (var index = 0; index < Groups.Count; index++)
            {
                records.AddRange(Groups[index]);
            }

            records.AddRange(Rest);
        }
    }
}

#nullable restore annotations
