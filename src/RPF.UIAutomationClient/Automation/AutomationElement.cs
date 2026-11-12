// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the automation element.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "CA1046", Justification = "WPF declares equality operators on this reference type.")]
public sealed class AutomationElement
{
    /// <summary>The accelerator key property value.</summary>
    public static readonly AutomationProperty AcceleratorKeyProperty;

    /// <summary>The access key property value.</summary>
    public static readonly AutomationProperty AccessKeyProperty;

    /// <summary>The active text position changed event value.</summary>
    public static readonly AutomationEvent ActiveTextPositionChangedEvent;

    /// <summary>The async content loaded event value.</summary>
    public static readonly AutomationEvent AsyncContentLoadedEvent;

    /// <summary>The automation focus changed event value.</summary>
    public static readonly AutomationEvent AutomationFocusChangedEvent;

    /// <summary>The automation id property value.</summary>
    public static readonly AutomationProperty AutomationIdProperty;

    /// <summary>The automation property changed event value.</summary>
    public static readonly AutomationEvent AutomationPropertyChangedEvent;

    /// <summary>The bounding rectangle property value.</summary>
    public static readonly AutomationProperty BoundingRectangleProperty;

    /// <summary>The class name property value.</summary>
    public static readonly AutomationProperty ClassNameProperty;

    /// <summary>The clickable point property value.</summary>
    public static readonly AutomationProperty ClickablePointProperty;

    /// <summary>The control type property value.</summary>
    public static readonly AutomationProperty ControlTypeProperty;

    /// <summary>The culture property value.</summary>
    public static readonly AutomationProperty CultureProperty;

    /// <summary>The framework id property value.</summary>
    public static readonly AutomationProperty FrameworkIdProperty;

    /// <summary>The has keyboard focus property value.</summary>
    public static readonly AutomationProperty HasKeyboardFocusProperty;

    /// <summary>The heading level property value.</summary>
    public static readonly AutomationProperty HeadingLevelProperty;

    /// <summary>The help text property value.</summary>
    public static readonly AutomationProperty HelpTextProperty;

    /// <summary>The is content element property value.</summary>
    public static readonly AutomationProperty IsContentElementProperty;

    /// <summary>The is control element property value.</summary>
    public static readonly AutomationProperty IsControlElementProperty;

    /// <summary>The is dialog property value.</summary>
    public static readonly AutomationProperty IsDialogProperty;

    /// <summary>The is dock pattern available property value.</summary>
    public static readonly AutomationProperty IsDockPatternAvailableProperty;

    /// <summary>The is enabled property value.</summary>
    public static readonly AutomationProperty IsEnabledProperty;

    /// <summary>The is expand collapse pattern available property value.</summary>
    public static readonly AutomationProperty IsExpandCollapsePatternAvailableProperty;

    /// <summary>The is grid item pattern available property value.</summary>
    public static readonly AutomationProperty IsGridItemPatternAvailableProperty;

    /// <summary>The is grid pattern available property value.</summary>
    public static readonly AutomationProperty IsGridPatternAvailableProperty;

    /// <summary>The is invoke pattern available property value.</summary>
    public static readonly AutomationProperty IsInvokePatternAvailableProperty;

    /// <summary>The is item container pattern available property value.</summary>
    public static readonly AutomationProperty IsItemContainerPatternAvailableProperty;

    /// <summary>The is keyboard focusable property value.</summary>
    public static readonly AutomationProperty IsKeyboardFocusableProperty;

    /// <summary>The is multiple view pattern available property value.</summary>
    public static readonly AutomationProperty IsMultipleViewPatternAvailableProperty;

    /// <summary>The is offscreen property value.</summary>
    public static readonly AutomationProperty IsOffscreenProperty;

    /// <summary>The is password property value.</summary>
    public static readonly AutomationProperty IsPasswordProperty;

    /// <summary>The is range value pattern available property value.</summary>
    public static readonly AutomationProperty IsRangeValuePatternAvailableProperty;

    /// <summary>The is required for form property value.</summary>
    public static readonly AutomationProperty IsRequiredForFormProperty;

    /// <summary>The is scroll item pattern available property value.</summary>
    public static readonly AutomationProperty IsScrollItemPatternAvailableProperty;

