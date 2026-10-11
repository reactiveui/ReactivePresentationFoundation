// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Defines the canonical UI Automation AutomationEvents values.</summary>
public enum AutomationEvents
{
    /// <summary>Identifies ToolTipOpened.</summary>
    ToolTipOpened = 0,

    /// <summary>Identifies ToolTipClosed.</summary>
    ToolTipClosed = 1,

    /// <summary>Identifies MenuOpened.</summary>
    MenuOpened = 2,

    /// <summary>Identifies MenuClosed.</summary>
    MenuClosed = 3,

    /// <summary>Identifies AutomationFocusChanged.</summary>
    AutomationFocusChanged = 4,

    /// <summary>Identifies InvokePatternOnInvoked.</summary>
    InvokePatternOnInvoked = 5,

    /// <summary>Identifies SelectionItemPatternOnElementAddedToSelection.</summary>
    SelectionItemPatternOnElementAddedToSelection = 6,

    /// <summary>Identifies SelectionItemPatternOnElementRemovedFromSelection.</summary>
    SelectionItemPatternOnElementRemovedFromSelection = 7,

    /// <summary>Identifies SelectionItemPatternOnElementSelected.</summary>
    SelectionItemPatternOnElementSelected = 8,

    /// <summary>Identifies SelectionPatternOnInvalidated.</summary>
    SelectionPatternOnInvalidated = 9,

    /// <summary>Identifies TextPatternOnTextSelectionChanged.</summary>
    TextPatternOnTextSelectionChanged = 10,

    /// <summary>Identifies TextPatternOnTextChanged.</summary>
    TextPatternOnTextChanged = 11,

    /// <summary>Identifies AsyncContentLoaded.</summary>
    AsyncContentLoaded = 12,

    /// <summary>Identifies PropertyChanged.</summary>
    PropertyChanged = 13,

    /// <summary>Identifies StructureChanged.</summary>
    StructureChanged = 14,

    /// <summary>Identifies InputReachedTarget.</summary>
    InputReachedTarget = 15,

    /// <summary>Identifies InputReachedOtherElement.</summary>
    InputReachedOtherElement = 16,

    /// <summary>Identifies InputDiscarded.</summary>
    InputDiscarded = 17,

    /// <summary>Identifies LiveRegionChanged.</summary>
    LiveRegionChanged = 18,

    /// <summary>Identifies Notification.</summary>
    Notification = 19,

    /// <summary>Identifies ActiveTextPositionChanged.</summary>
    ActiveTextPositionChanged = 20,
}
