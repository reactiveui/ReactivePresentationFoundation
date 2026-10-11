// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;
using ObjCRuntime;

namespace RPF.Platform.MacOS;

/// <summary>The content view of a window, which answers the <c>NSTextInputClient</c> protocol from the state of the window so that the input methods of macOS can compose text.</summary>
[Register("RpfContentView")]
[Adopts("NSTextInputClient")]
internal sealed partial class MacContentView : NSView
{
    /// <summary>The name of the attribute that holds the underline style of marked text.</summary>
    private const string UnderlineAttribute = "NSUnderline";

    /// <summary>The attribute names that the marked text of this view may carry.</summary>
    private readonly string[] _markedAttributes = [UnderlineAttribute];

    /// <summary>Stores the state that the protocol methods read and write.</summary>
    private readonly MacTextInputState _state;

    /// <summary>Stores the function that converts a rectangle in client pixels to screen coordinates.</summary>
    private readonly Func<MacTextInputState, CGRect> _screenRectangle;

    /// <summary>Initializes a new instance of the <see cref="MacContentView"/> class.</summary>
    /// <param name="frame">The frame of the view.</param>
    /// <param name="state">The state that the protocol methods read and write.</param>
    /// <param name="screenRectangle">The function that converts the caret rectangle of the state to screen coordinates.</param>
    internal MacContentView(CGRect frame, MacTextInputState state, Func<MacTextInputState, CGRect> screenRectangle)
        : base(frame)
    {
        _state = state;
        _screenRectangle = screenRectangle;
    }

    /// <inheritdoc />
    public override bool AcceptsFirstResponder() => true;

    /// <summary>Gives a key event to the input method of the view.</summary>
    /// <param name="nativeEvent">The key event.</param>
    /// <returns>Whether the input method took the event.</returns>
    internal bool HandleKey(NSEvent nativeEvent) => InputContext?.HandleEvent(nativeEvent) ?? false;

    /// <summary>Starts the input method of the view, so that it takes key events.</summary>
    internal void ActivateInput() => InputContext?.Activate();

    /// <summary>Stops the input method of the view.</summary>
    internal void DeactivateInput() => InputContext?.Deactivate();

    /// <summary>Makes the input method drop its marked text without telling the view.</summary>
    internal void DiscardInput() => InputContext?.DiscardMarkedText();

    /// <summary>Tells the input method that the caret rectangle moved.</summary>
    internal void InvalidateCaret() => InputContext?.InvalidateCharacterCoordinates();

    /// <summary>Handles <c>insertText:replacementRange:</c>.</summary>
    /// <param name="text">The inserted string or attributed string.</param>
    /// <param name="replacementRange">The range that the text replaces.</param>
    [Export("insertText:replacementRange:")]
    internal void InsertText(NSObject text, NSRange replacementRange) =>
        _state.InsertText(PlainText(text), (long)replacementRange.Location, (long)replacementRange.Length);

    /// <summary>Handles <c>setMarkedText:selectedRange:replacementRange:</c>.</summary>
    /// <param name="text">The marked string or attributed string.</param>
    /// <param name="selectedRange">The selection inside the marked text.</param>
    /// <param name="replacementRange">The range that the marked text replaces.</param>
    [Export("setMarkedText:selectedRange:replacementRange:")]
    internal void SetMarkedText(NSObject text, NSRange selectedRange, NSRange replacementRange) =>
        _state.SetMarkedText(
            PlainText(text),
            (long)selectedRange.Location,
            (long)selectedRange.Length,
            (long)replacementRange.Location,
            (long)replacementRange.Length,
            ClauseRuns(text as NSAttributedString));

    /// <summary>Handles <c>unmarkText</c>.</summary>
    [Export("unmarkText")]
    internal void UnmarkText() => _state.UnmarkText();

    /// <summary>Handles <c>doCommandBySelector:</c>.</summary>
    /// <param name="selector">The command.</param>
    [Export("doCommandBySelector:")]
    internal void DoCommandBySelector(ObjCRuntime.Selector selector) => _state.NoteCommand();

