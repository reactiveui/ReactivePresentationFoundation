// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the automation events and properties common to UI elements.</summary>
public static class AutomationElementIdentifiers
{
    /// <summary>The value returned when an element does not support a requested property.</summary>
    public static readonly object NotSupported = new();

    /// <summary>Identifies the active text position changed event.</summary>
    public static readonly AutomationEvent ActiveTextPositionChangedEvent = new(20_036, "AutomationElementIdentifiers.ActiveTextPositionChangedEvent");

    /// <summary>Identifies the async content loaded event.</summary>
    public static readonly AutomationEvent AsyncContentLoadedEvent = new(20_006, "AutomationElementIdentifiers.AsyncContentLoadedEvent");

    /// <summary>Identifies the automation focus changed event.</summary>
    public static readonly AutomationEvent AutomationFocusChangedEvent = new(20_005, "AutomationElementIdentifiers.AutomationFocusChangedEvent");

    /// <summary>Identifies the automation property changed event.</summary>
    public static readonly AutomationEvent AutomationPropertyChangedEvent = new(20_004, "AutomationElementIdentifiers.AutomationPropertyChangedEvent");

    /// <summary>Identifies the layout invalidated event.</summary>
    public static readonly AutomationEvent LayoutInvalidatedEvent = new(20_008, "AutomationElementIdentifiers.LayoutInvalidatedEvent");

    /// <summary>Identifies the live region changed event.</summary>
    public static readonly AutomationEvent LiveRegionChangedEvent = new(20_024, "AutomationElementIdentifiers.LiveRegionChangedEvent");

    /// <summary>Identifies the menu closed event.</summary>
    public static readonly AutomationEvent MenuClosedEvent = new(20_007, "AutomationElementIdentifiers.MenuClosedEvent");

    /// <summary>Identifies the menu opened event.</summary>
    public static readonly AutomationEvent MenuOpenedEvent = new(20_003, "AutomationElementIdentifiers.MenuOpenedEvent");

    /// <summary>Identifies the notification event.</summary>
    public static readonly AutomationEvent NotificationEvent = new(20_035, "AutomationElementIdentifiers.NotificationEvent");

    /// <summary>Identifies the structure changed event.</summary>
    public static readonly AutomationEvent StructureChangedEvent = new(20_002, "AutomationElementIdentifiers.StructureChangedEvent");

    /// <summary>Identifies the tool tip closed event.</summary>
    public static readonly AutomationEvent ToolTipClosedEvent = new(20_001, "AutomationElementIdentifiers.ToolTipClosedEvent");

    /// <summary>Identifies the tool tip opened event.</summary>
    public static readonly AutomationEvent ToolTipOpenedEvent = new(20_000, "AutomationElementIdentifiers.ToolTipOpenedEvent");

    /// <summary>Identifies the accelerator key property.</summary>
    public static readonly AutomationProperty AcceleratorKeyProperty = new(30_006, "AutomationElementIdentifiers.AcceleratorKeyProperty");

    /// <summary>Identifies the access key property.</summary>
    public static readonly AutomationProperty AccessKeyProperty = new(30_007, "AutomationElementIdentifiers.AccessKeyProperty");

    /// <summary>Identifies the automation id property.</summary>
    public static readonly AutomationProperty AutomationIdProperty = new(30_011, "AutomationElementIdentifiers.AutomationIdProperty");

    /// <summary>Identifies the bounding rectangle property.</summary>
    public static readonly AutomationProperty BoundingRectangleProperty = new(30_001, "AutomationElementIdentifiers.BoundingRectangleProperty");

    /// <summary>Identifies the class name property.</summary>
    public static readonly AutomationProperty ClassNameProperty = new(30_012, "AutomationElementIdentifiers.ClassNameProperty");

    /// <summary>Identifies the clickable point property.</summary>
    public static readonly AutomationProperty ClickablePointProperty = new(30_014, "AutomationElementIdentifiers.ClickablePointProperty");

    /// <summary>Identifies the control type property.</summary>
    public static readonly AutomationProperty ControlTypeProperty = new(30_003, "AutomationElementIdentifiers.ControlTypeProperty");

    /// <summary>Identifies the controller for property.</summary>
    public static readonly AutomationProperty ControllerForProperty = new(30_104, "AutomationElementIdentifiers.ControllerForProperty");

    /// <summary>Identifies the culture property.</summary>
    public static readonly AutomationProperty CultureProperty = new(30_015, "AutomationElementIdentifiers.CultureProperty");

    /// <summary>Identifies the framework id property.</summary>
    public static readonly AutomationProperty FrameworkIdProperty = new(30_024, "AutomationElementIdentifiers.FrameworkIdProperty");

    /// <summary>Identifies the has keyboard focus property.</summary>
    public static readonly AutomationProperty HasKeyboardFocusProperty = new(30_008, "AutomationElementIdentifiers.HasKeyboardFocusProperty");

    /// <summary>Identifies the heading level property.</summary>
    public static readonly AutomationProperty HeadingLevelProperty = new(30_173, "AutomationElementIdentifiers.HeadingLevelProperty");

