// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Reads and writes bounded RTF flow fragments.</summary>
internal static partial class RichRtfCodec
{
    /// <summary>The numbering format code of arabic numbers.</summary>
    private const int NumberFormatArabic = 0;

    /// <summary>The numbering format code of upper case roman numerals.</summary>
    private const int NumberFormatUpperRoman = 1;

    /// <summary>The numbering format code of lower case roman numerals.</summary>
    private const int NumberFormatLowerRoman = 2;

    /// <summary>The numbering format code of upper case letters.</summary>
    private const int NumberFormatUpperLetter = 3;

    /// <summary>The numbering format code of lower case letters.</summary>
    private const int NumberFormatLowerLetter = 4;

    /// <summary>The numbering format code of bullets.</summary>
    private const int NumberFormatBullet = 23;

    /// <summary>The numbering format code of lists without a marker.</summary>
    private const int NumberFormatNone = 255;

    /// <summary>The code point of the disc bullet, which RTF writes in the text of a bullet level.</summary>
    private const int BulletDisc = 8226;

    /// <summary>The code point of the circle bullet.</summary>
    private const int BulletCircle = 9702;

    /// <summary>The code point of the square bullet.</summary>
    private const int BulletSquare = 9642;

    /// <summary>The code point of the box bullet.</summary>
    private const int BulletBox = 9633;

    /// <summary>Maps a bullet character of a level text to the marker style.</summary>
    /// <param name="bullet">The code point of the bullet, or zero when the level has none.</param>
    /// <returns>The marker style, which is the disc for a character that no marker style has.</returns>
    private static TextMarkerStyle BulletMarkerOf(int bullet) => bullet switch
    {
        BulletCircle => TextMarkerStyle.Circle,
        BulletSquare => TextMarkerStyle.Square,
        BulletBox => TextMarkerStyle.Box,
        _ => TextMarkerStyle.Disc,
    };

    /// <summary>Maps a bullet marker style to the code point that the level text of RTF holds.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>The code point.</returns>
    private static int BulletCodeOf(TextMarkerStyle style) => style switch
    {
        TextMarkerStyle.Circle => BulletCircle,
        TextMarkerStyle.Square => BulletSquare,
        TextMarkerStyle.Box => BulletBox,
        _ => BulletDisc,
    };

    /// <summary>Maps a list numbering format code to the marker style WPF uses.</summary>
    /// <param name="format">The <c>\levelnfc</c> value.</param>
    /// <returns>The marker style.</returns>
    private static TextMarkerStyle MarkerOf(int format) => format switch
    {
        NumberFormatUpperRoman => TextMarkerStyle.UpperRoman,
        NumberFormatLowerRoman => TextMarkerStyle.LowerRoman,
        NumberFormatUpperLetter => TextMarkerStyle.UpperLatin,
        NumberFormatLowerLetter => TextMarkerStyle.LowerLatin,
        NumberFormatBullet => TextMarkerStyle.Disc,
        NumberFormatNone => TextMarkerStyle.None,
        _ => TextMarkerStyle.Decimal,
    };

    /// <summary>Converts transient reader state into list structure.</summary>
    private sealed partial class Reader
    {
        /// <summary>The deepest list nesting level that is read.</summary>
        private const int MaximumListLevel = 8;

        /// <summary>The key offset that separates old-style numbering from list override identifiers.</summary>
        private const int OldStyleKeyBase = -2;

        /// <summary>Maps list identifiers to their level definitions.</summary>
        private readonly Dictionary<int, ListDef> _listDefs = [];

        /// <summary>Maps list override identifiers to the list and start overrides.</summary>
        private readonly Dictionary<int, ListOverrideDef> _overrides = [];

        /// <summary>The lists in progress; index zero is the outermost list.</summary>
        private readonly List<ListFrame> _lists = [];

        /// <summary>The block collection the lists in progress belong to.</summary>
        private BlockCollection? _listBlocks;

