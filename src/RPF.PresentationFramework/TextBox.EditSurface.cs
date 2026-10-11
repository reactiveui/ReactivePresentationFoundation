// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Exposes the caret, selection and editing operations of the plain text box to the shared editing commands.</summary>
public partial class TextBox
{
    /// <summary>Stores the editing surface.</summary>
    private TextBoxEditSurface? _editSurface;

    /// <inheritdoc/>
    internal override ITextEditSurface? EditSurface => _editSurface ??= new(this);

    /// <summary>Adapts the plain text box to the editing surface.</summary>
    private sealed class TextBoxEditSurface : ITextEditSurface
    {
        /// <summary>Stores the text box.</summary>
        private readonly TextBox _box;

        /// <summary>Initializes a new instance of the <see cref="TextBoxEditSurface"/> class.</summary>
        /// <param name="box">The text box.</param>
        internal TextBoxEditSurface(TextBox box) => _box = box;

        /// <inheritdoc/>
        public bool IsEnabled => _box.IsEnabled;

        /// <inheritdoc/>
        public bool IsReadOnly => _box.IsReadOnly;

        /// <inheritdoc/>
        public bool IsReadOnlyCaretVisible => _box.IsReadOnlyCaretVisible;

        /// <inheritdoc/>
        public bool AcceptsReturn => _box.AcceptsReturn;

        /// <inheritdoc/>
        public bool AcceptsTab => _box.AcceptsTab;

        /// <inheritdoc/>
        public bool IsRightToLeft => _box.FlowDirection == FlowDirection.RightToLeft;

        /// <inheritdoc/>
        public string Text => _box.EditingText;

        /// <inheritdoc/>
        public int Anchor => _box._anchor;

        /// <inheritdoc/>
        public int Caret => _box._caret;

        /// <inheritdoc/>
        public int PageLineCount => Math.Max(1, (int)(_box.ViewportSize.Height / _box.LineHeight));

        /// <inheritdoc/>
        public bool SupportsOvertype => true;

        /// <inheritdoc/>
        public bool IsOvertype
        {
            get => _box.IsOvertype;
            set => _box.IsOvertype = value;
        }

        /// <inheritdoc/>
        public void MoveCaret(int position, bool extend) => _box.MoveCaret(_box.Boundary(Math.Clamp(position, 0, _box.EditingText.Length), position > _box._caret), extend);

        /// <inheritdoc/>
        public void MoveByCharacter(bool forward, bool extend) => _box.MoveHorizontal(extend, forward);

        /// <inheritdoc/>
        public void MoveToLineEdge(bool end, bool extend)
        {
            var position = end ? _box.LineEnd(_box._caret) : _box.LineStart(_box._caret);
            _box.MoveCaret(position, extend, end && _box.IsSoftBoundary(position));
        }

        /// <inheritdoc/>
        public void MoveByLines(int lines, bool extend)
        {
            var direction = Math.Sign(lines);
            for (var count = Math.Abs(lines); count > 0; count--)
            {
                _box.MoveVertical(direction, extend);
            }
        }

        /// <inheritdoc/>
        public void DeleteCharacter(bool backwards) => _box.Delete(backwards);

        /// <inheritdoc/>
        public void DeleteRange(int start, int length)
        {
            _box.Select(start, length);
            _box.ReplaceSelection(string.Empty, true);
        }

        /// <inheritdoc/>
        public void InsertText(string text) => _box.ReplaceSelection(text, true);

        /// <inheritdoc/>
        public void SelectAll() => _box.SelectAll();

        /// <inheritdoc/>
        public void BreakUndoUnit() => _box.CloseUndoUnit();

        /// <inheritdoc/>
        public void ScrollByPage(bool forward)
        {
            if (forward)
            {
                _box.PageDown();
            }
            else
            {
                _box.PageUp();
            }
        }
    }
}