    /// <summary>The is scroll pattern available property value.</summary>
    public static readonly AutomationProperty IsScrollPatternAvailableProperty;

    /// <summary>The is selection item pattern available property value.</summary>
    public static readonly AutomationProperty IsSelectionItemPatternAvailableProperty;

    /// <summary>The is selection pattern available property value.</summary>
    public static readonly AutomationProperty IsSelectionPatternAvailableProperty;

    /// <summary>The is synchronized input pattern available property value.</summary>
    public static readonly AutomationProperty IsSynchronizedInputPatternAvailableProperty;

    /// <summary>The is table item pattern available property value.</summary>
    public static readonly AutomationProperty IsTableItemPatternAvailableProperty;

    /// <summary>The is table pattern available property value.</summary>
    public static readonly AutomationProperty IsTablePatternAvailableProperty;

    /// <summary>The is text pattern available property value.</summary>
    public static readonly AutomationProperty IsTextPatternAvailableProperty;

    /// <summary>The is toggle pattern available property value.</summary>
    public static readonly AutomationProperty IsTogglePatternAvailableProperty;

    /// <summary>The is transform pattern available property value.</summary>
    public static readonly AutomationProperty IsTransformPatternAvailableProperty;

    /// <summary>The is value pattern available property value.</summary>
    public static readonly AutomationProperty IsValuePatternAvailableProperty;

    /// <summary>The is virtualized item pattern available property value.</summary>
    public static readonly AutomationProperty IsVirtualizedItemPatternAvailableProperty;

    /// <summary>The is window pattern available property value.</summary>
    public static readonly AutomationProperty IsWindowPatternAvailableProperty;

    /// <summary>The item status property value.</summary>
    public static readonly AutomationProperty ItemStatusProperty;

    /// <summary>The item type property value.</summary>
    public static readonly AutomationProperty ItemTypeProperty;

    /// <summary>The labeled by property value.</summary>
    public static readonly AutomationProperty LabeledByProperty;

    /// <summary>The layout invalidated event value.</summary>
    public static readonly AutomationEvent LayoutInvalidatedEvent;

    /// <summary>The localized control type property value.</summary>
    public static readonly AutomationProperty LocalizedControlTypeProperty;

    /// <summary>The menu closed event value.</summary>
    public static readonly AutomationEvent MenuClosedEvent;

    /// <summary>The menu opened event value.</summary>
    public static readonly AutomationEvent MenuOpenedEvent;

    /// <summary>The name property value.</summary>
    public static readonly AutomationProperty NameProperty;

    /// <summary>The native window handle property value.</summary>
    public static readonly AutomationProperty NativeWindowHandleProperty;

    /// <summary>The notification event value.</summary>
    public static readonly AutomationEvent NotificationEvent;

    /// <summary>The not supported value.</summary>
    public static readonly object NotSupported = new();

    /// <summary>The orientation property value.</summary>
    public static readonly AutomationProperty OrientationProperty;

    /// <summary>The position in set property value.</summary>
    public static readonly AutomationProperty PositionInSetProperty;

    /// <summary>The process id property value.</summary>
    public static readonly AutomationProperty ProcessIdProperty;

    /// <summary>The runtime id property value.</summary>
    public static readonly AutomationProperty RuntimeIdProperty;

    /// <summary>The size of set property value.</summary>
    public static readonly AutomationProperty SizeOfSetProperty;

    /// <summary>The structure changed event value.</summary>
    public static readonly AutomationEvent StructureChangedEvent;

    /// <summary>The tool tip closed event value.</summary>
    public static readonly AutomationEvent ToolTipClosedEvent;

    /// <summary>The tool tip opened event value.</summary>
    public static readonly AutomationEvent ToolTipOpenedEvent;

    /// <summary>Gets the focused element.</summary>
    public static AutomationElement FocusedElement { get; }

    /// <summary>Gets the root element.</summary>
    public static AutomationElement RootElement { get; }

    /// <summary>Gets the cached.</summary>
    public AutomationElementInformation Cached { get; }

    /// <summary>Gets the cached children.</summary>
    public AutomationElementCollection CachedChildren { get; }

    /// <summary>Gets the cached parent.</summary>
    public AutomationElement CachedParent { get; }

    /// <summary>Gets the current.</summary>
    public AutomationElementInformation Current { get; }

