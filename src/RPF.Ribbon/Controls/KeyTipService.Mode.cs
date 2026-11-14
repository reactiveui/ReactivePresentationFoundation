// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Windows.Controls;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Enters and leaves key tip mode and shows the key tips of one scope after another.</content>
public partial class KeyTipService
{
    /// <summary>Leaves key tip mode when the window it was entered in is no longer the active one, moves or changes its size.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The event data.</param>
    private void OnWindowChanged(object sender, EventArgs e) => LeaveKeyTipMode();

    /// <summary>Gets the root of the tree an element is in, when any element has a key tip at all.</summary>
    /// <param name="element">The element the key went to.</param>
    /// <returns>The root; null without an element or when nothing is registered with the service.</returns>
    private DependencyObject GetGlobalScopeForElement(DependencyObject element)
    {
        var isAnythingRegistered = _scopeToElementMap.Count != 0 || _toBeScopedElements.Count != 0 || _unprocessedScopes.Count != 0;
        return element is not null && isAnythingRegistered ? TreeHelper.FindRoot(element) : null;
    }

    /// <summary>Enters key tip mode for a tree that has key tips.</summary>
    /// <param name="scope">The root of the tree.</param>
    /// <param name="showKeyTips">Whether to show the key tips.</param>
    /// <param name="showAsync">Whether the key tips appear after a moment instead of at once.</param>
    /// <returns>True when the mode was entered; false when the tree has no key tips.</returns>
    private bool EnterKeyTipMode(DependencyObject scope, bool showKeyTips, bool showAsync)
    {
        ProcessScoping();
        if (!_scopeToElementMap.ContainsKey(scope))
        {
            return false;
        }

        _currentGlobalScope = scope;
        _currentWindow = Window.GetWindow(scope);
        if (_currentWindow is not null)
        {
            _currentWindow.Deactivated += OnWindowChanged;
            _currentWindow.SizeChanged += OnWindowChanged;
            _currentWindow.LocationChanged += OnWindowChanged;
        }

        State = KeyTipState.Pending;
        if (showKeyTips && showAsync)
        {
            StartShowKeyTipsTimer();
        }
        else if (showKeyTips)
        {
            ShowKeyTips();
        }

        return true;
    }

    /// <summary>Starts the timer that shows the key tips a moment after key tip mode was entered.</summary>
    private void StartShowKeyTipsTimer()
    {
        if (_showKeyTipsTimer is null)
        {
            _showKeyTipsTimer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(ShowKeyTipsWaitTime) };
            _showKeyTipsTimer.Tick += (_, _) => ShowKeyTips();
        }

