// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows.Controls;

/// <summary>
/// The formatted texts of the runs a text box drew in its last two drawings, by text, brush, direction and decorations, so that drawing the unchanged
/// lines again formats nothing and replays what each text recorded at its origin.
/// </summary>
/// <remarks>
/// A text box draws on its own thread, so the texts are not guarded. The style that owns them is replaced when a property it captures changes, which
/// drops them. Brushes and decorations are compared by identity: a brush that changes is drawn in its current state, and decorations that can change
/// are formatted every time. A run drawn more than once in a drawing, such as a repeated line, has a text for each origin, so that each keeps what it
/// recorded there.
/// </remarks>
internal sealed class TextBoxDrawnTexts
{
    /// <summary>The most runs one drawing keeps, which bounds a drawing of very many short runs.</summary>
    private const int MaximumRunCount = 4096;

    /// <summary>The runs drawn in the current drawing.</summary>
    private Dictionary<Key, Entry> _current = [with(KeyComparer.Instance)];

    /// <summary>The runs drawn in the previous drawing that the current one has not drawn yet.</summary>
    private Dictionary<Key, Entry> _previous = [with(KeyComparer.Instance)];

    /// <summary>The number of the current drawing.</summary>
    private int _drawing;

    /// <summary>Starts a drawing: the runs the previous drawing did not draw again are dropped.</summary>
    internal void BeginDrawing()
    {
        _drawing++;
        if (_current.Count == 0)
        {
            _previous.Clear();
            return;
        }

        (_previous, _current) = (_current, _previous);
        _current.Clear();
    }

    /// <summary>Gets the formatted text of a run, creating it when the run was not drawn at a free origin in the last two drawings.</summary>
    /// <param name="style">The style of the text box.</param>
    /// <param name="text">The text of the run.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="rightToLeft">Whether the run is shaped from right to left, or null to let the backend choose.</param>
    /// <param name="decorations">The decorations, or null.</param>
    /// <param name="origin">The origin the run is drawn at.</param>
    /// <returns>The formatted text.</returns>
    internal FormattedText Get(TextBoxTextStyle style, ReadOnlySpan<char> text, Brush brush, bool? rightToLeft, TextDecorationCollection? decorations, Point origin)
    {
        // An empty collection, such as the mutable default of a text box, draws nothing, so it is kept as none; other decorations that can change
        // after the text is formatted are formatted every time.
        var kept = decorations is { Count: 0 } ? null : decorations;
        if (kept is { IsFrozen: false })
        {
            return style.CreateFormattedText(text.ToString(), brush, rightToLeft, kept);
        }

        var probe = new Probe(text, brush, rightToLeft, kept);
        if (_current.GetAlternateLookup<Probe>().TryGetValue(probe, out var entry))
        {
            return Take(style, entry, origin);
        }

        if (_previous.GetAlternateLookup<Probe>().Remove(probe, out var key, out entry))
        {
            _current.Add(key, entry);
            return Take(style, entry, origin);
        }

        key = new(text.ToString(), brush, rightToLeft, kept);
        entry = new(key, style.CreateFormattedText(key.Text, brush, rightToLeft, kept), origin, _drawing);
        if (_current.Count < MaximumRunCount)
        {
            _current.Add(key, entry);
        }

        return entry.Text;
    }

    /// <summary>Takes the text of a run kept at the origin, or else one this drawing has not taken yet, or else adds a text for the origin.</summary>
    /// <param name="style">The style of the text box.</param>
    /// <param name="first">The first text kept for the run.</param>
    /// <param name="origin">The origin the run is drawn at.</param>
    /// <returns>The formatted text.</returns>
    private FormattedText Take(TextBoxTextStyle style, Entry first, Point origin)
    {
        Entry? free = null;
        var last = first;
        for (var entry = first; entry is not null; entry = entry.Next)
        {
            if (entry.Origin == origin)
            {
                entry.Drawing = _drawing;
                return entry.Text;
            }

            if (free is null && entry.Drawing != _drawing)
            {
                free = entry;
            }

            last = entry;
        }

        if (free is null)
        {
            var key = first.Key;
            free = new(key, style.CreateFormattedText(key.Text, key.Brush, key.RightToLeft, key.Decorations), origin, _drawing);
            last.Next = free;
            return free.Text;
        }

        free.Origin = origin;
        free.Drawing = _drawing;
        return free.Text;
    }