        /// <summary>Applies the controls that attach a paragraph to a list.</summary>
        /// <param name="control">The parsed control word.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether this control was handled.</returns>
        private static bool ApplyListControl(Control control, State state)
        {
            if (control.Name == "ls")
            {
                state.ListOverride = control.Value ?? -1;
                return true;
            }

            if (control.Name != "ilvl")
            {
                return false;
            }

            state.ListLevel = Math.Clamp(control.Value ?? 0, 0, MaximumListLevel);
            return true;
        }

        /// <summary>Reads the old-style paragraph numbering destination into the paragraph state.</summary>
        /// <param name="group">The <c>\pn</c> destination.</param>
        /// <param name="state">The formatting of the paragraph.</param>
        private static void ReadOldNumbering(Group group, State state)
        {
            TextMarkerStyle? marker = null;
            foreach (var item in group.Items)
            {
                if (item is not Control control)
                {
                    continue;
                }

                if (control.Name == "pnstart")
                {
                    state.OldStart = control.Value ?? 1;
                }
                else if (control.Name == "pnlvl" && control.Value is >= 1 and <= MaximumListLevel + 1)
                {
                    state.ListLevel = control.Value.Value - 1;
                }
                else
                {
                    marker = OldMarkerOf(control.Name) ?? marker;
                }
            }

            state.OldMarker = marker ?? TextMarkerStyle.Decimal;
        }

        /// <summary>Maps an old-style numbering control word to a marker style.</summary>
        /// <param name="name">The control word.</param>
        /// <returns>The marker style, or null when the control word does not select one.</returns>
        private static TextMarkerStyle? OldMarkerOf(string name) => name switch
        {
            "pnlvlblt" => TextMarkerStyle.Disc,
            "pnucltr" => TextMarkerStyle.UpperLatin,
            "pnlcltr" => TextMarkerStyle.LowerLatin,
            "pnucrm" => TextMarkerStyle.UpperRoman,
            "pnlcrm" => TextMarkerStyle.LowerRoman,
            "pndec" or "pnord" or "pncard" or "pnordt" or "pnlvlbody" => TextMarkerStyle.Decimal,
            _ => null,
        };

        /// <summary>Reads the bullet character code of a list level.</summary>
        /// <param name="group">The <c>\listlevel</c> group.</param>
        /// <returns>The code, or 0 when the level text has none.</returns>
        private static int BulletOf(Group group) =>
            FindGroup(group, "leveltext") is { } levelText ? FindControl(levelText, "u")?.Value ?? 0 : 0;

        /// <summary>Reads a level of a list definition.</summary>
        /// <param name="group">The <c>\listlevel</c> group.</param>
        /// <returns>The level.</returns>
        private static ListLevelDef ReadListLevel(Group group)
        {
            var level = new ListLevelDef();
            var modern = false;
            level.Bullet = BulletOf(group);

            foreach (var item in group.Items)
            {
                if (item is not Control control)
                {
                    continue;
                }

                if (control.Name == "levelnfcn" && control.Value is { } modernFormat)
                {
                    level.Format = modernFormat;
                    modern = true;
                }
                else if (control.Name == "levelnfc" && control.Value is { } format && !modern)
                {
                    level.Format = format;
                }
                else if (control.Name == "levelstartat" && control.Value is { } start)
                {
                    level.Start = start;
                }
            }

            return level;
        }

        /// <summary>Reads one list of the list table.</summary>
        /// <param name="group">The <c>\list</c> group.</param>
        /// <returns>The list identifier and definition.</returns>
        private static (int Id, ListDef Definition) ReadListDefinition(Group group)
        {
            var definition = new ListDef();
            var id = 0;
            foreach (var item in group.Items)
            {
                if (item is Control { Name: "listid", Value: { } value })
                {
                    id = value;
                }
                else if (item is Group child && Destination(child) == "listlevel")
                {
                    definition.Levels.Add(ReadListLevel(child));
                }
            }

            return (id, definition);
        }

