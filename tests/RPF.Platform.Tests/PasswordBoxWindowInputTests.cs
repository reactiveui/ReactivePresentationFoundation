// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies native committed Unicode and captured pointer selection in password controls.</summary>
[NotInParallel]
public sealed class PasswordBoxWindowInputTests
{
    /// <summary>The clipboard text shared by paste, shortcut filtering and focus-isolation assertions.</summary>
    private const string PastedPassword = "paste";

    /// <summary>The committed-text ABI kind.</summary>
    private const uint CommittedText = 3;

    /// <summary>The Control modifier ABI bit.</summary>
    private const uint ControlModifier = 2;

    /// <summary>The Shift modifier ABI bit.</summary>
    private const uint ShiftModifier = 4;

    /// <summary>The physical Backspace ABI key.</summary>
    private const uint BackKey = 1;

    /// <summary>The physical Tab ABI key.</summary>
    private const uint TabKey = 2;

    /// <summary>The physical Left ABI key.</summary>
    private const uint LeftKey = 7;

    /// <summary>The physical End ABI key.</summary>
    private const uint EndKey = 12;

    /// <summary>The physical A ABI key.</summary>
    private const uint AKey = 13;

    /// <summary>The physical C ABI key.</summary>
    private const uint CKey = 15;

    /// <summary>The physical V ABI key.</summary>
    private const uint VKey = 34;

    /// <summary>The physical X ABI key.</summary>
    private const uint XKey = 36;

    /// <summary>The arranged password width.</summary>
    private const int PasswordWidth = 160;

    /// <summary>The arranged password height.</summary>
    private const int PasswordHeight = 40;

    /// <summary>The test font size and fixed glyph width.</summary>
    private const int GlyphWidth = 10;

    /// <summary>The default password text inset.</summary>
    private const int TextInset = 4;

    /// <summary>The supplementary emoji scalar used for surrogate-safe native input.</summary>
    private const uint EmojiScalar = 0x1F600;

    /// <summary>The combining acute-accent scalar used for grapheme-safe deletion.</summary>
    private const uint CombiningAccentScalar = 0x0301;

    /// <summary>Checks focus-targeted Unicode, grapheme deletion, selection and password copy protection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativePacketsEditOnlyTheFocusedPasswordAndNeverExportIt()
    {
        Clipboard.Backend = new PasswordClipboard();
        Clipboard.SetText("sentinel");
        var root = new Grid();
        var box = new PasswordBox();
        _ = root.Children.Add(box);
        _ = box.Focus();
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'a' });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = EmojiScalar });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'e' });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = CombiningAccentScalar });
        DispatchKey(input, BackKey);
        var combiningRemoved = box.Password;
        DispatchKey(input, LeftKey, ShiftModifier);
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'x' });
        var selectedReplaced = box.Password;
        DispatchKey(input, AKey, ControlModifier);
        DispatchKey(input, CKey, ControlModifier);
        DispatchKey(input, XKey, ControlModifier);
        var preserved = box.Password;
        var clipboard = Clipboard.GetText();
        Clipboard.SetText(PastedPassword);
        DispatchKey(input, VKey, ControlModifier);
        var pasted = box.Password;
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'z', Modifiers = ControlModifier });
        var shortcutFiltered = box.Password;
        input.Deactivate();
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'q' });
        var unfocused = box.Password;
        await Assert.That(combiningRemoved).IsEqualTo("a😀");
        await Assert.That(selectedReplaced).IsEqualTo("ax");
        await Assert.That(preserved).IsEqualTo("ax");
        await Assert.That(clipboard).IsEqualTo("sentinel");
        await Assert.That(pasted).IsEqualTo(PastedPassword);
        await Assert.That(shortcutFiltered).IsEqualTo(PastedPassword);
        await Assert.That(unfocused).IsEqualTo(PastedPassword);
    }

    /// <summary>Checks native pointer capture, masked hit testing and selection across complete emoji.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerDragSelectsMaskedCharactersAndEndsOnRelease()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new FixedPasswordMeasurer();
        string replaced;
        bool focused;
        string capturedOutside;
        try
        {
            var box = new PasswordBox { Password = "a😀b", Width = PasswordWidth, Height = PasswordHeight, FontSize = GlyphWidth };
            var input = new WindowInputDispatcher(box);
            try
            {
                box.Measure(new(PasswordWidth, PasswordHeight));
                box.Arrange(new(0, 0, PasswordWidth, PasswordHeight));
                input.PointerPressed(new(TextInset + GlyphWidth, TextInset));
                input.PointerMoved(new(TextInset + (GlyphWidth * "a😀".Length), TextInset));
                input.PointerReleased(new(TextInset + (GlyphWidth * "a😀".Length), TextInset));
                input.PointerMoved(new(TextInset, TextInset));
                input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'x' });
                replaced = box.Password;
                focused = box.IsKeyboardFocused;
                DispatchKey(input, EndKey);
                input.PointerPressed(new(TextInset + GlyphWidth, TextInset));
                input.PointerMoved(new(PasswordWidth * "ab".Length, TextInset));
                input.PointerReleased(new(PasswordWidth * "ab".Length, TextInset));
                input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'y' });
                capturedOutside = box.Password;
            }
            finally
            {
                try
                {
                    input.Deactivate();
                }
                finally
                {
                    // UpdateLayout drains every root on this dispatcher, including decorated text.
                    TextServices.Measurer = new LayoutIsolation.LeftoverMeasurer();
                    box.UpdateLayout();
                }
            }
        }
        finally
        {
            TextServices.Measurer = previous;
        }

        await Assert.That(replaced).IsEqualTo("axb");
        await Assert.That(focused).IsTrue();
        await Assert.That(capturedOutside).IsEqualTo("ay");
    }

    /// <summary>Checks that the single-line control leaves Tab traversal to the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabTransfersFocusWithoutInsertingPasswordCharacters()
    {
        var root = new Grid();
        var first = new PasswordBox { Password = "first" };
        var second = new PasswordBox { Password = "second" };
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        var input = new WindowInputDispatcher(root);
        _ = first.Focus();
        DispatchKey(input, TabKey);
        var nextFocused = second.IsKeyboardFocused;
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 'x' });
        var firstPassword = first.Password;
        var secondPassword = second.Password;
        input.Deactivate();
        await Assert.That(nextFocused).IsTrue();
        await Assert.That(firstPassword).IsEqualTo("first");
        await Assert.That(secondPassword).IsEqualTo("secondx");
    }

    /// <summary>Routes a physical key packet.</summary>
    /// <param name="input">The window input router.</param>
    /// <param name="key">The native key code.</param>
    /// <param name="modifiers">The native modifiers.</param>
    private static void DispatchKey(WindowInputDispatcher input, uint key, uint modifiers = 0) => input.Dispatch(new() { Version = 1, Kind = 1, Key = key, Modifiers = modifiers });

    /// <summary>Measures masks deterministically without examining actual font glyphs.</summary>
    private sealed class FixedPasswordMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * GlyphWidth, fontSize);
    }

    /// <summary>Provides an isolated clipboard for native shortcut assertions.</summary>
    private sealed class PasswordClipboard : IClipboardBackend
    {
        /// <summary>The current clipboard snapshot.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject(_data);

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = new DataObject(data);

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
