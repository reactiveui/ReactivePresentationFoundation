// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the automation events and properties common to UI elements.</summary>
public static class AutomationElementIdentifiers
{
    /// <summary>Identifies the event raised when asynchronously loaded content reports progress.</summary>
    public static readonly AutomationEvent AsyncContentLoadedEvent = new(30_001, nameof(AsyncContentLoadedEvent));

    /// <summary>Identifies the event raised when keyboard focus moves.</summary>
    public static readonly AutomationEvent AutomationFocusChangedEvent = new(20_005, nameof(AutomationFocusChangedEvent));

    /// <summary>Identifies the event raised when an automation property changes.</summary>
    public static readonly AutomationEvent AutomationPropertyChangedEvent = new(20_004, nameof(AutomationPropertyChangedEvent));

    /// <summary>Identifies the event raised when the automation tree structure changes.</summary>
    public static readonly AutomationEvent StructureChangedEvent = new(20_002, nameof(StructureChangedEvent));

    /// <summary>Identifies the event raised when a tool tip opens.</summary>
    public static readonly AutomationEvent ToolTipOpenedEvent = new(20_000, nameof(ToolTipOpenedEvent));

    /// <summary>Identifies the event raised when a tool tip closes.</summary>
    public static readonly AutomationEvent ToolTipClosedEvent = new(20_001, nameof(ToolTipClosedEvent));

    /// <summary>Identifies the event raised when a menu opens.</summary>
    public static readonly AutomationEvent MenuOpenedEvent = new(20_003, nameof(MenuOpenedEvent));

    /// <summary>Identifies the event raised when a menu closes.</summary>
    public static readonly AutomationEvent MenuClosedEvent = new(20_007, nameof(MenuClosedEvent));

    /// <summary>Identifies the event raised when input reaches the intended element.</summary>
    public static readonly AutomationEvent InputReachedTargetEvent = new(20_020, nameof(InputReachedTargetEvent));

    /// <summary>Identifies the event raised when input reaches an element other than the intended one.</summary>
    public static readonly AutomationEvent InputReachedOtherElementEvent = new(20_021, nameof(InputReachedOtherElementEvent));

    /// <summary>Identifies the event raised when input is discarded.</summary>
    public static readonly AutomationEvent InputDiscardedEvent = new(20_022, nameof(InputDiscardedEvent));

    /// <summary>Identifies the event raised when a live region changes.</summary>
    public static readonly AutomationEvent LiveRegionChangedEvent = new(20_024, nameof(LiveRegionChangedEvent));

    /// <summary>Identifies the bounding rectangle property.</summary>
    public static readonly AutomationProperty BoundingRectangleProperty = new(30_001, nameof(BoundingRectangleProperty));

    /// <summary>Identifies the process identifier property.</summary>
    public static readonly AutomationProperty ProcessIdProperty = new(30_002, nameof(ProcessIdProperty));

    /// <summary>Identifies the control type property.</summary>
    public static readonly AutomationProperty ControlTypeProperty = new(30_003, nameof(ControlTypeProperty));

    /// <summary>Identifies the localized control type property.</summary>
    public static readonly AutomationProperty LocalizedControlTypeProperty = new(30_004, nameof(LocalizedControlTypeProperty));

    /// <summary>Identifies the name property.</summary>
    public static readonly AutomationProperty NameProperty = new(30_005, nameof(NameProperty));

    /// <summary>Identifies the accelerator key property.</summary>
    public static readonly AutomationProperty AcceleratorKeyProperty = new(30_006, nameof(AcceleratorKeyProperty));

    /// <summary>Identifies the access key property.</summary>
    public static readonly AutomationProperty AccessKeyProperty = new(30_007, nameof(AccessKeyProperty));

    /// <summary>Identifies the keyboard focus property.</summary>
    public static readonly AutomationProperty HasKeyboardFocusProperty = new(30_008, nameof(HasKeyboardFocusProperty));

    /// <summary>Identifies the keyboard focusable property.</summary>
    public static readonly AutomationProperty IsKeyboardFocusableProperty = new(30_009, nameof(IsKeyboardFocusableProperty));

    /// <summary>Identifies the enabled property.</summary>
    public static readonly AutomationProperty IsEnabledProperty = new(30_010, nameof(IsEnabledProperty));

    /// <summary>Identifies the automation identifier property.</summary>
    public static readonly AutomationProperty AutomationIdProperty = new(30_011, nameof(AutomationIdProperty));

    /// <summary>Identifies the class name property.</summary>
    public static readonly AutomationProperty ClassNameProperty = new(30_012, nameof(ClassNameProperty));

    /// <summary>Identifies the help text property.</summary>
    public static readonly AutomationProperty HelpTextProperty = new(30_013, nameof(HelpTextProperty));

    /// <summary>Identifies the clickable point property.</summary>
    public static readonly AutomationProperty ClickablePointProperty = new(30_014, nameof(ClickablePointProperty));

    /// <summary>Identifies the culture property.</summary>
    public static readonly AutomationProperty CultureProperty = new(30_015, nameof(CultureProperty));

    /// <summary>Identifies the control element property.</summary>
    public static readonly AutomationProperty IsControlElementProperty = new(30_016, nameof(IsControlElementProperty));

    /// <summary>Identifies the content element property.</summary>
    public static readonly AutomationProperty IsContentElementProperty = new(30_017, nameof(IsContentElementProperty));

    /// <summary>Identifies the labeled-by property.</summary>
    public static readonly AutomationProperty LabeledByProperty = new(30_018, nameof(LabeledByProperty));

    /// <summary>Identifies the password property.</summary>
    public static readonly AutomationProperty IsPasswordProperty = new(30_019, nameof(IsPasswordProperty));

    /// <summary>Identifies the native window handle property.</summary>
    public static readonly AutomationProperty NativeWindowHandleProperty = new(30_020, nameof(NativeWindowHandleProperty));

    /// <summary>Identifies the item type property.</summary>
    public static readonly AutomationProperty ItemTypeProperty = new(30_021, nameof(ItemTypeProperty));

    /// <summary>Identifies the offscreen property.</summary>
    public static readonly AutomationProperty IsOffscreenProperty = new(30_022, nameof(IsOffscreenProperty));

    /// <summary>Identifies the orientation property.</summary>
    public static readonly AutomationProperty OrientationProperty = new(30_023, nameof(OrientationProperty));

    /// <summary>Identifies the framework identifier property.</summary>
    public static readonly AutomationProperty FrameworkIdProperty = new(30_024, nameof(FrameworkIdProperty));

    /// <summary>Identifies the required-for-form property.</summary>
    public static readonly AutomationProperty IsRequiredForFormProperty = new(30_025, nameof(IsRequiredForFormProperty));

    /// <summary>Identifies the item status property.</summary>
    public static readonly AutomationProperty ItemStatusProperty = new(30_026, nameof(ItemStatusProperty));
}
