// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;

namespace RPF.TextChangeBlockContract;

/// <summary>Verifies public change-block transactions without creating a native window.</summary>
public sealed class TextChangeBlockTests
{
    /// <summary>The selection event marker in native transcripts.</summary>
    private const string SelectionNotice = "selection";

    /// <summary>Both editors enforce a one-unit history bound across separate change transactions.</summary>
    /// <param name="rich">Whether to use the document editor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BoundedHistory(bool rich)
    {
        var observed = Observe(() =>
        {
            TextBoxBase box = rich ? new RichTextBox(new FlowDocument(new Paragraph(new Run("a")))) : new TextBox { Text = "a" };
            box.UndoLimit = 1;
            InitializeHistory(box);
            box.AppendText("b");
            box.AppendText("c");
            var undone = box.Undo();
            var restored = ReadText(box);
            return $"{undone}:{restored}|{box.Undo()}:{ReadText(box)}";
        });
        await Assert.That(observed).IsEqualTo("True:ab|False:ab");
    }

    /// <summary>Contiguous typing merges into its existing undo unit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypingMergeAction()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox();
            InitializeHistory(box);
            var actions = new List<string>();
            box.TextChanged += (_, args) => actions.Add(args.UndoAction.ToString());
            TypeText(box, "a");
            TypeText(box, "b");
            _ = box.Undo();
            return $"{box.Text}|{string.Join(',', actions)}";
        });
        await Assert.That(observed).IsEqualTo("|Create,Merge,Undo");
    }

    /// <summary>Appending preserves custom runs and formatting scopes and exits a hyperlink.</summary>
    /// <param name="kind">The final inline scope.</param>
    /// <param name="multiline">Whether the append splits a paragraph.</param>
    /// <param name="runText">The native final text in the existing run.</param>
    /// <param name="inlineCount">The native paragraph inline count.</param>
    /// <param name="lastType">The first inline type in the final paragraph.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("derived", false, "abcX", 1, "DerivedRun")]
    [Arguments("span", false, "abcX", 1, "Span")]
    [Arguments("hyperlink", false, "abc", 2, "Hyperlink")]
    [Arguments("derived", true, "abcg", 1, "DerivedRun")]
    [Arguments("span", true, "abcg", 1, "Span")]
    [Arguments("hyperlink", true, "abc", 2, "Run")]
    public async Task AppendRetainsFormattedScopes(string kind, bool multiline, string runText, int inlineCount, string lastType)
    {
        var observed = Observe(() =>
        {
            Run run = kind == "derived" ? new DerivedRun() : new Run();
#if !GENUINE_WPF
            RPF.TextElementSplitTypeRegistry.Register(typeof(DerivedRun));
#endif
            run.Text = "abc";
            Inline inline = kind switch { "span" => new Span(run), "hyperlink" => new Hyperlink(run), _ => run };
            var paragraph = new Paragraph(inline);
            var preceding = new Paragraph(new Run("before"));
            var document = new FlowDocument(preceding);
            document.Blocks.Add(paragraph);
            var box = new RichTextBox(document);
            InitializeHistory(box);
            box.BeginChange();
            box.AppendText(multiline ? "g\nQ" : "X");
            box.EndChange();
            var last = ((Paragraph)document.Blocks.LastBlock!).Inlines.FirstInline!.GetType().Name;
            var retained = ReferenceEquals(preceding, document.Blocks.FirstBlock) && ReferenceEquals(paragraph, preceding.NextBlock) && ReferenceEquals(inline, paragraph.Inlines.FirstInline);
            return $"{run.Text}|{paragraph.Inlines.Count}|{retained}|{last}|{ReadText(box)}";
        });
        var text = multiline ? "before\r\nabcg\r\nQ" : "before\r\nabcX";
        await Assert.That(observed).IsEqualTo($"{runText}|{inlineCount}|True|{lastType}|{text}");
    }

    /// <summary>A property callback assignment records its replacement in the grouped history.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantAssignedTextHistory()
    {
        var observed = Observe(static () =>
        {
            var box = new CallbackTextBox { Text = "a" };
            InitializeHistory(box);
            var events = new List<string>();
            box.Callback = () => box.Text = "z";
            var selectionEvents = 0;
            box.SelectionChanged += (_, _) => selectionEvents++;
            box.TextChanged += (_, args) =>
            {
                var spans = new List<string>();
                foreach (var change in args.Changes)
                {
                    spans.Add($"{change.Offset}:{change.AddedLength}:{change.RemovedLength}");
                }

                events.Add($"{args.UndoAction}[{string.Join(',', spans)}]");
            };
            box.BeginChange();
            box.AppendText("b");
            box.EndChange();
            var committed = box.Text;
            _ = box.Undo();
            var undone = box.Text;
            _ = box.Redo();
            return $"{committed}:{undone}:{box.Text}|{string.Join(',', events)}|{selectionEvents}";
        });
        await Assert.That(observed).IsEqualTo("z:a:z|Create[1:1:0],Undo[0:1:1],Redo[0:1:1]|3");
    }

    /// <summary>SelectedText publishes the final inserted selection rather than a collapsed caret.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedTextPublishesFinalSelection()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "abc" };
            box.SelectAll();
            var events = new List<string>();
            box.TextChanged += (_, _) => events.Add($"{box.SelectionStart}:{box.SelectionLength}:{box.Text}");
            box.SelectedText = "xy";
            return string.Join(',', events);
        });
        await Assert.That(observed).IsEqualTo("0:2:xy");
    }

    /// <summary>Explicit property replacement resets selection immediately while deferring its events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AssignedTextResetsSelection()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "abc" };
            box.Select(1, 1);
            var events = new List<string>();
            box.TextChanged += (_, _) => events.Add("text");
            box.SelectionChanged += (_, _) => events.Add(SelectionNotice);
            box.BeginChange();
            box.Text = "xyz";
            var inside = $"{box.SelectionStart}:{box.SelectionLength}:{events.Count}";
            box.EndChange();
            return $"{inside}|{box.SelectionStart}:{box.SelectionLength}|{string.Join(',', events)}";
        });
        await Assert.That(observed).IsEqualTo("0:0:0|0:0|text,selection");
    }

    /// <summary>A binding source can reenter the editor while the transaction is committed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantBindingSynchronization()
    {
        var observed = Observe(static () =>
        {
            var source = new TextSource { Value = "a" };
            var box = new TextBox();
            _ = BindingOperations.SetBinding(box, TextBox.TextProperty, new Binding(nameof(TextSource.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
            source.Changed = _ => box.AppendText("c");
            box.BeginChange();
            box.AppendText("b");
            box.EndChange();
            return $"{box.Text}:{source.Value}";
        });
        await Assert.That(observed).IsEqualTo("ab:ab");
    }

    /// <summary>Appending text preserves the existing selection and raises no selection event.</summary>
    /// <param name="rich">Whether to use the document editor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AppendPreservesSelection(bool rich)
    {
        var observed = Observe(() =>
        {
            TextBoxBase box = rich ? new RichTextBox(new FlowDocument(new Paragraph(new Run("abc")))) : new TextBox { Text = "abc" };
            InitializeHistory(box);
            if (box is TextBox plain)
            {
                plain.Select(1, 1);
            }
            else
            {
                const int selectedSymbol = 3;
                var document = (RichTextBox)box;
                var start = document.Document.ContentStart.GetPositionAtOffset(selectedSymbol)!;
                document.Selection.Select(start, start.GetPositionAtOffset(1)!);
            }

            var count = 0;
            box.SelectionChanged += (_, _) => count++;
            box.BeginChange();
            box.AppendText("X");
            box.EndChange();
            var selected = box is TextBox text ? text.SelectedText : ((RichTextBox)box).Selection.Text;
            return $"{ReadText(box)}|{selected}|{count}";
        });
        await Assert.That(observed).IsEqualTo("abcX|b|0");
    }

    /// <summary>History operations reject an open transaction without damaging its pending edit.</summary>
    /// <param name="rich">Whether to use the document editor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HistoryInsideChangeBlock(bool rich)
    {
        var observed = Observe(() =>
        {
            TextBoxBase box = rich ? new RichTextBox(new FlowDocument(new Paragraph(new Run("abc")))) : new TextBox { Text = "abc" };
            InitializeHistory(box);
            box.BeginChange();
            InsertAtStart(box, "X");
            var undoFailed = false;
            var redoFailed = false;
            try
            {
                _ = box.Undo();
            }
            catch (InvalidOperationException)
            {
                undoFailed = true;
            }

            try
            {
                _ = box.Redo();
            }
            catch (InvalidOperationException)
            {
                redoFailed = true;
            }

            box.EndChange();
            return $"{undoFailed}:{redoFailed}|{ReadText(box)}|{box.Undo()}:{ReadText(box)}";
        });
        await Assert.That(observed).IsEqualTo("True:False|Xabc|True:abc");
    }

    /// <summary>Direct assignments in a block respect the configured history bound.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectAssignmentUndoLimit()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "a", UndoLimit = 1 };
            InitializeHistory(box);
            box.AppendText("b");
            box.BeginChange();
            box.Text = "z";
            box.EndChange();
            var undo = box.Undo();
            var text = box.Text;
            return $"{undo}:{text}|{box.Undo()}:{box.Text}";
        });
        await Assert.That(observed).IsEqualTo("True:ab|False:ab");
    }

    /// <summary>Property callbacks may add content while the deferred property is synchronized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantPropertySynchronization()
    {
        var observed = Observe(static () =>
        {
            var box = new CallbackTextBox { Text = "a" };
            var events = new List<string>();
            box.Callback = () => box.AppendText("c");
            box.TextChanged += (_, _) => events.Add(box.Text);
            box.BeginChange();
            box.AppendText("b");
            box.EndChange();
            return $"{box.Text}|{string.Join(',', events)}";
        });
        await Assert.That(observed).IsEqualTo("abc|abc");
    }

    /// <summary>A property callback failure cannot leak notifications into the next empty block.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingPropertySynchronization()
    {
        var observed = Observe(static () =>
        {
            var box = new CallbackTextBox { Text = "a" };
            var events = 0;
            box.Callback = static () => throw new InvalidOperationException("property");
            box.TextChanged += (_, _) => events++;
            box.BeginChange();
            box.AppendText("b");
            var failed = false;
            try
            {
                box.EndChange();
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var before = events;
            box.BeginChange();
            box.EndChange();
            return $"{failed}|{box.Text}|{before}:{events}";
        });
        await Assert.That(observed).IsEqualTo("True|ab|0:0");
    }

    /// <summary>A callback edit followed by failure leaves subsequent edits synchronized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingReentrantPropertySynchronization()
    {
        var observed = Observe(static () =>
        {
            var box = new CallbackTextBox { Text = "a" };
            box.Callback = () =>
            {
                box.AppendText("c");
                throw new InvalidOperationException("property");
            };
            box.BeginChange();
            box.AppendText("b");
            var failed = false;
            try
            {
                box.EndChange();
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var published = box.Text;
            box.SelectAll();
            var content = box.SelectedText;
            box.AppendText("d");
            box.SelectAll();
            return $"{failed}|{published}:{content}|{box.Text}:{box.SelectedText}";
        });
        await Assert.That(observed).IsEqualTo("True|abc:abc|abcd:abcd");
    }

    /// <summary>Repeated callback failures preserve the edited content and original failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingRecoveryPropertySynchronization()
    {
        var observed = Observe(static () =>
        {
            var box = new CallbackTextBox { Text = "a" };
            box.Callback = () =>
            {
                box.CallbackText = "abc";
                box.Callback = () =>
                {
                    box.AppendText("d");
                    throw new InvalidOperationException("second");
                };
                box.AppendText("c");
                throw new InvalidOperationException("first");
            };
            box.BeginChange();
            box.AppendText("b");
            var failure = string.Empty;
            try
            {
                box.EndChange();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            var published = box.Text;
            box.SelectAll();
            var content = box.SelectedText;
            box.AppendText("e");
            box.SelectAll();
            return $"{failure}|{published}:{content}|{box.Text}:{box.SelectedText}";
        });
        await Assert.That(observed).IsEqualTo("first|abc:abc|abce:abce");
    }

    /// <summary>Text change spans retain the actual edits and reverse with their undo unit.</summary>
    /// <param name="rich">Whether to observe the document editor.</param>
    /// <param name="scenario">The edit sequence.</param>
    /// <param name="expected">The native event transcript.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "append", "Create[6:3:0]|Undo[6:0:3]|Redo[6:3:0]")]
    [Arguments(false, "separated", "Create[1:1:1,4:1:1]|Undo[1:1:1,4:1:1]|Redo[1:1:1,4:1:1]")]
    [Arguments(false, "replace", "Create[1:1:1]|Undo[1:1:1]|Redo[1:1:1]")]
    [Arguments(false, "cancel", "Create[1:1:1]|Undo[1:1:1]|Redo[1:1:1]")]
    [Arguments(false, "direct", "Create[0:1:6]|Undo[0:6:1]|Redo[0:1:6]")]
    [Arguments(true, "append", "Create[8:3:0]|Undo[8:0:3]|Redo[8:3:0]")]
    [Arguments(true, "separated", "Create[3:1:1,6:1:1]|Undo[3:1:1,6:1:1]|Redo[3:1:1,6:1:1]")]
    [Arguments(true, "replace", "Create[3:1:1]|Undo[3:1:1]|Redo[3:1:1]")]
    [Arguments(true, "cancel", "Create[3:1:1]|Undo[3:1:1]|Redo[3:1:1]")]
    [Arguments(false, "insert-erase", "Create[]|Undo[]|Redo[]")]
    [Arguments(false, "delete-left", "Create[1:0:2,2:1:1]|Undo[1:2:0,4:1:1]|Redo[1:0:2,2:1:1]")]
    [Arguments(false, "insert-delete-part", "Create[2:1:0]|Undo[2:0:1]|Redo[2:1:0]")]
    [Arguments(false, "delete-insert-left", "Create[1:2:0,5:0:2]|Undo[1:0:2,3:2:0]|Redo[1:2:0,5:0:2]")]
    [Arguments(false, "overlap", "Create[1:5:4]|Undo[1:4:5]|Redo[1:5:4]")]
    [Arguments(false, "adjacent-reverse", "Create[2:2:2]|Undo[2:2:2]|Redo[2:2:2]")]
    [Arguments(false, "delete-insert", "Create[2:2:2]|Undo[2:2:2]|Redo[2:2:2]")]
    [Arguments(true, "insert-erase", "Create[]|Undo[]|Redo[]")]
    [Arguments(true, "delete-left", "Create[3:0:2,4:1:1]|Undo[3:2:0,6:1:1]|Redo[3:0:2,4:1:1]")]
    [Arguments(true, "insert-delete-part", "Create[4:1:0]|Undo[4:0:1]|Redo[4:1:0]")]
    [Arguments(true, "delete-insert-left", "Create[3:2:0,7:0:2]|Undo[3:0:2,5:2:0]|Redo[3:2:0,7:0:2]")]
    [Arguments(true, "overlap", "Create[3:5:4]|Undo[3:4:5]|Redo[3:5:4]")]
    [Arguments(true, "adjacent-reverse", "Create[4:2:2]|Undo[4:2:2]|Redo[4:2:2]")]
    [Arguments(true, "delete-insert", "Create[4:2:2]|Undo[4:2:2]|Redo[4:2:2]")]
    [Arguments(false, "multiline", "Create[6:5:0]|Undo[6:0:5]|Redo[6:5:0]")]
    [Arguments(true, "multiline", "Create[0:1:1,8:1:0,10:8:1]|Undo[0:1:1,8:0:1,9:1:8]|Redo[0:1:1,8:1:0,10:8:1]")]
    public async Task TextChangeSpans(bool rich, string scenario, string expected)
    {
        var observed = Observe(() => ObserveTextSpans(rich, scenario));
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>Property-changed bindings receive the text once the transaction closes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BindingSynchronization()
    {
        var observed = Observe(static () =>
        {
            var source = new TextSource { Value = "a" };
            var box = new TextBox();
            _ = BindingOperations.SetBinding(box, TextBox.TextProperty, new Binding(nameof(TextSource.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
            box.BeginChange();
            box.AppendText("b");
            var inside = $"{box.Text}:{source.Value}";
            box.EndChange();
            return $"{inside}|{box.Text}:{source.Value}";
        });
        await Assert.That(observed).IsEqualTo("a:a|ab:ab");
    }

    /// <summary>Assigning the current dependency property value retains pending editor changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameValueAssignmentRetainsPendingContent()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "a" };
            box.BeginChange();
            box.AppendText("b");
            box.Text = "a";
            box.EndChange();
            return box.Text;
        });
        await Assert.That(observed).IsEqualTo("ab");
    }

    /// <summary>Both editors defer events and record one undo unit for nested edits.</summary>
    /// <param name="rich">Whether to use the document editor.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NestedUndoTransaction(bool rich)
    {
        var observed = Observe(() =>
        {
            TextBoxBase box = rich ? new RichTextBox(new FlowDocument(new Paragraph(new Run("abc")))) : new TextBox { Text = "abc" };
            InitializeHistory(box);
            var events = new List<string>();
            box.TextChanged += (_, _) => events.Add("text");
            box.SelectionChanged += (_, _) => events.Add(SelectionNotice);
            box.BeginChange();
            InsertAtStart(box, "X");
            box.BeginChange();
            InsertAtStart(box, "Y");
            box.EndChange();
            var inside = events.Count;
            box.EndChange();
            var committed = ReadText(box);
            var transcript = string.Join(',', events);
            var undone = box.Undo();
            var original = ReadText(box);
            var redone = box.Redo();
            return $"{inside}|{transcript}|{committed}|{undone}:{original}|{redone}:{ReadText(box)}";
        });
        await Assert.That(observed).IsEqualTo("0|text,selection|YXabc|True:abc|True:YXabc");
    }

    /// <summary>Nested content edits publish only when the outer transaction closes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedTextPropertySynchronization()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "a" };
            var events = new List<string>();
            box.TextChanged += (_, _) => events.Add($"text:{box.Text}");
            box.SelectionChanged += (_, _) => events.Add(SelectionNotice);
            box.BeginChange();
            box.AppendText("b");
            var first = box.Text;
            box.BeginChange();
            box.AppendText("c");
            box.EndChange();
            var inside = events.Count;
            box.EndChange();
            return $"{first}|{inside}|{box.Text}|{string.Join(',', events)}";
        });
        await Assert.That(observed).IsEqualTo("a|0|abc|text:abc");
    }

    /// <summary>A handler may synchronously edit the text of the closed transaction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantTextHandler()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "a" };
            var events = new List<string>();
            box.TextChanged += (_, _) =>
            {
                events.Add(box.Text);
                if (events.Count != 1)
                {
                    return;
                }

                box.AppendText("!");
            };
            box.BeginChange();
            box.AppendText("b");
            box.EndChange();
            return $"{box.Text}|{string.Join(',', events)}";
        });
        await Assert.That(observed).IsEqualTo("ab!|ab,ab!");
    }

    /// <summary>A throwing handler leaves the transaction closed and later edits usable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingTextHandler()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "a" };
            TextChangedEventHandler handler = static (_, _) => throw new InvalidOperationException("handler");
            box.TextChanged += handler;
            box.BeginChange();
            box.AppendText("b");
            var first = string.Empty;
            try
            {
                box.EndChange();
            }
            catch (InvalidOperationException exception)
            {
                first = exception.Message;
            }

            box.TextChanged -= handler;
            var closed = false;
            try
            {
                box.EndChange();
            }
            catch (InvalidOperationException)
            {
                closed = true;
            }

            box.AppendText("c");
            return $"{first}|{closed}|{box.Text}";
        });
        await Assert.That(observed).IsEqualTo("handler|True|abc");
    }

    /// <summary>Selection changes are deferred and coalesced.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectionNotification()
    {
        var observed = Observe(static () =>
        {
            var box = new TextBox { Text = "abc" };
            const int finalCaret = 2;
            var count = 0;
            box.SelectionChanged += (_, _) => count++;
            box.BeginChange();
            box.Select(1, 1);
            box.BeginChange();
            box.Select(finalCaret, 0);
            box.EndChange();
            var inside = count;
            box.EndChange();
            return $"{inside}|{count}|{box.SelectionStart}:{box.SelectionLength}";
        });
        await Assert.That(observed).IsEqualTo("0|1|2:0");
    }

    /// <summary>Dispatches committed text through the editor's input route.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The committed characters.</param>
    private static void TypeText(TextBox box, string text)
    {
#if GENUINE_WPF
        var composition = new System.Windows.Input.TextComposition(System.Windows.Input.InputManager.Current, box, text);
        box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, composition)
        {
            RoutedEvent = System.Windows.Input.TextCompositionManager.TextInputEvent,
        });