        /// <summary>Reads one list override.</summary>
        /// <param name="group">The <c>\listoverride</c> group.</param>
        /// <returns>The override identifier and definition.</returns>
        private static (int Id, ListOverrideDef Definition) ReadListOverride(Group group)
        {
            var definition = new ListOverrideDef();
            var id = 0;
            var index = 0;
            foreach (var item in group.Items)
            {
                if (item is Control { Name: "listid", Value: { } listId })
                {
                    definition.ListId = listId;
                }
                else if (item is Control { Name: "ls", Value: { } value })
                {
                    id = value;
                }
                else if (item is Group child && Destination(child) == "lfolevel")
                {
                    if (FindControl(child, "levelstartat")?.Value is { } start)
                    {
                        definition.Starts[index] = start;
                    }

                    index++;
                }
            }

            return (id, definition);
        }

        /// <summary>Gets the current item of a list frame, creating an empty one for a skipped level.</summary>
        /// <param name="frame">The list frame.</param>
        /// <returns>The item that receives a nested list.</returns>
        private static ListItem EnsureItem(ListFrame frame)
        {
            if (frame.Item is { } existing)
            {
                return existing;
            }

            var item = new ListItem();
            frame.List.ListItems.Add(item);
            frame.Item = item;
            return item;
        }

        /// <summary>Reads the list-related destinations.</summary>
        /// <param name="group">The destination group.</param>
        /// <param name="destination">The destination name.</param>
        /// <returns>Whether the destination was handled.</returns>
        private bool ReadListDestination(Group group, string destination)
        {
            if (destination is "listtext" or "pntext" or "pn" or "pnseclvl")
            {
                return true;
            }

            if (destination == "listtable")
            {
                ReadListTable(group);
                return true;
            }

            if (destination != "listoverridetable")
            {
                return false;
            }

            ReadOverrideTable(group);
            return true;
        }

        /// <summary>Reads the list definitions of the list table.</summary>
        /// <param name="group">The <c>\listtable</c> destination.</param>
        private void ReadListTable(Group group)
        {
            foreach (var item in group.Items)
            {
                if (item is Group child && Destination(child) == "list")
                {
                    var (id, definition) = ReadListDefinition(child);
                    _listDefs[id] = definition;
                }
            }
        }

        /// <summary>Reads the list overrides of the override table.</summary>
        /// <param name="group">The <c>\listoverridetable</c> destination.</param>
        private void ReadOverrideTable(Group group)
        {
            foreach (var item in group.Items)
            {
                if (item is Group child && Destination(child) == "listoverride")
                {
                    var (id, definition) = ReadListOverride(child);
                    _overrides[id] = definition;
                }
            }
        }

        /// <summary>Places a paragraph in a list item when the paragraph state selects a list.</summary>
        /// <param name="blocks">The block collection that receives the paragraph or its list.</param>
        /// <param name="paragraph">The paragraph.</param>
        /// <param name="state">The current group formatting.</param>
        /// <returns>Whether the paragraph was placed.</returns>
        private bool TryPlaceInList(BlockCollection blocks, Paragraph paragraph, State state)
        {
            if (!TryResolveList(state, out var key, out var definition))
            {
                return false;
            }

            if (!ReferenceEquals(_listBlocks, blocks) || (_lists.Count > 0 && _lists[0].Key != key))
            {
                _lists.Clear();
            }

            _listBlocks = blocks;
            var level = Math.Min(state.ListLevel, MaximumListLevel);
            while (_lists.Count > level + 1)
            {
                _lists.RemoveAt(_lists.Count - 1);
            }

            while (_lists.Count < level + 1)
            {
                var list = CreateList(state, key, definition, _lists.Count);
                if (_lists.Count == 0)
                {
                    blocks.Add(list);
                }
                else
                {
                    EnsureItem(_lists[^1]).Blocks.Add(list);
                }

                _lists.Add(new(key, list));
            }

            var frame = _lists[level];
            var item = new ListItem();
            item.Blocks.Add(paragraph);
            frame.List.ListItems.Add(item);
            frame.Item = item;
            return true;
        }

