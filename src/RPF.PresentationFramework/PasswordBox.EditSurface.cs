// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Exposes the caret, selection and editing operations of the password box to the shared editing commands.</summary>
public sealed partial class PasswordBox
{
    /// <summary>Stores the editing surface.</summary>
    private PasswordBoxEditSurface? _editSurface;

    /// <summary>Gets the editing surface that the shared editing commands work on.</summary>
    internal ITextEditSurface EditSurface => _editSurface ??= new(this);

    /// <summary>Registers the caret movement, selection, deletion and paste commands of the password box.</summary>
    private static void RegisterEditingCommands()
    {
        TextEditorCommands.RegisterCaretCommands(typeof(PasswordBox));
        CommandManager.RegisterClassInputBinding(typeof(PasswordBox), new KeyBinding(ApplicationCommands.Copy, Key.Insert, ModifierKeys.Control));
        CommandManager.RegisterClassInputBinding(typeof(PasswordBox), new KeyBinding(ApplicationCommands.Cut, Key.Delete, ModifierKeys.Shift));
        CommandManager.RegisterClassInputBinding(typeof(PasswordBox), new KeyBinding(ApplicationCommands.Paste, Key.Insert, ModifierKeys.Shift));
    }

    /// <summary>Adapts the password box to the editing surface, with a text that hides the password from word and paragraph searches.</summary>
    private sealed class PasswordBoxEditSurface : ITextEditSurface
    {
        /// <summary>Stores the password box.</summary>
        private readonly PasswordBox _box;

        /// <summary>Initializes a new instance of the <see cref="PasswordBoxEditSurface"/> class.</summary>
        /// <param name="box">The password box.</param>
        internal PasswordBoxEditSurface(PasswordBox box) => _box = box;

        /// <inheritdoc/>
        public bool IsEnabled => _box.IsEnabled;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsReadOnlyCaretVisible => false;

        /// <inheritdoc/>
        public bool AcceptsReturn => false;

        /// <inheritdoc/>
        public bool AcceptsTab => false;

        /// <inheritdoc/>
        public bool IsRightToLeft => _box.FlowDirection == FlowDirection.RightToLeft;

        /// <inheritdoc/>
        public string Text => _box.Mask();

        /// <inheritdoc/>
        public int Anchor => _box._anchor;

        /// <inheritdoc/>
        public int Caret => _box._caret;

        /// <inheritdoc/>
        public int PageLineCount => 1;

        /// <inheritdoc/>
        public void MoveCaret(int position, bool extend) => _box.MoveCaret(_box._password.Boundary(Math.Clamp(position, 0, _box._password.Length), position > _box._caret), extend);

        /// <inheritdoc/>
        public void MoveByCharacter(bool forward, bool extend) => _box.MoveCaret(_box.HorizontalTarget(extend, forward), extend);

        /// <inheritdoc/>
        public void MoveToLineEdge(bool end, bool extend) => _box.MoveCaret(end ? _box._password.Length : 0, extend);

        /// <inheritdoc/>
        public void MoveByLines(int lines, bool extend)
        {
        }

        /// <inheritdoc/>
        public void DeleteCharacter(bool backwards) => _box.Delete(backwards);

        /// <inheritdoc/>
        public void DeleteRange(int start, int length)
        {
            _box._anchor = start;
            _box._caret = start + length;
            _box.ReplaceSelection([]);
        }

        /// <inheritdoc/>
        public void InsertText(string text) => _ = _box.Insert(text);

        /// <inheritdoc/>
        public void SelectAll() => _box.SelectAll();

        /// <inheritdoc/>
        public void BreakUndoUnit()
        {
        }
    }
}
