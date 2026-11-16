// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Correlates physical keyboard transitions with separately committed text.</content>
public sealed partial class ServoBrowserBackend
{
    /// <summary>The identifiers of currently held physical keys.</summary>
    private readonly Dictionary<string, (ulong Id, string Key)> _textKeyStrokes = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The next unique keyboard stroke identifier.</summary>
    private ulong _nextTextStroke;

    /// <summary>The outstanding stroke waiting for its committed text.</summary>
    private ulong _pendingTextStroke;

    /// <summary>The navigation generation owning the input correlation.</summary>
    private long _textNavigationGeneration;

    /// <inheritdoc/>
    public bool SendKey(RPF.Presentation.BrowserKeyEvent input)
    {
        VerifyAccess();
        if (_session.RefreshPopupClosure())
        {
            return false;
        }

        SynchronizeTextGeneration();
        var key = MapKey(input.Key, input.Modifiers);
        if (key.Code.Length == 0)
        {
            return false;
        }

        var logicalKey = input.LogicalKey ?? key.Key;
        var modifiers = MapModifiers(input.Modifiers);
        if (input.IsPressed)
        {
            checked
            {
                ++_nextTextStroke;
            }

            var newStroke = _nextTextStroke;
            _session.KeyboardForText(true, logicalKey, key.Code, modifiers, key.Location, input.IsRepeat, newStroke);
            _textKeyStrokes[key.Code] = (newStroke, logicalKey);
            _pendingTextStroke = newStroke;
        }
        else if (_textKeyStrokes.Remove(key.Code, out var stroke))
        {
            _session.KeyboardForText(false, input.LogicalKey ?? stroke.Key, key.Code, modifiers, key.Location, input.IsRepeat, stroke.Id);
            if (_pendingTextStroke == stroke.Id)
            {
                _pendingTextStroke = 0;
            }
        }
        else
        {
            _session.Keyboard(false, logicalKey, key.Code, modifiers, key.Location, input.IsRepeat, false);
        }

        return true;
    }

    /// <inheritdoc/>
    public bool SendText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        VerifyAccess();
        if (_session.RefreshPopupClosure())
        {
            return false;
        }

        if (text.Length == 0)
        {
            return false;
        }

        SynchronizeTextGeneration();
        var stroke = _pendingTextStroke;
        _pendingTextStroke = 0;
        _session.CommitText(text, stroke);
        return true;
    }

    /// <summary>Clears stale correlations when frontend navigation advances.</summary>
    private void SynchronizeTextGeneration()
    {
        if (_textNavigationGeneration == _navigationGeneration)
        {
            return;
        }

        ClearTextCorrelation();
        _textNavigationGeneration = _navigationGeneration;
    }

    /// <summary>Clears managed and queued engine correlations after focus or navigation changes.</summary>
    private void ClearTextCorrelation()
    {
        _pendingTextStroke = 0;
        _textKeyStrokes.Clear();
        _session.ClearTextInput();
    }
}
