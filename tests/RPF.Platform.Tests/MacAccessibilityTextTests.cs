// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the text attributes of NSAccessibility: the number of characters, the selected range, the text of a range and the lines.</summary>
public sealed class MacAccessibilityTextTests
{
    /// <summary>The text of the node: two lines.</summary>
    private const string Text = "Hello\nworld";

    /// <summary>The length of the first line including its line feed.</summary>
    private const int FirstLineLength = 6;

    /// <summary>The caret offset inside the second line.</summary>
    private const int CaretInSecondLine = 8;

    /// <summary>The first offset of a selection.</summary>
    private const int SelectionStart = 2;

    /// <summary>The offset after a selection.</summary>
    private const int SelectionEnd = 5;

    /// <summary>The number of characters of a range that runs past the end.</summary>
    private const int TooLong = 100;

    /// <summary>The number of code units of Text.</summary>
    private const int TextLength = 11;

    /// <summary>A line number past the last line.</summary>
    private const int PastLastLine = 2;

    /// <summary>The index of the low surrogate of the pair in the surrogate test.</summary>
    private const int LowSurrogateIndex = 2;

    /// <summary>The length in code units of a surrogate pair.</summary>
    private const long PairLength = 2;

    /// <summary>The node table of the test.</summary>
    private readonly NodeStore _store = MacAccessibilityNodes.Create();

    /// <summary>The text node of the test.</summary>
    private int _edit;