#else
        box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs(text) { RoutedEvent = System.Windows.UIElement.TextInputEvent });
#endif
    }

    /// <summary>Captures spans through a commit, undo, and redo.</summary>
    /// <param name="rich">Whether to use the document editor.</param>
    /// <param name="scenario">The edit pattern.</param>
    /// <returns>The native event transcript.</returns>
    private static string ObserveTextSpans(bool rich, string scenario)
    {
        const int lastReplacement = 4;
        TextBoxBase box = rich ? new RichTextBox(new FlowDocument(new Paragraph(new Run("abcdef")))) : new TextBox { Text = "abcdef" };
        InitializeHistory(box);
        var events = new List<string>();
        box.TextChanged += (_, args) =>
        {
            var changes = new List<string>();
            foreach (var change in args.Changes)
            {
                changes.Add($"{change.Offset}:{change.AddedLength}:{change.RemovedLength}");
            }

            events.Add($"{args.UndoAction}[{string.Join(',', changes)}]");
        };
        box.BeginChange();
        if (scenario is "append" or "multiline")
        {
            box.AppendText(scenario == "multiline" ? "g\nQ" : "g");
            box.AppendText("hi");
        }
        else if (scenario == "direct")
        {
            ((TextBox)box).Text = "xyz";
            ((TextBox)box).Text = "q";
        }
        else if (!ApplyVariedScenario(box, scenario))
        {
            ReplaceSpan(box, 1, "X");
            ReplaceSpan(box, scenario == "separated" ? lastReplacement : 1, scenario == "cancel" ? "b" : "Y");
        }

        box.EndChange();
        _ = box.Undo();
        _ = box.Redo();
        return string.Join('|', events);
    }

    /// <summary>Applies varied insertion, deletion, overlap, and adjacency patterns.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="scenario">The edit pattern.</param>
    /// <returns>Whether a varied scenario matched.</returns>
    private static bool ApplyVariedScenario(TextBoxBase box, string scenario)
    {
        const int second = 2;
        const int third = 3;
        const int fourth = 4;
        SpanEdit[]? edits = scenario switch
        {
            "insert-erase" => [new(second, 0, "XYZ"), new(second, third, string.Empty)],
            "delete-left" => [new(fourth, 1, "X"), new(1, second, string.Empty)],
            "insert-delete-part" => [new(second, 0, "XYZ"), new(third, second, string.Empty)],
            "delete-insert-left" => [new(third, second, string.Empty), new(1, 0, "XY")],
            "overlap" => [new(1, third, "XY"), new(second, second, "ZQRS")],
            "adjacent-reverse" => [new(third, 1, "X"), new(second, 1, "Y")],
            "delete-insert" => [new(second, second, string.Empty), new(second, 0, "cd")],
            _ => null,
        };
        if (edits is null)
        {
            return false;
        }

        foreach (var edit in edits)
        {
            ReplaceSpan(box, edit.Offset, edit.Value, edit.Count);
        }

        return true;
    }

    /// <summary>Replaces one character in an initialized single-run editor.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="offset">The character position.</param>
    /// <param name="value">The replacement.</param>
    /// <param name="count">The number of characters to replace.</param>
    private static void ReplaceSpan(TextBoxBase box, int offset, string value, int count = 1)
    {
        if (box is TextBox plain)
        {
            plain.Select(offset, count);
            plain.SelectedText = value;
            return;
        }

        const int contentEdges = 2;
        var rich = (RichTextBox)box;
        var start = rich.Document.ContentStart.GetPositionAtOffset(offset + contentEdges)!;
        rich.Selection.Select(start, start.GetPositionAtOffset(count)!);
        rich.Selection.Text = value;
    }

    /// <summary>Creates an editor view without opening a native window.</summary>
    /// <param name="box">The editor.</param>
    private static void InitializeHistory(TextBoxBase box)
    {
#if GENUINE_WPF
        const double width = 300;
        const double height = 100;
        box.Template = new(box.GetType()) { VisualTree = new(typeof(ScrollViewer), "PART_ContentHost") };
        _ = box.ApplyTemplate();
        box.Measure(new(width, height));
        box.Arrange(new(0, 0, width, height));
        box.UpdateLayout();
#else
        box.VerifyAccess();
#endif
    }

    /// <summary>Inserts text through the public editor selection.</summary>
    /// <param name="box">The editor.</param>
    /// <param name="text">The inserted text.</param>
    private static void InsertAtStart(TextBoxBase box, string text)
    {
        if (box is TextBox plain)
        {
            plain.Select(0, 0);
            plain.SelectedText = text;
            return;
        }

        var rich = (RichTextBox)box;
        rich.Selection.Select(rich.Document.ContentStart, rich.Document.ContentStart);
        rich.Selection.Text = text;
    }

    /// <summary>Reads the plain content of either editor.</summary>
    /// <param name="box">The editor.</param>
    /// <returns>The content without a terminal document paragraph break.</returns>
    private static string ReadText(TextBoxBase box) =>
        box is TextBox plain ? plain.Text : new TextRange(((RichTextBox)box).Document.ContentStart, ((RichTextBox)box).Document.ContentEnd).Text.TrimEnd('\r', '\n');

    /// <summary>Runs one observation on the platform's editor thread.</summary>
    /// <param name="action">The observation.</param>
    /// <returns>The observed transcript.</returns>
    private static string Observe(Func<string> action)
    {
        string? observed = null;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                observed = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return observed!;
    }

    /// <summary>Describes one edit in a varied native transaction.</summary>
    /// <param name="Offset">The character position.</param>
    /// <param name="Count">The removed length.</param>
    /// <param name="Value">The inserted text.</param>
    private readonly record struct SpanEdit(int Offset, int Count, string Value);

    /// <summary>Exposes a binding source for transaction observations.</summary>
    public sealed class TextSource
    {
        /// <summary>Gets or sets a one-time source assignment callback.</summary>
        public Action<string>? Changed { get; set; }

        /// <summary>Gets or sets the bound content.</summary>
        public string Value
        {
            get => field;
            set
            {
                field = value;
                var changed = Changed;
                Changed = null;
                changed?.Invoke(value);
            }
        } = string.Empty;
    }

    /// <summary>Exercises the retained public Run subclass contract.</summary>
    public sealed class DerivedRun : Run;

    /// <summary>Invokes one callback while its edited property is synchronized.</summary>
    public sealed class CallbackTextBox : TextBox
    {
        /// <summary>Gets or sets the callback to invoke once.</summary>
        public Action? Callback { get; set; }

        /// <summary>Gets or sets the property value that invokes the callback.</summary>
        public string CallbackText { get; set; } = "ab";

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != TextProperty || !Equals(e.NewValue, CallbackText))
            {
                return;
            }

            var callback = Callback;
            Callback = null;
            callback?.Invoke();
        }
    }
}