    /// <summary>Performs the from handle operation.</summary>
    /// <param name="hwnd">The hwnd.</param>
    /// <returns>The automation element.</returns>
    public static AutomationElement FromHandle(IntPtr hwnd) => throw new NotSupportedException("AutomationElement.FromHandle is not implemented by RPF yet.");

    /// <summary>Performs the from local provider operation.</summary>
    /// <param name="localImpl">The local impl.</param>
    /// <returns>The automation element.</returns>
    public static AutomationElement FromLocalProvider(IRawElementProviderSimple localImpl) =>
        throw new NotSupportedException("AutomationElement.FromLocalProvider is not implemented by RPF yet.");

    /// <summary>Performs the from point operation.</summary>
    /// <param name="pt">The pt.</param>
    /// <returns>The automation element.</returns>
    public static AutomationElement FromPoint(Point pt) => throw new NotSupportedException("AutomationElement.FromPoint is not implemented by RPF yet.");

    /// <summary>Performs the op  equality operation.</summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(AutomationElement left, AutomationElement right) => Equals(left, right);

    /// <summary>Performs the op  inequality operation.</summary>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(AutomationElement left, AutomationElement right) => !Equals(left, right);

    /// <summary>Performs the equals operation.</summary>
    /// <param name="obj">The obj.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public override bool Equals(object obj) => throw new NotSupportedException("AutomationElement.Equals is not implemented by RPF yet.");

    /// <summary>Performs the find all operation.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="condition">The condition.</param>
    /// <returns>The automation element collection.</returns>
    public AutomationElementCollection FindAll(TreeScope scope, Condition condition) => throw new NotSupportedException("AutomationElement.FindAll is not implemented by RPF yet.");

    /// <summary>Performs the find first operation.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="condition">The condition.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement FindFirst(TreeScope scope, Condition condition) => throw new NotSupportedException("AutomationElement.FindFirst is not implemented by RPF yet.");

    /// <summary>Gets the cached pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The object.</returns>
    public object GetCachedPattern(AutomationPattern pattern) => throw new NotSupportedException("AutomationElement.GetCachedPattern is not implemented by RPF yet.");

    /// <summary>Gets the cached property value.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The object.</returns>
    public object GetCachedPropertyValue(AutomationProperty property) => throw new NotSupportedException("AutomationElement.GetCachedPropertyValue is not implemented by RPF yet.");

    /// <summary>Gets the cached property value.</summary>
    /// <param name="property">The property.</param>
    /// <param name="ignoreDefaultValue">The ignore default value.</param>
    /// <returns>The object.</returns>
    public object GetCachedPropertyValue(AutomationProperty property, bool ignoreDefaultValue) =>
        throw new NotSupportedException("AutomationElement.GetCachedPropertyValue is not implemented by RPF yet.");

    /// <summary>Gets the clickable point.</summary>
    /// <returns>The point.</returns>
    public Point GetClickablePoint() => throw new NotSupportedException("AutomationElement.GetClickablePoint is not implemented by RPF yet.");

    /// <summary>Gets the current pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The object.</returns>
    public object GetCurrentPattern(AutomationPattern pattern) => throw new NotSupportedException("AutomationElement.GetCurrentPattern is not implemented by RPF yet.");

    /// <summary>Gets the current property value.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The object.</returns>
    public object GetCurrentPropertyValue(AutomationProperty property) =>
        throw new NotSupportedException("AutomationElement.GetCurrentPropertyValue is not implemented by RPF yet.");

    /// <summary>Gets the current property value.</summary>
    /// <param name="property">The property.</param>
    /// <param name="ignoreDefaultValue">The ignore default value.</param>
    /// <returns>The object.</returns>
    public object GetCurrentPropertyValue(AutomationProperty property, bool ignoreDefaultValue) =>
        throw new NotSupportedException("AutomationElement.GetCurrentPropertyValue is not implemented by RPF yet.");

    /// <summary>Gets the hash code.</summary>
    /// <returns>The int32.</returns>
    public override int GetHashCode() => throw new NotSupportedException("AutomationElement.GetHashCode is not implemented by RPF yet.");

    /// <summary>Gets the runtime id.</summary>
    /// <returns>The int32.</returns>
    public int[] GetRuntimeId() => throw new NotSupportedException("AutomationElement.GetRuntimeId is not implemented by RPF yet.");