    /// <summary>Makes an edit node with two lines of text and the caret in the second line.</summary>
    [Before(Test)]
    public void BuildEdit()
    {
        _edit = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Edit, "edit");
        MacAccessibilityNodes.MakeText(_store, _edit, Text, CaretInSecondLine, 0, 0);
    }

    /// <summary>The number of characters is the length of the text, and an element without text has none.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumberOfCharactersIsTheTextLength()
    {
        var plain = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Pane, "p");
        await Assert.That(MacAccessibilityText.NumberOfCharacters(_store, _edit)).IsEqualTo(TextLength);
        await Assert.That(MacAccessibilityText.NumberOfCharacters(_store, plain)).IsEqualTo(0);
        await Assert.That(MacAccessibilityText.HasText(_store, _edit)).IsTrue();
        await Assert.That(MacAccessibilityText.HasText(_store, plain)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(_store, plain, MacAccessibilitySelectors.NumberOfCharacters)).IsFalse();
        await Assert.That(MacAccessibilitySelectors.IsAllowed(_store, _edit, MacAccessibilitySelectors.StringForRange)).IsTrue();
    }

    /// <summary>Without a selection the selected range is empty at the caret; with one it covers the selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectedRangeIsTheSelectionOrTheCaret()
    {
        await Assert.That(MacAccessibilityText.SelectedRange(_store, _edit)).IsEqualTo((CaretInSecondLine, 0));
        _store.At(_edit).SelectionStart = SelectionStart;
        _store.At(_edit).SelectionEnd = SelectionEnd;
        await Assert.That(MacAccessibilityText.SelectedRange(_store, _edit)).IsEqualTo((SelectionStart, SelectionEnd - SelectionStart));
        await Assert.That(MacAccessibilityText.SelectedText(_store, _edit)).IsEqualTo("llo");
        _store.At(_edit).SelectionStart = 0;
        _store.At(_edit).SelectionEnd = 0;
        _store.At(_edit).Caret = -1;
        await Assert.That(MacAccessibilityText.SelectedRange(_store, _edit)).IsEqualTo((TextLength, 0));
    }

    /// <summary>The text of a range is cut at the end, and a range that starts past the end has no text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StringForRangeIsCutAtTheEnd()
    {
        await Assert.That(MacAccessibilityText.StringForRange(_store, _edit, 0, FirstLineLength)).IsEqualTo("Hello\n");
        await Assert.That(MacAccessibilityText.StringForRange(_store, _edit, FirstLineLength, TooLong)).IsEqualTo("world");
        await Assert.That(MacAccessibilityText.StringForRange(_store, _edit, TextLength, 1)).IsEqualTo(string.Empty);
        await Assert.That(MacAccessibilityText.StringForRange(_store, _edit, TextLength + 1, 1)).IsNull();
        await Assert.That(MacAccessibilityText.StringForRange(_store, _edit, -1, 1)).IsNull();
    }

    /// <summary>The caret line and the range of a line count line feeds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinesAreCountedByLineFeeds()
    {
        await Assert.That(MacAccessibilityText.InsertionPointLine(_store, _edit)).IsEqualTo(1);
        await Assert.That(MacAccessibilityText.LineForIndex(_store, _edit, 0)).IsEqualTo(0);
        await Assert.That(MacAccessibilityText.RangeForLine(_store, _edit, 0)).IsEqualTo((0L, (long)FirstLineLength));
        await Assert.That(MacAccessibilityText.RangeForLine(_store, _edit, 1)).IsEqualTo(((long)FirstLineLength, (long)(TextLength - FirstLineLength)));
        await Assert.That(MacAccessibilityText.RangeForLine(_store, _edit, PastLastLine).Location).IsEqualTo(MacAccessibilityText.NotFound);
        await Assert.That(MacAccessibilityText.VisibleRange(_store, _edit)).IsEqualTo((0L, (long)TextLength));
    }

    /// <summary>The range of an index is one code unit, two for a surrogate pair from either half.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RangeForIndexKeepsSurrogatePairsTogether()
    {
        MacAccessibilityNodes.MakeText(_store, _edit, "a\U0001F600b", 0, 0, 0);
        await Assert.That(MacAccessibilityText.RangeForIndex(_store, _edit, 0)).IsEqualTo((0L, 1L));
        await Assert.That(MacAccessibilityText.RangeForIndex(_store, _edit, 1)).IsEqualTo((1L, PairLength));
        await Assert.That(MacAccessibilityText.RangeForIndex(_store, _edit, LowSurrogateIndex)).IsEqualTo((1L, PairLength));
        await Assert.That(MacAccessibilityText.RangeForIndex(_store, _edit, TextLength).Location).IsEqualTo(MacAccessibilityText.NotFound);
    }

    /// <summary>Selecting a range asks the mirror to select it, cut to the text, and setting the value replaces the text of an editable element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SettingTheSelectionAndTheTextMakesRequests()
    {
        var requests = new List<string>();
        var recorder = new TextRecorder(requests);
        await Assert.That(MacAccessibilityText.SetSelectedRange(_store, recorder, _edit, SelectionStart, TooLong)).IsTrue();
        await Assert.That(MacAccessibilityText.SetSelectedRange(_store, recorder, _edit, -1, 1)).IsFalse();
        await Assert.That(MacAccessibilityText.SetText(_store, recorder, _edit, "x")).IsTrue();
        var plain = MacAccessibilityNodes.Add(_store, NodeStore.RootSlot, AutomationControlType.Pane, "p");
        await Assert.That(MacAccessibilityText.SetText(_store, recorder, plain, "x")).IsFalse();
        await Assert.That(requests).IsEquivalentTo([$"selection:{SelectionStart}:{TextLength}", "text:x"]);
    }

    /// <summary>Records the selection and text requests.</summary>
    /// <param name="calls">The list that receives the requests.</param>
    private sealed class TextRecorder(List<string> calls) : IMacAccessibilityRequests
    {
        /// <inheritdoc/>
        public bool DoAction(int slot, int index) => false;

        /// <inheritdoc/>
        public bool SetValue(int slot, double value) => false;

        /// <inheritdoc/>
        public bool GrabFocus(int slot) => false;

        /// <inheritdoc/>
        public bool SetSelection(int slot, int start, int end)
        {
            calls.Add($"selection:{start}:{end}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetText(int slot, string text)
        {
            calls.Add($"text:{text}");
            return true;
        }

        /// <inheritdoc/>
        public bool SetChildSelected(int slot, bool selected) => false;
    }
}