    /// <summary>Identifies the help text property.</summary>
    public static readonly AutomationProperty HelpTextProperty = new(30_013, "AutomationElementIdentifiers.HelpTextProperty");

    /// <summary>Identifies the is content element property.</summary>
    public static readonly AutomationProperty IsContentElementProperty = new(30_017, "AutomationElementIdentifiers.IsContentElementProperty");

    /// <summary>Identifies the is control element property.</summary>
    public static readonly AutomationProperty IsControlElementProperty = new(30_016, "AutomationElementIdentifiers.IsControlElementProperty");

    /// <summary>Identifies the is dialog property.</summary>
    public static readonly AutomationProperty IsDialogProperty = new(30_174, "AutomationElementIdentifiers.IsDialogProperty");

    /// <summary>Identifies the is dock pattern available property.</summary>
    public static readonly AutomationProperty IsDockPatternAvailableProperty = new(30_027, "AutomationElementIdentifiers.IsDockPatternAvailableProperty");

    /// <summary>Identifies the is enabled property.</summary>
    public static readonly AutomationProperty IsEnabledProperty = new(30_010, "AutomationElementIdentifiers.IsEnabledProperty");

    /// <summary>Identifies the is expand collapse pattern available property.</summary>
    public static readonly AutomationProperty IsExpandCollapsePatternAvailableProperty = new(30_028, "AutomationElementIdentifiers.IsExpandCollapsePatternAvailableProperty");

    /// <summary>Identifies the is grid item pattern available property.</summary>
    public static readonly AutomationProperty IsGridItemPatternAvailableProperty = new(30_029, "AutomationElementIdentifiers.IsGridItemPatternAvailableProperty");

    /// <summary>Identifies the is grid pattern available property.</summary>
    public static readonly AutomationProperty IsGridPatternAvailableProperty = new(30_030, "AutomationElementIdentifiers.IsGridPatternAvailableProperty");

    /// <summary>Identifies the is invoke pattern available property.</summary>
    public static readonly AutomationProperty IsInvokePatternAvailableProperty = new(30_031, "AutomationElementIdentifiers.IsInvokePatternAvailableProperty");

    /// <summary>Identifies the is item container pattern available property.</summary>
    public static readonly AutomationProperty IsItemContainerPatternAvailableProperty = new(30_108, "AutomationElementIdentifiers.IsItemContainerPatternAvailableProperty");

    /// <summary>Identifies the is keyboard focusable property.</summary>
    public static readonly AutomationProperty IsKeyboardFocusableProperty = new(30_009, "AutomationElementIdentifiers.IsKeyboardFocusableProperty");

    /// <summary>Identifies the is multiple view pattern available property.</summary>
    public static readonly AutomationProperty IsMultipleViewPatternAvailableProperty = new(30_032, "AutomationElementIdentifiers.IsMultipleViewPatternAvailableProperty");

    /// <summary>Identifies the is offscreen property.</summary>
    public static readonly AutomationProperty IsOffscreenProperty = new(30_022, "AutomationElementIdentifiers.IsOffscreenProperty");

    /// <summary>Identifies the is password property.</summary>
    public static readonly AutomationProperty IsPasswordProperty = new(30_019, "AutomationElementIdentifiers.IsPasswordProperty");

    /// <summary>Identifies the is range value pattern available property.</summary>
    public static readonly AutomationProperty IsRangeValuePatternAvailableProperty = new(30_033, "AutomationElementIdentifiers.IsRangeValuePatternAvailableProperty");

    /// <summary>Identifies the is required for form property.</summary>
    public static readonly AutomationProperty IsRequiredForFormProperty = new(30_025, "AutomationElementIdentifiers.IsRequiredForFormProperty");

    /// <summary>Identifies the is scroll item pattern available property.</summary>
    public static readonly AutomationProperty IsScrollItemPatternAvailableProperty = new(30_035, "AutomationElementIdentifiers.IsScrollItemPatternAvailableProperty");

    /// <summary>Identifies the is scroll pattern available property.</summary>
    public static readonly AutomationProperty IsScrollPatternAvailableProperty = new(30_034, "AutomationElementIdentifiers.IsScrollPatternAvailableProperty");

    /// <summary>Identifies the is selection item pattern available property.</summary>
    public static readonly AutomationProperty IsSelectionItemPatternAvailableProperty = new(30_036, "AutomationElementIdentifiers.IsSelectionItemPatternAvailableProperty");

    /// <summary>Identifies the is selection pattern available property.</summary>
    public static readonly AutomationProperty IsSelectionPatternAvailableProperty = new(30_037, "AutomationElementIdentifiers.IsSelectionPatternAvailableProperty");

    /// <summary>Identifies the is synchronized input pattern available property.</summary>
    public static readonly AutomationProperty IsSynchronizedInputPatternAvailableProperty = new(30_110, "AutomationElementIdentifiers.IsSynchronizedInputPatternAvailableProperty");