        /// <summary>Finds the list a paragraph belongs to.</summary>
        /// <param name="state">The paragraph formatting.</param>
        /// <param name="key">Receives the key that identifies the list.</param>
        /// <param name="definition">Receives the list definition, or null for old-style numbering.</param>
        /// <returns>Whether the paragraph is in a list.</returns>
        private bool TryResolveList(State state, out int key, out ListDef? definition)
        {
            definition = null;
            key = 0;
            if (state.OldMarker is { } marker)
            {
                key = OldStyleKeyBase - (int)marker;
                return true;
            }

            if (state.ListOverride < 0 || !_overrides.TryGetValue(state.ListOverride, out var listOverride) || !_listDefs.TryGetValue(listOverride.ListId, out definition))
            {
                return false;
            }

            key = state.ListOverride;
            return true;
        }

        /// <summary>Creates the list of one nesting level.</summary>
        /// <param name="state">The paragraph formatting.</param>
        /// <param name="key">The list key.</param>
        /// <param name="definition">The list definition, or null for old-style numbering.</param>
        /// <param name="depth">The nesting level.</param>
        /// <returns>The list.</returns>
        private List CreateList(State state, int key, ListDef? definition, int depth)
        {
            var list = new List();
            if (definition is null)
            {
                list.MarkerStyle = state.OldMarker ?? TextMarkerStyle.Decimal;
                if (state.OldStart != 1)
                {
                    list.StartIndex = state.OldStart;
                }

                return list;
            }

            var level = definition.Levels.Count == 0 ? new ListLevelDef() : definition.Levels[Math.Min(depth, definition.Levels.Count - 1)];
            list.MarkerStyle = level.Format == NumberFormatBullet ? BulletMarkerOf(level.Bullet) : MarkerOf(level.Format);
            var start = _overrides.TryGetValue(key, out var listOverride) && listOverride.Starts.TryGetValue(depth, out var overridden) ? overridden : level.Start;
            if (start != 1)
            {
                list.StartIndex = start;
            }

            return list;
        }

        /// <summary>Stores one level of a list definition.</summary>
        private sealed class ListLevelDef
        {
            /// <summary>Gets or sets the numbering format code.</summary>
            internal int Format { get; set; }

            /// <summary>Gets or sets the first number.</summary>
            internal int Start { get; set; } = 1;

            /// <summary>Gets or sets the code point of the bullet in the level text, or zero when the level text has none.</summary>
            internal int Bullet { get; set; }
        }

        /// <summary>Stores a list definition.</summary>
        private sealed class ListDef
        {
            /// <summary>Gets the levels in order.</summary>
            internal List<ListLevelDef> Levels { get; } = [];
        }

        /// <summary>Stores a list override.</summary>
        private sealed class ListOverrideDef
        {
            /// <summary>Gets or sets the identifier of the overridden list.</summary>
            internal int ListId { get; set; }

            /// <summary>Gets the first numbers that override the list levels.</summary>
            internal Dictionary<int, int> Starts { get; } = [];
        }

        /// <summary>Stores a list while its items are read.</summary>
        private sealed class ListFrame
        {
            /// <summary>Initializes a new instance of the <see cref="ListFrame"/> class.</summary>
            /// <param name="key">The list key.</param>
            /// <param name="list">The list.</param>
            internal ListFrame(int key, List list)
            {
                Key = key;
                List = list;
            }

            /// <summary>Gets the key that identifies the list definition.</summary>
            internal int Key { get; }

            /// <summary>Gets the list.</summary>
            internal List List { get; }

            /// <summary>Gets or sets the item that received the last paragraph.</summary>
            internal ListItem? Item { get; set; }
        }
    }
}
