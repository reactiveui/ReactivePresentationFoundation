// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies masked password editing without dependency-property plaintext or export commands.</summary>
[NotInParallel]
public sealed class PasswordBoxTests
{
    /// <summary>The assigned password used by event, validation and affinity scenarios.</summary>
    private const string SecretPassword = "secret";

    /// <summary>The replacement font family used to verify live mask font propagation.</summary>
    private const string ChangedFontFamilyName = "Changed password family";

    /// <summary>Checks independent secure snapshots, event routing and the absence of bindable plaintext.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PasswordIsClrOnlyAndChangesPublishSecretFreeRoutedNotifications()
    {
        var parent = new Grid();
        var box = new PasswordBox();
        _ = parent.Children.Add(box);
        var typed = 0;
        RoutedEventHandler handler = (_, _) => typed++;
        box.PasswordChanged += handler;
        var events = new List<RoutedEventArgs>();
        using var subscription = parent.ObserveEvent(PasswordBox.PasswordChangedEvent).Subscribe(new Observer<RoutedEventArgs>(events.Add));
        box.Password = SecretPassword;
        using var snapshot = box.SecurePassword;
        box.Password = SecretPassword;
        box.PasswordChanged -= handler;
        box.Password = "changed";
        box.Clear();
        box.Clear();
        var cleared = box.Password;
        var diagnostic = box.ToString();
        var source = events[0].Source;
        await Assert.That(typeof(PasswordBox).BaseType).IsEqualTo(typeof(Control));
        await Assert.That(typeof(PasswordBox).GetField("PasswordProperty")).IsNull();
        await Assert.That(snapshot.IsReadOnly()).IsTrue();
        await Assert.That(snapshot.Length).IsEqualTo(SecretPassword.Length);
        await Assert.That(cleared).IsEqualTo(string.Empty);
        await Assert.That(typed).IsEqualTo(1);
        await Assert.That(events.Count).IsEqualTo("abc".Length);
        await Assert.That(source).IsSameReferenceAs(box);
        await Assert.That(events.TrueForAll(static item => item.GetType() == typeof(RoutedEventArgs))).IsTrue();
        await Assert.That(diagnostic?.Contains(SecretPassword, StringComparison.Ordinal) ?? false).IsFalse();
    }

    /// <summary>Checks removal and keyboard selection of complete Unicode text elements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnicodeNavigationSelectionAndDeletionPreserveTextElements()
    {
        const string Family = "👨‍👩‍👧‍👦";
        var box = new PasswordBox { Password = $"a{Family}e\u0301z" };
        _ = Press(box, System.Windows.Input.Key.Left);
        _ = Press(box, System.Windows.Input.Key.Back);
        var combiningDeleted = box.Password;
        _ = Press(box, System.Windows.Input.Key.Left, System.Windows.Input.ModifierKeys.Shift);
        Insert(box, "🙂");
        var selectedReplaced = box.Password;
        _ = Press(box, System.Windows.Input.Key.Home);
        _ = Press(box, System.Windows.Input.Key.Delete);
        var forwardDeleted = box.Password;
        _ = Press(box, System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.Control);
        Insert(box, "new");
        var allReplaced = box.Password;
        await Assert.That(combiningDeleted).IsEqualTo($"a{Family}z");
        await Assert.That(selectedReplaced).IsEqualTo("a🙂z");
        await Assert.That(forwardDeleted).IsEqualTo("🙂z");
        await Assert.That(allReplaced).IsEqualTo("new");
    }

    /// <summary>Checks selection collapse and both navigation directions around surrogate pairs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationCollapsesSelectionBeforeInserting()
    {
        var box = new PasswordBox { Password = "a😀b" };
        box.SelectAll();
        _ = Press(box, System.Windows.Input.Key.Left);
        Insert(box, "x");
        var atStart = box.Password;
        box.SelectAll();
        _ = Press(box, System.Windows.Input.Key.Right);
        Insert(box, "y");
        var atEnd = box.Password;
        _ = Press(box, System.Windows.Input.Key.Left);
        _ = Press(box, System.Windows.Input.Key.Left);
        _ = Press(box, System.Windows.Input.Key.Back);
        var removed = box.Password;
        await Assert.That(atStart).IsEqualTo("xa😀b");
        await Assert.That(atEnd).IsEqualTo("xa😀by");
        await Assert.That(removed).IsEqualTo("xaby");
    }