    /// <summary>A kept run.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Brush">The foreground brush.</param>
    /// <param name="RightToLeft">The direction, or null.</param>
    /// <param name="Decorations">The frozen decorations, or null.</param>
    private readonly record struct Key(string Text, Brush Brush, bool? RightToLeft, TextDecorationCollection? Decorations);

    /// <summary>A run looked up without copying its text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="rightToLeft">The direction, or null.</param>
    /// <param name="decorations">The decorations, or null.</param>
    private readonly ref struct Probe(ReadOnlySpan<char> text, Brush brush, bool? rightToLeft, TextDecorationCollection? decorations)
    {
        /// <summary>Gets the text.</summary>
        internal ReadOnlySpan<char> Text { get; } = text;

        /// <summary>Gets the foreground brush.</summary>
        internal Brush Brush { get; } = brush;

        /// <summary>Gets the direction, or null.</summary>
        internal bool? RightToLeft { get; } = rightToLeft;

        /// <summary>Gets the decorations, or null.</summary>
        internal TextDecorationCollection? Decorations { get; } = decorations;
    }

    /// <summary>The formatted text of a run, the origin it was last drawn at, and the next text of the same run.</summary>
    /// <param name="key">The run.</param>
    /// <param name="text">The formatted text.</param>
    /// <param name="origin">The origin it is drawn at.</param>
    /// <param name="drawing">The number of the drawing that drew it.</param>
    private sealed class Entry(Key key, FormattedText text, Point origin, int drawing)
    {
        /// <summary>Gets the run.</summary>
        internal Key Key { get; } = key;

        /// <summary>Gets the formatted text.</summary>
        internal FormattedText Text { get; } = text;

        /// <summary>Gets or sets the origin the text was last drawn at.</summary>
        internal Point Origin { get; set; } = origin;

        /// <summary>Gets or sets the number of the drawing that drew the text last.</summary>
        internal int Drawing { get; set; } = drawing;

        /// <summary>Gets or sets the next text of the same run, drawn at another origin.</summary>
        internal Entry? Next { get; set; }
    }

    /// <summary>Compares runs by their text and the identities of their brush and decorations.</summary>
    private sealed class KeyComparer : IEqualityComparer<Key>, IAlternateEqualityComparer<Probe, Key>
    {
        /// <summary>The comparer.</summary>
        internal static readonly KeyComparer Instance = new();

        /// <inheritdoc/>
        public bool Equals(Key x, Key y) =>
            ReferenceEquals(x.Brush, y.Brush) && ReferenceEquals(x.Decorations, y.Decorations) && x.RightToLeft == y.RightToLeft && string.Equals(x.Text, y.Text, StringComparison.Ordinal);

        /// <inheritdoc/>
        public bool Equals(Probe alternate, Key other) =>
            ReferenceEquals(alternate.Brush, other.Brush) && ReferenceEquals(alternate.Decorations, other.Decorations) && alternate.RightToLeft == other.RightToLeft &&
            alternate.Text.SequenceEqual(other.Text);

        /// <inheritdoc/>
        public int GetHashCode(Key obj) => Hash(obj.Text, obj.Brush, obj.RightToLeft, obj.Decorations);

        /// <inheritdoc/>
        public int GetHashCode(Probe alternate) => Hash(alternate.Text, alternate.Brush, alternate.RightToLeft, alternate.Decorations);

        /// <inheritdoc/>
        public Key Create(Probe alternate) => new(alternate.Text.ToString(), alternate.Brush, alternate.RightToLeft, alternate.Decorations);

        /// <summary>Combines the hash of a text with the identities of a brush and decorations and a direction.</summary>
        /// <param name="text">The text.</param>
        /// <param name="brush">The brush.</param>
        /// <param name="rightToLeft">The direction, or null.</param>
        /// <param name="decorations">The decorations, or null.</param>
        /// <returns>The hash.</returns>
        private static int Hash(ReadOnlySpan<char> text, Brush brush, bool? rightToLeft, TextDecorationCollection? decorations) =>
            HashCode.Combine(string.GetHashCode(text, StringComparison.Ordinal), RuntimeHelpers.GetHashCode(brush), rightToLeft, decorations is null ? 0 : RuntimeHelpers.GetHashCode(decorations));
    }
}