        _showKeyTipsTimer.Start();
    }

    /// <summary>Shows the key tips of the tree key tip mode was entered for; a tree that shows none leaves the mode again.</summary>
    private void ShowKeyTips()
    {
        _showKeyTipsTimer?.Stop();
        if (State != KeyTipState.Pending)
        {
            return;
        }

        if (!ShowKeyTipsForScope(_currentGlobalScope))
        {
            LeaveKeyTipMode(true);
            return;
        }

        // Showing a key tip may have dismissed them all.
        if (State != KeyTipState.Pending)
        {
            return;
        }

        State = KeyTipState.Enabled;
    }

    /// <summary>Shows the key tips of a scope that has elements.</summary>
    /// <param name="scopeElement">The scope.</param>
    /// <returns>True when a key tip was shown.</returns>
    private bool ShowKeyTipsForScope(DependencyObject scopeElement) => ShowKeyTipsForScope(scopeElement, false);

    /// <summary>Shows the key tips of a scope and makes it the current scope.</summary>
    /// <param name="scopeElement">The scope.</param>
    /// <param name="pushOnEmpty">Whether a scope without elements becomes the current scope as well, which every scope but the root does.</param>
    /// <returns>True when a key tip was shown.</returns>
    private bool ShowKeyTipsForScope(DependencyObject scopeElement, bool pushOnEmpty)
    {
        ProcessScoping();
        if (!_scopeToElementMap.TryGetValue(scopeElement, out var elementSet))
        {
            if (pushOnEmpty)
            {
                PushScope(scopeElement);
            }

            return false;
        }

        AutoGenerateKeyTips(elementSet);
        var shown = false;
        foreach (var element in elementSet ?? [])
        {
            shown |= ShowKeyTipForElement(element);
        }

        // Showing a key tip may have dismissed them all.
        if (State != KeyTipState.None)
        {
            PushScope(scopeElement);
        }

        return shown;
    }

    /// <summary>Makes a scope the current one, unless it is already.</summary>
    /// <param name="scopeElement">The scope.</param>
    private void PushScope(DependencyObject scopeElement)
    {
        if (_scopeStack.Count > 0 && ReferenceEquals(_scopeStack.Peek(), scopeElement))
        {
            return;
        }

        _scopeStack.Push(scopeElement);
    }

    /// <summary>Goes back from the current scope to the one before it, or leaves key tip mode from the first scope.</summary>
    private void PopKeyTipScope()
    {
        var currentScope = _scopeStack.Pop();
        var parentScope = FindScope(currentScope, false);
        var stackParentScope = _scopeStack.Count > 0 ? _scopeStack.Peek() : null;
        if (stackParentScope is not null && parentScope is not null && RibbonHelper.IsAncestorOf(stackParentScope, parentScope))
        {
            // A scope between the current one and the next one on the stack is visited on the way back.
            _scopeStack.Push(parentScope);
        }

        HideCurrentShowingKeyTips();
        _prefixText = string.Empty;
        if (_scopeStack.Count == 0)
        {
            LeaveKeyTipMode();
            return;
        }

        _ = Dispatcher.CurrentDispatcher.BeginInvoke(ShowKeyTipsForTopScope, DispatcherPriority.Loaded);
    }

    /// <summary>Shows the key tips of the current scope, when there still is one.</summary>
    private void ShowKeyTipsForTopScope()
    {
        if (_scopeStack.Count == 0)
        {
            return;
        }

        _ = ShowKeyTipsForScope(_scopeStack.Peek(), true);
    }

    /// <summary>Hides the key tips that are showing.</summary>
    private void HideCurrentShowingKeyTips()
    {
        foreach (var element in _currentActiveKeyTipElements)
        {
            HideKeyTipForElement(element);
        }

        _currentActiveKeyTipElements.Clear();
    }

    /// <summary>Forgets everything that belongs to one key tip mode.</summary>
    private void Reset()
    {
        _keyTipAutoGeneratedElements.Clear();
        _autoGenerationKeyTipPrefix = string.Empty;
        _nextAutoGenerationIndex = 0;
        _cultureCache = null;
        _cachedKeyTipControls = null;
        _currentGlobalScope = null;
        if (_currentWindow is not null)
        {
            _currentWindow.Deactivated -= OnWindowChanged;
            _currentWindow.SizeChanged -= OnWindowChanged;
            _currentWindow.LocationChanged -= OnWindowChanged;
        }

        _currentWindow = null;
        _showKeyTipsTimer?.Stop();
        _focusRibbonOnKeyTipKeyUp = false;
        _modeEnterKey = Key.None;
        _probableModeEnterKey = Key.None;
        _prefixText = string.Empty;
        _currentActiveKeyTipElements.Clear();
        _scopeStack.Clear();
        State = KeyTipState.None;
    }

    /// <summary>Leaves key tip mode and asks for the focus to be restored.</summary>
    private void LeaveKeyTipMode() => LeaveKeyTipMode(true);

    /// <summary>Leaves key tip mode: hides the key tips and takes the generated ones away.</summary>
    /// <param name="restoreFocus">Whether to ask for the focus to be restored to where it was before key tip mode.</param>
    private void LeaveKeyTipMode(bool restoreFocus)
    {
        HideCurrentShowingKeyTips();
        ResetAutoGeneratedKeyTips();
        if (restoreFocus && RibbonHelper.GetPresentationSourceFromVisual(_currentGlobalScope as Visual) is { } targetSource)
        {
            RaiseKeyTipFocusEvent(targetSource, EventArgs.Empty, _keyTipExitRestoreFocusHandlers);
        }

        Reset();
    }
}