    /// <summary>Checks that only user input observes limits and partial graphemes are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaxLengthTransitionsNeverTruncateAssignedPasswords()
    {
        var box = new PasswordBox { MaxLength = "😀".Length };
        Insert(box, "a😀");
        var clipped = box.Password;
        box.SelectAll();
        Insert(box, "😀");
        var emoji = box.Password;
        box.Password = "assigned";
        box.MaxLength = 1;
        Insert(box, "x");
        var assigned = box.Password;
        box.SelectAll();
        Insert(box, "replacement");
        var replaced = box.Password;
        box.MaxLength = 0;
        Insert(box, "😀");
        var unlimited = box.Password;
        box.Password = null;
        var empty = box.Password;
        await Assert.That(clipped).IsEqualTo("a");
        await Assert.That(emoji).IsEqualTo("😀");
        await Assert.That(assigned).IsEqualTo("assigned");
        await Assert.That(replaced).IsEqualTo("r");
        await Assert.That(unlimited).IsEqualTo("r😀");
        await Assert.That(empty).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that copy and cut never overwrite the clipboard or delete the secret.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipboardExportsAreBlockedAndPasteFiltersControlCharacters()
    {
        Clipboard.Backend = new PasswordClipboard();
        Clipboard.SetText("sentinel");
        var box = new PasswordBox { Password = SecretPassword };
        box.SelectAll();
        var copy = Press(box, System.Windows.Input.Key.C, System.Windows.Input.ModifierKeys.Control);
        var cut = Press(box, System.Windows.Input.Key.X, System.Windows.Input.ModifierKeys.Control);
        var insertCopy = Press(box, System.Windows.Input.Key.Insert, System.Windows.Input.ModifierKeys.Control);
        var deleteCut = Press(box, System.Windows.Input.Key.Delete, System.Windows.Input.ModifierKeys.Shift);
        var clipboard = Clipboard.GetText();
        var unchanged = box.Password;
        Clipboard.SetText("a\r\nb\tc\0");
        box.Paste();
        var pasted = box.Password;
        box.MaxLength = 1;
        box.SelectAll();
        Clipboard.SetText("🙂");
        _ = Press(box, System.Windows.Input.Key.V, System.Windows.Input.ModifierKeys.Control);
        var rejected = box.Password;
        var escape = Press(box, System.Windows.Input.Key.Escape);
        var controls = new System.Windows.Input.TextCompositionEventArgs("\r\n\t") { RoutedEvent = UIElement.TextInputEvent };
        box.RaiseEvent(controls);
        await Assert.That(copy.Handled).IsTrue();
        await Assert.That(cut.Handled).IsTrue();
        await Assert.That(insertCopy.Handled).IsTrue();
        await Assert.That(deleteCut.Handled).IsTrue();
        await Assert.That(clipboard).IsEqualTo("sentinel");
        await Assert.That(unchanged).IsEqualTo(SecretPassword);
        await Assert.That(pasted).IsEqualTo("abc");
        await Assert.That(rejected).IsEqualTo("abc");
        await Assert.That(escape.Handled).IsFalse();
        await Assert.That(controls.Handled).IsFalse();
    }

    /// <summary>Checks property validation through direct dependency-property assignments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidValuesLeaveTheSecretAndSelectionStateIntact()
    {
        var box = new PasswordBox { Password = SecretPassword };
        await Assert.That(() => box.SetValue(PasswordBox.MaxLengthProperty, -1)).Throws<ArgumentException>();
        await Assert.That(() => box.SetValue(PasswordBox.PasswordCharProperty, null)).Throws<ArgumentException>();
        await Assert.That(() => box.SetCurrentValue(PasswordBox.SelectionOpacityProperty, double.NaN)).Throws<ArgumentException>();
        await Assert.That(() => box.SetValue(PasswordBox.IsSelectionActiveProperty, true)).Throws<InvalidOperationException>();
        await Assert.That(() => box.Password = new('x', ushort.MaxValue + "ab".Length)).Throws<ArgumentOutOfRangeException>();
        var password = box.Password;
        await Assert.That(password).IsEqualTo(SecretPassword);
    }

    /// <summary>Checks that all public secret mutations reject a foreign dispatcher thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecretMutationsAndInputRequireDispatcherAccess()
    {
        var box = new PasswordBox { Password = SecretPassword };
        Action[] mutations =
        [
            () => box.Password = "changed",
            box.Clear,
            box.SelectAll,
            box.Paste,
            () => box.MaxLength = 1,
            () => box.PasswordChar = '*',
            () => Press(box, System.Windows.Input.Key.Back),
            () => Insert(box, "x"),
            () => box.DispatchPointerPressed(new()),
        ];
        var errors = new List<Exception>();
        var thread = new Thread(() =>
        {
            foreach (var mutation in mutations)
            {
                try
                {
                    mutation();
                }
                catch (Exception error)
                {
                    errors.Add(error);
                }
            }
        });
        thread.Start();
        thread.Join();
        var unchanged = box.Password;
        await Assert.That(errors.Count).IsEqualTo(mutations.Length);
        await Assert.That(errors.TrueForAll(static error => error is InvalidOperationException)).IsTrue();
        await Assert.That(unchanged).IsEqualTo(SecretPassword);
    }

    /// <summary>Checks that retained render commands and all measurement strings contain only masks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RenderAndMeasurementCommandsNeverRetainPlaintext()
    {
        const int Width = 140;
        const int Height = 40;
        const int FontSize = 20;
        var previous = TextServices.Measurer;
        var measurer = new PasswordMeasurer();
        TextServices.Measurer = measurer;
        try
        {
            var box = new PasswordBox { Password = "secret😀", PasswordChar = '*', FontSize = FontSize };
            box.Measure(new(Width, Height));
            box.Arrange(new(0, 0, Width, Height));
            _ = box.Focus();
            box.SelectAll();
            using var context = new DrawingRecorder();
            box.RenderDrawing(context);
            var commands = MaskCommands(context);
            var measured = measurer.Text;
            var active = box.IsSelectionActive;
            _ = System.Windows.Input.Keyboard.Focus(null);
            var inactive = box.IsSelectionActive;
            await Assert.That(commands.Count).IsGreaterThan(0);
            await Assert.That(commands.TrueForAll(static text => ContainsOnly(text.Text, '*'))).IsTrue();
            await Assert.That(commands[0].Text).IsEqualTo(new('*', "secret😀".Length));
            await Assert.That(measured.TrueForAll(static text => ContainsOnly(text, '*'))).IsTrue();
            await Assert.That(active).IsTrue();
            await Assert.That(inactive).IsFalse();
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(previous);
        }
    }

    /// <summary>Checks that both font measurement and retained masks use every requested font property after changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaskMeasurementAndDrawingFollowControlFontChanges()
    {
        const int Width = 140;
        const int Height = 40;
        var previous = TextServices.Measurer;
        var measurer = new PasswordFontMeasurer();
        TextServices.Measurer = measurer;
        try
        {
            var family = new FontFamily("Requested password family");
            var box = new PasswordBox
            {
                Password = SecretPassword,
                PasswordChar = '*',
                FontFamily = family,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                FontStretch = FontStretches.Condensed,
            };
            box.Measure(new(Width, Height));
            box.Arrange(new(0, 0, Width, Height));
            using var initialContext = new DrawingRecorder();
            box.RenderDrawing(initialContext);
            var first = MaskCommands(initialContext)[0];
            box.FontFamily = new(ChangedFontFamilyName);
            box.FontWeight = FontWeights.Normal;
            box.FontStyle = FontStyles.Normal;
            box.FontStretch = FontStretches.Normal;
            box.Measure(new(Width, Height));
            using var changedContext = new DrawingRecorder();
            box.RenderDrawing(changedContext);
            var changed = MaskCommands(changedContext)[0];
            var measuredFaces = measurer.Faces;
            var rawCalls = measurer.RawCalls;
            await Assert.That(first.Typeface.FontFamily).IsEqualTo(family);
            await Assert.That(first.Typeface.Weight).IsEqualTo(FontWeights.Bold);
            await Assert.That(first.Typeface.Style).IsEqualTo(FontStyles.Italic);
            await Assert.That(first.Typeface.Stretch).IsEqualTo(FontStretches.Condensed);
            await Assert.That(first.Text).IsEqualTo(new('*', SecretPassword.Length));
            await Assert.That(changed.Typeface.FontFamily.Source).IsEqualTo(ChangedFontFamilyName);
            await Assert.That(changed.Typeface.Weight).IsEqualTo(FontWeights.Normal);
            await Assert.That(changed.Typeface.Style).IsEqualTo(FontStyles.Normal);
            await Assert.That(changed.Typeface.Stretch).IsEqualTo(FontStretches.Normal);
            await Assert.That(measuredFaces.Exists(face => face.FontFamily.Equals(family)
                && face.Weight == FontWeights.Bold && face.Style == FontStyles.Italic && face.Stretch == FontStretches.Condensed)).IsTrue();
            await Assert.That(measuredFaces.Exists(static face => face.FontFamily.Source == ChangedFontFamilyName
                && face.Weight == FontWeights.Normal && face.Style == FontStyles.Normal && face.Stretch == FontStretches.Normal)).IsTrue();
            await Assert.That(rawCalls).IsEqualTo(0);
        }
        finally
        {
            LayoutTestServices.RestoreMeasurer(previous);
        }
    }

    /// <summary>Dispatches a physical key and returns its handled state.</summary>
    /// <param name="box">The password control.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>The key event.</returns>
    private static System.Windows.Input.KeyEventArgs Press(PasswordBox box, System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers = System.Windows.Input.ModifierKeys.None)
    {
        var args = new System.Windows.Input.KeyEventArgs(key, modifiers) { RoutedEvent = UIElement.KeyDownEvent };
        box.RaiseEvent(args);
        return args;
    }

    /// <summary>Dispatches committed text.</summary>
    /// <param name="box">The password control.</param>
    /// <param name="text">The incoming text.</param>
    private static void Insert(PasswordBox box, string text) => box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Collects retained formatted mask descriptors without invoking renderer side effects.</summary>
    /// <param name="context">The retained drawing context.</param>
    /// <returns>The formatted mask commands.</returns>
    private static List<FormattedText> MaskCommands(DrawingRecorder context)
    {
        var commands = new List<FormattedText>();
        foreach (var command in context.Commands)
        {
            if (command is FormattedTextDrawCommand formatted)
            {
                commands.Add(formatted.Text);
            }
        }

        return commands;
    }

    /// <summary>Checks a measurement or drawing string contains exclusively mask characters.</summary>
    /// <param name="text">The retained string.</param>
    /// <param name="mask">The permitted character.</param>
    /// <returns>Whether every character is a mask.</returns>
    private static bool ContainsOnly(string text, char mask)
    {
        foreach (var character in text)
        {
            if (character != mask)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Records every text string handed to font measurement.</summary>
    private sealed class PasswordMeasurer : ITextMeasurer
    {
        /// <summary>Gets the measured strings.</summary>
        internal List<string> Text { get; } = [];

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Text.Add(text);
            return new(text.Length * fontSize, fontSize);
        }
    }

    /// <summary>Records font-aware measurement calls and detects use of the font-size-only fallback.</summary>
    private sealed class PasswordFontMeasurer : IFormattedTextMeasurer
    {
        /// <summary>Gets the faces used by layout and caret measurement.</summary>
        internal List<Typeface> Faces { get; } = [];

        /// <summary>Gets the number of unformatted measurement calls.</summary>
        internal int RawCalls { get; private set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            RawCalls++;
            return new(text.Length * fontSize, fontSize);
        }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface)
        {
            Faces.Add(typeface);
            return new(text.Length * fontSize, fontSize);
        }
    }

    /// <summary>Stores only clipboard representations supplied by the test.</summary>
    private sealed class PasswordClipboard : IClipboardBackend
    {
        /// <summary>The clipboard representations.</summary>
        private IDataObject _data = new DataObject();

        /// <inheritdoc/>
        public IDataObject GetDataObject() => new DataObject(_data);

        /// <inheritdoc/>
        public void SetDataObject(IDataObject data, bool copy) => _data = new DataObject(data);

        /// <inheritdoc/>
        public void Clear() => _data = new DataObject();
    }
}