    /// <summary>Identifies the is table item pattern available property.</summary>
    public static readonly AutomationProperty IsTableItemPatternAvailableProperty = new(30_039, "AutomationElementIdentifiers.IsTableItemPatternAvailableProperty");

    /// <summary>Identifies the is table pattern available property.</summary>
    public static readonly AutomationProperty IsTablePatternAvailableProperty = new(30_038, "AutomationElementIdentifiers.IsTablePatternAvailableProperty");

    /// <summary>Identifies the is text pattern available property.</summary>
    public static readonly AutomationProperty IsTextPatternAvailableProperty = new(30_040, "AutomationElementIdentifiers.IsTextPatternAvailableProperty");

    /// <summary>Identifies the is toggle pattern available property.</summary>
    public static readonly AutomationProperty IsTogglePatternAvailableProperty = new(30_041, "AutomationElementIdentifiers.IsTogglePatternAvailableProperty");

    /// <summary>Identifies the is transform pattern available property.</summary>
    public static readonly AutomationProperty IsTransformPatternAvailableProperty = new(30_042, "AutomationElementIdentifiers.IsTransformPatternAvailableProperty");

    /// <summary>Identifies the is value pattern available property.</summary>
    public static readonly AutomationProperty IsValuePatternAvailableProperty = new(30_043, "AutomationElementIdentifiers.IsValuePatternAvailableProperty");

    /// <summary>Identifies the is virtualized item pattern available property.</summary>
    public static readonly AutomationProperty IsVirtualizedItemPatternAvailableProperty = new(30_109, "AutomationElementIdentifiers.IsVirtualizedItemPatternAvailableProperty");

    /// <summary>Identifies the is window pattern available property.</summary>
    public static readonly AutomationProperty IsWindowPatternAvailableProperty = new(30_044, "AutomationElementIdentifiers.IsWindowPatternAvailableProperty");

    /// <summary>Identifies the item status property.</summary>
    public static readonly AutomationProperty ItemStatusProperty = new(30_026, "AutomationElementIdentifiers.ItemStatusProperty");

    /// <summary>Identifies the item type property.</summary>
    public static readonly AutomationProperty ItemTypeProperty = new(30_021, "AutomationElementIdentifiers.ItemTypeProperty");

    /// <summary>Identifies the labeled by property.</summary>
    public static readonly AutomationProperty LabeledByProperty = new(30_018, "AutomationElementIdentifiers.LabeledByProperty");

    /// <summary>Identifies the live setting property.</summary>
    public static readonly AutomationProperty LiveSettingProperty = new(30_135, "AutomationElementIdentifiers.LiveSettingProperty");

    /// <summary>Identifies the localized control type property.</summary>
    public static readonly AutomationProperty LocalizedControlTypeProperty = new(30_004, "AutomationElementIdentifiers.LocalizedControlTypeProperty");

    /// <summary>Identifies the name property.</summary>
    public static readonly AutomationProperty NameProperty = new(30_005, "AutomationElementIdentifiers.NameProperty");

    /// <summary>Identifies the native window handle property.</summary>
    public static readonly AutomationProperty NativeWindowHandleProperty = new(30_020, "AutomationElementIdentifiers.NativeWindowHandleProperty");

    /// <summary>Identifies the orientation property.</summary>
    public static readonly AutomationProperty OrientationProperty = new(30_023, "AutomationElementIdentifiers.OrientationProperty");

    /// <summary>Identifies the position in set property.</summary>
    public static readonly AutomationProperty PositionInSetProperty = new(30_152, "AutomationElementIdentifiers.PositionInSetProperty");

    /// <summary>Identifies the process id property.</summary>
    public static readonly AutomationProperty ProcessIdProperty = new(30_002, "AutomationElementIdentifiers.ProcessIdProperty");

    /// <summary>Identifies the runtime id property.</summary>
    public static readonly AutomationProperty RuntimeIdProperty = new(30_000, "AutomationElementIdentifiers.RuntimeIdProperty");

    /// <summary>Identifies the size of set property.</summary>
    public static readonly AutomationProperty SizeOfSetProperty = new(30_153, "AutomationElementIdentifiers.SizeOfSetProperty");

    /// <summary>Identifies the event raised when input reaches the intended element. Additive alias of <see cref="SynchronizedInputPatternIdentifiers.InputReachedTargetEvent"/>.</summary>
    public static readonly AutomationEvent InputReachedTargetEvent = SynchronizedInputPatternIdentifiers.InputReachedTargetEvent;

    /// <summary>Identifies the event raised when input reaches another element. Additive alias of <see cref="SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent"/>.</summary>
    public static readonly AutomationEvent InputReachedOtherElementEvent = SynchronizedInputPatternIdentifiers.InputReachedOtherElementEvent;

    /// <summary>Identifies the event raised when input is discarded. Additive alias of <see cref="SynchronizedInputPatternIdentifiers.InputDiscardedEvent"/>.</summary>
    public static readonly AutomationEvent InputDiscardedEvent = SynchronizedInputPatternIdentifiers.InputDiscardedEvent;
}
