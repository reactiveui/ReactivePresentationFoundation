// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Exposes the caret, selection and editing operations of the rich text box to the shared editing commands.</summary>
public partial class RichTextBox
{
    /// <summary>Stores the editing surface.</summary>
    private RichTextBoxEditSurface? _editSurface;

    /// <summary>Stores whether the selection and the commands that work on it are available, which a viewer that does not allow selection turns off.</summary>
    private bool _selectionEnabled = true;

    /// <summary>Gets or sets whether the user can select text, and so run the editing commands.</summary>
    internal bool SelectionEnabled
    {
        get => _selectionEnabled;

        set
        {
            if (_selectionEnabled == value)
            {
                return;
            }

            _selectionEnabled = value;
            if (!value)
            {
                SelectOffsets(CaretOffset, 0);
            }

            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <inheritdoc/>
    internal override ITextEditSurface? EditSurface => _editSurface ??= new(this);

    /// <summary>Adapts the rich text box to the editing surface.</summary>
    private sealed class RichTextBoxEditSurface : ITextEditSurface
    {
        /// <summary>Stores the rich text box.</summary>
        private readonly RichTextBox _box;

        /// <summary>Initializes a new instance of the <see cref="RichTextBoxEditSurface"/> class.</summary>
        /// <param name="box">The rich text box.</param>
        internal RichTextBoxEditSurface(RichTextBox box) => _box = box;

        /// <inheritdoc/>
        public bool IsEnabled => _box.IsEnabled && _box.SelectionEnabled;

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
        public string Text => _box.Text;

        /// <inheritdoc/>
        public int Anchor => _box.CaretOffset == _box.SelectedStart ? _box.SelectedStart + _box.SelectedLength : _box.SelectedStart;

        /// <inheritdoc/>
        public int Caret => _box.CaretOffset;

        /// <inheritdoc/>
        public int PageLineCount => Math.Max(1, (int)(_box.ViewportSize.Height / (_box.FontSize * RichLineHeightRatio)));

        /// <inheritdoc/>
        public bool SupportsOvertype => true;

        /// <inheritdoc/>
        public bool IsOvertype
        {
            get => _box.IsOvertype;
            set => _box.IsOvertype = value;
        }

        /// <inheritdoc/>
        public void MoveCaret(int position, bool extend) => _box.MoveCaret(position, extend);

        /// <inheritdoc/>
        public void MoveByCharacter(bool forward, bool extend)
        {
            var direction = forward ? Documents.LogicalDirection.Backward : Documents.LogicalDirection.Forward;
            if (_box.TryMoveContainerCaret(forward, extend, direction))
            {
                return;
            }

            _box.MoveCaret(_box.HorizontalTarget(extend, forward), extend, direction);
        }

        /// <inheritdoc/>
        public void MoveToLineEdge(bool end, bool extend)
        {
            var caret = _box.CaretOffset;
            var direction = end ? Documents.LogicalDirection.Backward : Documents.LogicalDirection.Forward;
            _box.MoveCaret(end ? _box.LineEnd(caret) : _box.LineStart(caret), extend, direction);
        }

        /// <inheritdoc/>
        public void MoveByLines(int lines, bool extend)
        {
            var direction = Math.Sign(lines);
            for (var count = Math.Abs(lines); count > 0; count--)
            {
                _box.MoveCaret(_box.VerticalTarget(direction), extend);
            }
        }

        /// <inheritdoc/>
        public void DeleteCharacter(bool backwards)
        {
            if (backwards && _box.TryBackspaceStructure())
            {
                return;
            }

            _box.Delete(backwards);
        }

        /// <inheritdoc/>
        public void DeleteRange(int start, int length)
        {
            _box.SelectOffsets(start, length);
            _box.ReplaceSelection(string.Empty);
        }

        /// <inheritdoc/>
        public void InsertText(string text) => _box.ReplaceSelection(text);

        /// <inheritdoc/>
        public void SelectAll() => _box.SelectAll();

        /// <inheritdoc/>
        public void BreakUndoUnit()
        {
        }

        /// <inheritdoc/>
        public bool TryIndentOnTab(bool forward) => _box.TryIndentOnTab(forward);

        /// <inheritdoc/>
        public void EnterLineBreak() => _box.EnterLineBreakCore();

        /// <inheritdoc/>
        public void EnterParagraphBreak() => _box.EnterParagraphBreakCore();

        /// <inheritdoc/>
        public bool TryLeaveEmptyListItem() => _box.TryLeaveEmptyListItem();

        /// <inheritdoc/>
        public bool TryMoveByPage(bool forward, bool extend)
        {
            _box.MoveByPage(forward, extend);
            return true;
        }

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