    /// <summary>Gets the supported patterns.</summary>
    /// <returns>The automation pattern.</returns>
    public AutomationPattern[] GetSupportedPatterns() => throw new NotSupportedException("AutomationElement.GetSupportedPatterns is not implemented by RPF yet.");

    /// <summary>Gets the supported properties.</summary>
    /// <returns>The automation property.</returns>
    public AutomationProperty[] GetSupportedProperties() => throw new NotSupportedException("AutomationElement.GetSupportedProperties is not implemented by RPF yet.");

    /// <summary>Gets the updated cache.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The automation element.</returns>
    public AutomationElement GetUpdatedCache(CacheRequest request) => throw new NotSupportedException("AutomationElement.GetUpdatedCache is not implemented by RPF yet.");

    /// <summary>Sets the focus.</summary>
    public void SetFocus() => throw new NotSupportedException("AutomationElement.SetFocus is not implemented by RPF yet.");

    /// <summary>Performs the try get cached pattern operation.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="patternObject">The pattern object.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool TryGetCachedPattern(AutomationPattern pattern, out object patternObject) =>
        throw new NotSupportedException("AutomationElement.TryGetCachedPattern is not implemented by RPF yet.");

    /// <summary>Performs the try get clickable point operation.</summary>
    /// <param name="pt">The pt.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool TryGetClickablePoint(out Point pt) => throw new NotSupportedException("AutomationElement.TryGetClickablePoint is not implemented by RPF yet.");

    /// <summary>Performs the try get current pattern operation.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="patternObject">The pattern object.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool TryGetCurrentPattern(AutomationPattern pattern, out object patternObject) =>
        throw new NotSupportedException("AutomationElement.TryGetCurrentPattern is not implemented by RPF yet.");

    /// <summary>Represents the automation element information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct AutomationElementInformation
    {
        /// <summary>Gets the accelerator key.</summary>
        public string AcceleratorKey { get; }

        /// <summary>Gets the access key.</summary>
        public string AccessKey { get; }

        /// <summary>Gets the automation id.</summary>
        public string AutomationId { get; }

        /// <summary>Gets the bounding rectangle.</summary>
        public Rect BoundingRectangle { get; }

        /// <summary>Gets the class name.</summary>
        public string ClassName { get; }

        /// <summary>Gets the control type.</summary>
        public ControlType ControlType { get; }

        /// <summary>Gets the framework id.</summary>
        public string FrameworkId { get; }

        /// <summary>Gets a value indicating whether has keyboard focus applies.</summary>
        public bool HasKeyboardFocus { get; }

        /// <summary>Gets the help text.</summary>
        public string HelpText { get; }

        /// <summary>Gets a value indicating whether is content element applies.</summary>
        public bool IsContentElement { get; }

        /// <summary>Gets a value indicating whether is control element applies.</summary>
        public bool IsControlElement { get; }

        /// <summary>Gets a value indicating whether is enabled applies.</summary>
        public bool IsEnabled { get; }

        /// <summary>Gets a value indicating whether is keyboard focusable applies.</summary>
        public bool IsKeyboardFocusable { get; }

        /// <summary>Gets a value indicating whether is offscreen applies.</summary>
        public bool IsOffscreen { get; }

        /// <summary>Gets a value indicating whether is password applies.</summary>
        public bool IsPassword { get; }

        /// <summary>Gets a value indicating whether is required for form applies.</summary>
        public bool IsRequiredForForm { get; }

        /// <summary>Gets the item status.</summary>
        public string ItemStatus { get; }

        /// <summary>Gets the item type.</summary>
        public string ItemType { get; }

        /// <summary>Gets the labeled by.</summary>
        public AutomationElement LabeledBy { get; }

        /// <summary>Gets the localized control type.</summary>
        public string LocalizedControlType { get; }

        /// <summary>Gets the name.</summary>
        public string Name { get; }

        /// <summary>Gets the native window handle.</summary>
        public int NativeWindowHandle { get; }

        /// <summary>Gets the orientation.</summary>
        public OrientationType Orientation { get; }

        /// <summary>Gets the process id.</summary>
        public int ProcessId { get; }
    }
}
