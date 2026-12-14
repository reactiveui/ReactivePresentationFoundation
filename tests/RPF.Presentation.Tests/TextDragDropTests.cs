// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Verifies dragging selected text out of and into text boxes and rich text boxes.</summary>
[NotInParallel]
public sealed class TextDragDropTests
{
    /// <summary>The text of the source editors.</summary>
    private const string SourceText = "hello world";

    /// <summary>The fragment of the source text that is selected and dragged.</summary>
    private const string Word = "world";

    /// <summary>The text of the target editors.</summary>
    private const string TargetText = "abc";

    /// <summary>The text of the target editor after the dragged text was dropped in front of <see cref="DropBefore"/>.</summary>
    private const string Dropped = "aworldbc";

    /// <summary>The text of a rich editor that is dragged from.</summary>
    private const string RichText = "hello";

    /// <summary>The fragment of the target text in front of which the dragged text is dropped.</summary>
    private const string DropBefore = "bc";

    /// <summary>The text of an editor in which text is moved around.</summary>
    private const string Letters = "abcdef";

    /// <summary>The number of halves a character is divided in to find its middle.</summary>
    private const double Halves = 2;

    /// <summary>Stores the previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers deterministic text measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
    }

    /// <summary>Restores the text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies selected text moves from one text box to another and leaves the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovesSelectedTextBetweenTextBoxes()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = SourceText };
            var target = new TextBox { Text = TargetText };
            var scene = new Scene(source, target);
            Select(source, Word);
            var feedback = scene.Drag(CenterOf(source, "orld"), Scene.SecondX + CenterOf(target, DropBefore));
            scene.Close();
            return (feedback, sourceText: source.Text, targetText: target.Text, caret: target.SelectionStart);
        });

        await Assert.That(result.feedback).IsEqualTo(DragDropEffects.Move);
        await Assert.That(result.sourceText).IsEqualTo("hello ");
        await Assert.That(result.targetText).IsEqualTo(Dropped);
        await Assert.That(result.caret).IsEqualTo("aworld".Length);
    }

    /// <summary>Verifies holding Ctrl copies the text and leaves the source unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesSelectedTextWithControl()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = SourceText };
            var target = new TextBox { Text = TargetText };
            var scene = new Scene(source, target);
            Select(source, Word);
            _ = scene.Drag(CenterOf(source, "orld"), Scene.SecondX + CenterOf(target, DropBefore), copy: true);
            scene.Close();
            return (sourceText: source.Text, targetText: target.Text);
        });

        await Assert.That(result.sourceText).IsEqualTo(SourceText);
        await Assert.That(result.targetText).IsEqualTo(Dropped);
    }

    /// <summary>Verifies a move inside one text box is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovesTextInsideOneTextBoxAsOneUndoUnit()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = Letters };
            var scene = new Scene(source, new TextBox());
            Select(source, "ab");
            _ = scene.Drag(CenterOf(source, "b"), CenterOf(source, "ef"));
            var moved = source.Text;
            _ = source.Undo();
            var undone = source.Text;
            scene.Close();
            return (moved, undone);
        });

        await Assert.That(result.moved).IsEqualTo("cdabef");
        await Assert.That(result.undone).IsEqualTo(Letters);
    }

    /// <summary>Verifies dropping on the selection that is dragged changes nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DroppingOnTheDraggedSelectionChangesNothing()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = Letters };
            var scene = new Scene(source, new TextBox());
            Select(source, "bcde");
            _ = scene.Drag(CenterOf(source, "c"), CenterOf(source, "d"));
            scene.Close();
            return (text: source.Text, selected: source.SelectionLength);
        });

        await Assert.That(result.text).IsEqualTo(Letters);
        await Assert.That(result.selected).IsEqualTo(0);
    }

    /// <summary>Verifies a read-only text box can only be a copy source and refuses drops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyTextBoxesCopyOutAndRefuseDrops()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = SourceText };
            var target = new TextBox { Text = TargetText };
            var scene = new Scene(source, target);
            source.IsReadOnly = true;
            Select(source, Word);
            var copied = scene.Drag(CenterOf(source, "orld"), Scene.SecondX + CenterOf(target, DropBefore));
            var afterCopy = (sourceText: source.Text, targetText: target.Text);
            source.IsReadOnly = false;
            target.IsReadOnly = true;
            Select(source, RichText);
            var refused = scene.Drag(CenterOf(source, "ello"), Scene.SecondX + CenterOf(target, DropBefore));
            scene.Close();
            return (copied, afterCopy, refused, targetText: target.Text);
        });

        await Assert.That(result.copied).IsEqualTo(DragDropEffects.Copy);
        await Assert.That(result.afterCopy.sourceText).IsEqualTo(SourceText);
        await Assert.That(result.afterCopy.targetText).IsEqualTo(Dropped);
        await Assert.That(result.refused).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.targetText).IsEqualTo(Dropped);
    }

    /// <summary>Verifies pressing inside the selection keeps it while the pointer stays, and places the caret when the pointer is released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressInsideTheSelectionKeepsItUntilRelease()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = Letters };
            var scene = new Scene(source, new TextBox());
            Select(source, "bcde");
            var point = new Point(CenterOf(source, "c"), Scene.LineY);
            source.DispatchPointerPressed(point);
            var whilePressed = source.SelectionLength;
            source.DispatchPointerReleased(point);
            scene.Close();
            return (whilePressed, afterRelease: source.SelectionLength, caret: source.CaretIndex);
        });

        await Assert.That(result.whilePressed).IsEqualTo("bcde".Length);
        await Assert.That(result.afterRelease).IsEqualTo(0);
        await Assert.That(result.caret).IsEqualTo(Letters.IndexOf('c', StringComparison.Ordinal));
    }

    /// <summary>Verifies the copying event is raised for a drag and can cancel it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyingEventCancelsTheDrag()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var source = new TextBox { Text = SourceText };
            var scene = new Scene(source, new TextBox { Text = TargetText });
            var isDragDrop = false;
            DataObject.AddCopyingHandler(source, (_, e) =>
            {
                isDragDrop = e.IsDragDrop;
                e.CancelCommand();
            });
            Select(source, Word);
            var feedback = scene.Drag(CenterOf(source, "orld"), Scene.SecondX);
            scene.Close();
            return (isDragDrop, feedback, text: source.Text);
        });

        await Assert.That(result.isDragDrop).IsTrue();
        await Assert.That(result.feedback).IsEqualTo(DragDropEffects.None);
        await Assert.That(result.text).IsEqualTo(SourceText);
    }

    /// <summary>Verifies selected content moves from a rich text box into a text box and leaves the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovesRichContentIntoATextBox()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var run = new Run(SourceText);
            var rich = new RichTextBox(new FlowDocument(new Paragraph(run)));
            var target = new TextBox { Text = TargetText };
            var scene = new Scene(rich, target);
            rich.Selection.Select(run.ContentStart.GetPositionAtOffset(SourceText.IndexOf(Word, StringComparison.Ordinal))!, run.ContentEnd);
            var rect = rich.GetCharacterRect(SourceText.IndexOf("orld", StringComparison.Ordinal));
            _ = scene.Drag(rect.X + Scene.Nudge, Scene.SecondX + CenterOf(target, DropBefore));
            var remaining = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text.TrimEnd();
            scene.Close();
            return (remaining, targetText: target.Text);
        });

        await Assert.That(result.remaining).IsEqualTo(RichText);
        await Assert.That(result.targetText).IsEqualTo(Dropped);
    }

    /// <summary>Verifies that the drag of rich content asks the SettingData event for each format before the Copying event, as a copy does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RichDragRaisesSettingDataBeforeCopying()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var run = new Run(SourceText);
            var rich = new RichTextBox(new FlowDocument(new Paragraph(run)));
            var target = new TextBox { Text = TargetText };
            var scene = new Scene(rich, target);
            var events = new List<string>();
            DataObject.AddSettingDataHandler(rich, (_, e) => events.Add(e.Format));
            DataObject.AddCopyingHandler(rich, (_, e) => events.Add(e.IsDragDrop ? "drag" : "copy"));
            rich.Selection.Select(run.ContentStart.GetPositionAtOffset(SourceText.IndexOf(Word, StringComparison.Ordinal))!, run.ContentEnd);
            var rect = rich.GetCharacterRect(SourceText.IndexOf("orld", StringComparison.Ordinal));
            _ = scene.Drag(rect.X + Scene.Nudge, Scene.SecondX + CenterOf(target, DropBefore));
            scene.Close();
            return string.Join('|', events);
        });

        await Assert.That(result).IsEqualTo(string.Join('|', DataFormats.Text, DataFormats.UnicodeText, DataFormats.Rtf, DataFormats.Xaml, DataFormats.Html, "drag"));
    }

    /// <summary>Verifies text dropped into a rich text box is inserted and removed from the source, and the insertion is one undo unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovesTextIntoARichTextBoxAsOneUndoUnit()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var plain = new TextBox { Text = "abc def" };
            var rich = new RichTextBox(new FlowDocument(new Paragraph(new Run(RichText))));
            var scene = new Scene(plain, rich);
            Select(plain, "def");
            var rect = rich.GetCharacterRect("he".Length);
            _ = scene.Drag(CenterOf(plain, "ef"), Scene.SecondX + rect.X + Scene.Nudge);
            var text = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text.TrimEnd();
            var undone = rich.Undo();
            var restored = new TextRange(rich.Document.ContentStart, rich.Document.ContentEnd).Text.TrimEnd();
            scene.Close();
            return (text, plainText: plain.Text, undone, restored);
        });

        await Assert.That(result.text).IsEqualTo("hedefllo");
        await Assert.That(result.plainText).IsEqualTo("abc ");
        await Assert.That(result.undone).IsTrue();
        await Assert.That(result.restored).IsEqualTo(RichText);
    }

    /// <summary>Selects the first occurrence of a fragment of the text of a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="fragment">The fragment to select.</param>
    private static void Select(TextBox box, string fragment) => box.Select(box.Text.IndexOf(fragment, StringComparison.Ordinal), fragment.Length);

    /// <summary>Gets the horizontal position of the middle of the first character of a fragment of the text of a text box.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="fragment">The fragment whose first character is measured.</param>
    /// <returns>The position relative to the text box.</returns>
    private static double CenterOf(TextBox box, string fragment)
    {
        var rect = box.GetRectFromCharacterIndex(box.Text.IndexOf(fragment, StringComparison.Ordinal));
        return rect.X + (rect.Width / Halves);
    }

    /// <summary>Two editors side by side in a window.</summary>
    private sealed class Scene
    {
        /// <summary>The horizontal position of the editor on the right.</summary>
        internal const double SecondX = 300;

        /// <summary>The vertical position of the pointer inside the first line.</summary>
        internal const double LineY = 10;

        /// <summary>The distance inside a character at which the pointer points at it.</summary>
        internal const double Nudge = 1;

        /// <summary>The width of the editors.</summary>
        private const double EditorWidth = 240;

        /// <summary>The height of the editors.</summary>
        private const double EditorHeight = 40;

        /// <summary>The distance the pointer travels to start a drag.</summary>
        private const double StartDistance = 30;

        /// <summary>The number of editor heights the window is high.</summary>
        private const double WindowRows = 4;

        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        /// <param name="source">The editor on the left.</param>
        /// <param name="target">The editor on the right.</param>
        public Scene(FrameworkElement source, FrameworkElement target)
        {
            Source = source;
            source.Width = EditorWidth;
            source.Height = EditorHeight;
            target.Width = EditorWidth;
            target.Height = EditorHeight;
            var canvas = new Canvas();
            _ = canvas.Children.Add(source);
            _ = canvas.Children.Add(target);
            Canvas.SetLeft(target, SecondX);
            _window = new Window { Width = SecondX + EditorWidth + EditorWidth, Height = EditorHeight * WindowRows, Content = canvas };
            _window.Show();
        }

        /// <summary>Gets the editor on the left, where drags start.</summary>
        public FrameworkElement Source { get; }

        /// <summary>Presses the pointer on the source, drags it to a point and releases it.</summary>
        /// <param name="fromX">The horizontal position, relative to the source, where the drag starts.</param>
        /// <param name="toX">The horizontal position, relative to the source, where the pointer is released.</param>
        /// <param name="copy">Whether Ctrl is held when the pointer is released.</param>
        /// <returns>The last effect that was shown to the source before the drop.</returns>
        public DragDropEffects Drag(double fromX, double toX, bool copy = false)
        {
            var last = DragDropEffects.None;
            GiveFeedbackEventHandler feedback = (_, e) => last = e.Effects;
            Source.GiveFeedback += feedback;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var end = new Point(toX, LineY);
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, () => Source.DispatchPointerMoved(end));
            if (copy)
            {
                _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, static () => PressKey(Key.LeftCtrl, ModifierKeys.Control));
            }

            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, () => Source.DispatchPointerReleased(end));
            var start = new Point(fromX, LineY);
            Source.DispatchPointerPressed(start);
            Source.DispatchPointerMoved(new(start.X + StartDistance, start.Y));
            Source.GiveFeedback -= feedback;
            if (copy)
            {
                ReleaseKey(Key.LeftCtrl);
            }

            return last;
        }

        /// <summary>Closes the window.</summary>
        public void Close() => _window.Close();

        /// <summary>Sends a key press through the input manager.</summary>
        /// <param name="key">The key.</param>
        /// <param name="modifiers">The modifier keys that are held with it.</param>
        private static void PressKey(Key key, ModifierKeys modifiers) =>
            _ = InputManager.Current.ProcessInput(new KeyEventArgs(key, modifiers) { RoutedEvent = Keyboard.PreviewKeyDownEvent });

        /// <summary>Sends a key release through the input manager.</summary>
        /// <param name="key">The key.</param>
        private static void ReleaseKey(Key key) =>
            _ = InputManager.Current.ProcessInput(new KeyEventArgs(key) { RoutedEvent = Keyboard.PreviewKeyUpEvent });
    }
}