    /// <summary>Handles <c>hasMarkedText</c>.</summary>
    /// <returns>Whether marked text is shown.</returns>
    [Export("hasMarkedText")]
    internal bool HasMarkedText() => _state.HasMarkedText;

    /// <summary>Handles <c>markedRange</c>.</summary>
    /// <returns>The range of the marked text, or <c>NSNotFound</c> for its location.</returns>
    [Export("markedRange")]
    internal NSRange MarkedRange() => new((nint)_state.MarkedRange.Location, (nint)_state.MarkedRange.Length);

    /// <summary>Handles <c>selectedRange</c>.</summary>
    /// <returns>The selected range.</returns>
    [Export("selectedRange")]
    internal NSRange SelectedRange() => new((nint)_state.SelectedRange.Location, (nint)_state.SelectedRange.Length);

    /// <summary>Handles <c>validAttributesForMarkedText</c>.</summary>
    /// <returns>The attribute names that marked text may carry.</returns>
    [Export("validAttributesForMarkedText")]
    internal NSArray ValidAttributesForMarkedText() => NSArray.FromStrings(_markedAttributes);

    /// <summary>Handles <c>attributedSubstringForProposedRange:actualRange:</c>.</summary>
    /// <param name="range">The proposed range.</param>
    /// <param name="actualRange">A pointer that receives the range that the text covers, or zero.</param>
    /// <returns>The text of the range, or null.</returns>
    [Export("attributedSubstringForProposedRange:actualRange:")]
    internal NSAttributedString? AttributedSubstring(NSRange range, IntPtr actualRange)
    {
        var text = _state.Substring((long)range.Location, (long)range.Length, out var start, out var length);
        if (actualRange != IntPtr.Zero)
        {
            Marshal.StructureToPtr(new NSRange((nint)start, (nint)length), actualRange, false);
        }

        return text is null ? null : new NSAttributedString(text);
    }

    /// <summary>Handles <c>firstRectForCharacterRange:actualRange:</c>.</summary>
    /// <param name="range">The character range.</param>
    /// <param name="actualRange">A pointer that receives the range that the rectangle covers, or zero.</param>
    /// <returns>The rectangle of the caret in screen coordinates.</returns>
    [Export("firstRectForCharacterRange:actualRange:")]
    internal CGRect FirstRect(NSRange range, IntPtr actualRange)
    {
        if (actualRange != IntPtr.Zero)
        {
            Marshal.StructureToPtr(range, actualRange, false);
        }

        return _screenRectangle(_state);
    }

    /// <summary>Handles <c>characterIndexForPoint:</c>.</summary>
    /// <param name="point">The point in screen coordinates.</param>
    /// <returns>The start of the marked text, or <c>NSNotFound</c> when there is none, because the view has no other text of its own.</returns>
    [Export("characterIndexForPoint:")]
    internal nuint CharacterIndexForPoint(CGPoint point) => (nuint)_state.CharacterIndexAt();

    /// <summary>Gets the plain text of a string or an attributed string.</summary>
    /// <param name="text">The object that the input method passed.</param>
    /// <returns>The text.</returns>
    private static string PlainText(NSObject text) => (text is NSAttributedString attributed ? attributed.Value : text.ToString()) ?? string.Empty;

    /// <summary>Groups the underline attribute of marked text into clauses of one style.</summary>
    /// <param name="text">The marked text, or null when it has no attributes.</param>
    /// <returns>The clauses, or null when the text has no attributes.</returns>
    private static List<ImePreeditRun>? ClauseRuns(NSAttributedString? text)
    {
        if (text is null || text.Length == 0)
        {
            return null;
        }

        List<ImePreeditRun> runs = [];
        text.EnumerateAttributes(
            new(0, text.Length),
            NSAttributedStringEnumeration.None,
            (NSDictionary attributes, NSRange range, ref bool stop) =>
            {
                var underline = attributes[new NSString(UnderlineAttribute)] is NSNumber number ? number.Int32Value : 0;
                runs.Add(new((int)range.Location, (int)range.Length, MacTextInputState.StyleOf(underline)));
            });
        return runs;
    }
}
