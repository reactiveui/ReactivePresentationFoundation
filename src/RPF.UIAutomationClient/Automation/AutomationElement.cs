// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/AutomationElement.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the automation element.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "CA1046", Justification = "WPF declares equality operators on this reference type.")]
public sealed partial class AutomationElement
{
    /// <summary>The accelerator key property value.</summary>
    public static readonly AutomationProperty AcceleratorKeyProperty = AutomationElementIdentifiers.AcceleratorKeyProperty;

    /// <summary>The access key property value.</summary>
    public static readonly AutomationProperty AccessKeyProperty = AutomationElementIdentifiers.AccessKeyProperty;

    /// <summary>The active text position changed event value.</summary>
    public static readonly AutomationEvent ActiveTextPositionChangedEvent = AutomationElementIdentifiers.ActiveTextPositionChangedEvent;

    /// <summary>The async content loaded event value.</summary>
    public static readonly AutomationEvent AsyncContentLoadedEvent = AutomationElementIdentifiers.AsyncContentLoadedEvent;

    /// <summary>The automation focus changed event value.</summary>
    public static readonly AutomationEvent AutomationFocusChangedEvent = AutomationElementIdentifiers.AutomationFocusChangedEvent;

    /// <summary>The automation id property value.</summary>
    public static readonly AutomationProperty AutomationIdProperty = AutomationElementIdentifiers.AutomationIdProperty;

    /// <summary>The automation property changed event value.</summary>
    public static readonly AutomationEvent AutomationPropertyChangedEvent = AutomationElementIdentifiers.AutomationPropertyChangedEvent;

    /// <summary>The bounding rectangle property value.</summary>
    public static readonly AutomationProperty BoundingRectangleProperty = AutomationElementIdentifiers.BoundingRectangleProperty;

    /// <summary>The class name property value.</summary>
    public static readonly AutomationProperty ClassNameProperty = AutomationElementIdentifiers.ClassNameProperty;

    /// <summary>The clickable point property value.</summary>
    public static readonly AutomationProperty ClickablePointProperty = AutomationElementIdentifiers.ClickablePointProperty;

    /// <summary>The control type property value.</summary>
    public static readonly AutomationProperty ControlTypeProperty = AutomationElementIdentifiers.ControlTypeProperty;

    /// <summary>The culture property value.</summary>
    public static readonly AutomationProperty CultureProperty = AutomationElementIdentifiers.CultureProperty;

    /// <summary>The framework id property value.</summary>
    public static readonly AutomationProperty FrameworkIdProperty = AutomationElementIdentifiers.FrameworkIdProperty;

    /// <summary>The has keyboard focus property value.</summary>
    public static readonly AutomationProperty HasKeyboardFocusProperty = AutomationElementIdentifiers.HasKeyboardFocusProperty;

    /// <summary>The heading level property value.</summary>
    public static readonly AutomationProperty HeadingLevelProperty = AutomationElementIdentifiers.HeadingLevelProperty;

    /// <summary>The help text property value.</summary>
    public static readonly AutomationProperty HelpTextProperty = AutomationElementIdentifiers.HelpTextProperty;

    /// <summary>The is content element property value.</summary>
    public static readonly AutomationProperty IsContentElementProperty = AutomationElementIdentifiers.IsContentElementProperty;

    /// <summary>The is control element property value.</summary>
    public static readonly AutomationProperty IsControlElementProperty = AutomationElementIdentifiers.IsControlElementProperty;

    /// <summary>The is dialog property value.</summary>
    public static readonly AutomationProperty IsDialogProperty = AutomationElementIdentifiers.IsDialogProperty;

    /// <summary>The is dock pattern available property value.</summary>
    public static readonly AutomationProperty IsDockPatternAvailableProperty = AutomationElementIdentifiers.IsDockPatternAvailableProperty;

    /// <summary>The is enabled property value.</summary>
    public static readonly AutomationProperty IsEnabledProperty = AutomationElementIdentifiers.IsEnabledProperty;

    /// <summary>The is expand collapse pattern available property value.</summary>
    public static readonly AutomationProperty IsExpandCollapsePatternAvailableProperty = AutomationElementIdentifiers.IsExpandCollapsePatternAvailableProperty;

    /// <summary>The is grid item pattern available property value.</summary>
    public static readonly AutomationProperty IsGridItemPatternAvailableProperty = AutomationElementIdentifiers.IsGridItemPatternAvailableProperty;

    /// <summary>The is grid pattern available property value.</summary>
    public static readonly AutomationProperty IsGridPatternAvailableProperty = AutomationElementIdentifiers.IsGridPatternAvailableProperty;

    /// <summary>The is invoke pattern available property value.</summary>
    public static readonly AutomationProperty IsInvokePatternAvailableProperty = AutomationElementIdentifiers.IsInvokePatternAvailableProperty;

    /// <summary>The is item container pattern available property value.</summary>
    public static readonly AutomationProperty IsItemContainerPatternAvailableProperty = AutomationElementIdentifiers.IsItemContainerPatternAvailableProperty;

    /// <summary>The is keyboard focusable property value.</summary>
    public static readonly AutomationProperty IsKeyboardFocusableProperty = AutomationElementIdentifiers.IsKeyboardFocusableProperty;

    /// <summary>The is multiple view pattern available property value.</summary>
    public static readonly AutomationProperty IsMultipleViewPatternAvailableProperty = AutomationElementIdentifiers.IsMultipleViewPatternAvailableProperty;

    /// <summary>The is offscreen property value.</summary>
    public static readonly AutomationProperty IsOffscreenProperty = AutomationElementIdentifiers.IsOffscreenProperty;

    /// <summary>The is password property value.</summary>
    public static readonly AutomationProperty IsPasswordProperty = AutomationElementIdentifiers.IsPasswordProperty;

    /// <summary>The is range value pattern available property value.</summary>
    public static readonly AutomationProperty IsRangeValuePatternAvailableProperty = AutomationElementIdentifiers.IsRangeValuePatternAvailableProperty;

    /// <summary>The is required for form property value.</summary>
    public static readonly AutomationProperty IsRequiredForFormProperty = AutomationElementIdentifiers.IsRequiredForFormProperty;

    /// <summary>The is scroll item pattern available property value.</summary>
    public static readonly AutomationProperty IsScrollItemPatternAvailableProperty = AutomationElementIdentifiers.IsScrollItemPatternAvailableProperty;

    /// <summary>The is scroll pattern available property value.</summary>
    public static readonly AutomationProperty IsScrollPatternAvailableProperty = AutomationElementIdentifiers.IsScrollPatternAvailableProperty;

    /// <summary>The is selection item pattern available property value.</summary>
    public static readonly AutomationProperty IsSelectionItemPatternAvailableProperty = AutomationElementIdentifiers.IsSelectionItemPatternAvailableProperty;

    /// <summary>The is selection pattern available property value.</summary>
    public static readonly AutomationProperty IsSelectionPatternAvailableProperty = AutomationElementIdentifiers.IsSelectionPatternAvailableProperty;

    /// <summary>The is synchronized input pattern available property value.</summary>
    public static readonly AutomationProperty IsSynchronizedInputPatternAvailableProperty = AutomationElementIdentifiers.IsSynchronizedInputPatternAvailableProperty;

    /// <summary>The is table item pattern available property value.</summary>
    public static readonly AutomationProperty IsTableItemPatternAvailableProperty = AutomationElementIdentifiers.IsTableItemPatternAvailableProperty;

    /// <summary>The is table pattern available property value.</summary>
    public static readonly AutomationProperty IsTablePatternAvailableProperty = AutomationElementIdentifiers.IsTablePatternAvailableProperty;

    /// <summary>The is text pattern available property value.</summary>
    public static readonly AutomationProperty IsTextPatternAvailableProperty = AutomationElementIdentifiers.IsTextPatternAvailableProperty;

    /// <summary>The is toggle pattern available property value.</summary>
    public static readonly AutomationProperty IsTogglePatternAvailableProperty = AutomationElementIdentifiers.IsTogglePatternAvailableProperty;

    /// <summary>The is transform pattern available property value.</summary>
    public static readonly AutomationProperty IsTransformPatternAvailableProperty = AutomationElementIdentifiers.IsTransformPatternAvailableProperty;

    /// <summary>The is value pattern available property value.</summary>
    public static readonly AutomationProperty IsValuePatternAvailableProperty = AutomationElementIdentifiers.IsValuePatternAvailableProperty;

    /// <summary>The is virtualized item pattern available property value.</summary>
    public static readonly AutomationProperty IsVirtualizedItemPatternAvailableProperty = AutomationElementIdentifiers.IsVirtualizedItemPatternAvailableProperty;

    /// <summary>The is window pattern available property value.</summary>
    public static readonly AutomationProperty IsWindowPatternAvailableProperty = AutomationElementIdentifiers.IsWindowPatternAvailableProperty;

    /// <summary>The item status property value.</summary>
    public static readonly AutomationProperty ItemStatusProperty = AutomationElementIdentifiers.ItemStatusProperty;

    /// <summary>The item type property value.</summary>
    public static readonly AutomationProperty ItemTypeProperty = AutomationElementIdentifiers.ItemTypeProperty;

    /// <summary>The labeled by property value.</summary>
    public static readonly AutomationProperty LabeledByProperty = AutomationElementIdentifiers.LabeledByProperty;

    /// <summary>The layout invalidated event value.</summary>
    public static readonly AutomationEvent LayoutInvalidatedEvent = AutomationElementIdentifiers.LayoutInvalidatedEvent;

    /// <summary>The localized control type property value.</summary>
    public static readonly AutomationProperty LocalizedControlTypeProperty = AutomationElementIdentifiers.LocalizedControlTypeProperty;

    /// <summary>The menu closed event value.</summary>
    public static readonly AutomationEvent MenuClosedEvent = AutomationElementIdentifiers.MenuClosedEvent;

    /// <summary>The menu opened event value.</summary>
    public static readonly AutomationEvent MenuOpenedEvent = AutomationElementIdentifiers.MenuOpenedEvent;

    /// <summary>The name property value.</summary>
    public static readonly AutomationProperty NameProperty = AutomationElementIdentifiers.NameProperty;

    /// <summary>The native window handle property value.</summary>
    public static readonly AutomationProperty NativeWindowHandleProperty = AutomationElementIdentifiers.NativeWindowHandleProperty;

    /// <summary>The notification event value.</summary>
    public static readonly AutomationEvent NotificationEvent = AutomationElementIdentifiers.NotificationEvent;

    /// <summary>The not supported value.</summary>
    public static readonly object NotSupported = AutomationElementIdentifiers.NotSupported;

    /// <summary>The orientation property value.</summary>
    public static readonly AutomationProperty OrientationProperty = AutomationElementIdentifiers.OrientationProperty;

    /// <summary>The position in set property value.</summary>
    public static readonly AutomationProperty PositionInSetProperty = AutomationElementIdentifiers.PositionInSetProperty;

    /// <summary>The process id property value.</summary>
    public static readonly AutomationProperty ProcessIdProperty = AutomationElementIdentifiers.ProcessIdProperty;

    /// <summary>The runtime id property value.</summary>
    public static readonly AutomationProperty RuntimeIdProperty = AutomationElementIdentifiers.RuntimeIdProperty;

    /// <summary>The size of set property value.</summary>
    public static readonly AutomationProperty SizeOfSetProperty = AutomationElementIdentifiers.SizeOfSetProperty;

    /// <summary>The structure changed event value.</summary>
    public static readonly AutomationEvent StructureChangedEvent = AutomationElementIdentifiers.StructureChangedEvent;

    /// <summary>The tool tip closed event value.</summary>
    public static readonly AutomationEvent ToolTipClosedEvent = AutomationElementIdentifiers.ToolTipClosedEvent;

    /// <summary>The tool tip opened event value.</summary>
    public static readonly AutomationEvent ToolTipOpenedEvent = AutomationElementIdentifiers.ToolTipOpenedEvent;

    /// <summary>The provider the element presents; the desktop provider for the root element.</summary>
    private readonly IRawElementProviderSimple _provider;

    /// <summary>Whether the element holds a reference to the provider; false for an element that a request in the mode None returned.</summary>
    private readonly bool _live;

    /// <summary>The information a cache request stored with the element, or null when none did.</summary>
    private readonly ElementCache _cache;

    /// <summary>Initializes a new instance of the <see cref="AutomationElement"/> class.</summary>
    /// <param name="provider">The provider.</param>
    /// <param name="live">Whether the element can read from the provider.</param>
    /// <param name="cache">The cache, or null when none is kept.</param>
    private AutomationElement(IRawElementProviderSimple provider, bool live, ElementCache cache)
    {
        _provider = provider;
        _live = live;
        _cache = cache;
    }

    /// <summary>Gets the element that has the keyboard focus, or the root element when none of the windows has it.</summary>
    public static AutomationElement FocusedElement => FromProvider(DesktopProvider.Instance.GetFocus()) ?? RootElement;

    /// <summary>Gets the root element, the desktop, whose children are the top-level windows of this process.</summary>
    public static AutomationElement RootElement => FromProvider(DesktopProvider.Instance)!;

    /// <summary>Gets the information that a cache request stored for the element.</summary>
    public AutomationElementInformation Cached
    {
        get
        {
            RequireCache();
            return new(this, true);
        }
    }

    /// <summary>Gets the children that a cache request stored for the element.</summary>
    public AutomationElementCollection CachedChildren
    {
        get
        {
            RequireCache();
            return _cache.Children is { } children ? new(children) : throw new InvalidOperationException("The children of the element are not cached.");
        }
    }

    /// <summary>Gets the parent that a cache request stored for the element.</summary>
    public AutomationElement CachedParent
    {
        get
        {
            RequireCache();
            return _cache.Parent ?? throw new InvalidOperationException("The parent of the element is not cached.");
        }
    }

    /// <summary>Gets the current information of the element, which is read from the provider.</summary>
    public AutomationElementInformation Current
    {
        get
        {
            RequireLive();
            return new(this, false);
        }
    }

    /// <summary>Gets the element of a window of this process by its native window handle.</summary>
    /// <param name="hwnd">The handle.</param>
    /// <returns>The element.</returns>
    public static AutomationElement FromHandle(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            throw new ArgumentException("The handle must not be zero.", nameof(hwnd));
        }

        return FromProvider(AutomationInteropProvider.HostProviderFromHandle(hwnd) ?? ClientSideProviders.Create(hwnd)) ?? throw new ElementNotAvailableException();
    }

    /// <summary>Gets the element for a provider that lives in this process.</summary>
    /// <param name="localImpl">The provider.</param>
    /// <returns>The element.</returns>
    public static AutomationElement FromLocalProvider(IRawElementProviderSimple localImpl)
    {
        ArgumentNullException.ThrowIfNull(localImpl);
        return FromProvider(localImpl)!;
    }

    /// <summary>Gets the element at a point of the screen.</summary>
    /// <param name="pt">The point.</param>
    /// <returns>The element: the deepest one at the point, or the root element when no window is there.</returns>
    public static AutomationElement FromPoint(Point pt) => FromProvider(DesktopProvider.Instance.ElementProviderFromPoint(pt.X, pt.Y)) ?? RootElement;

    /// <summary>Determines whether two elements represent the same user interface element.</summary>
    /// <param name="left">The first element.</param>
    /// <param name="right">The second element.</param>
    /// <returns>True when they are the same element or both are null.</returns>
    public static bool operator ==(AutomationElement left, AutomationElement right) => Equals(left, right);

    /// <summary>Determines whether two elements represent different user interface elements.</summary>
    /// <param name="left">The first element.</param>
    /// <param name="right">The second element.</param>
    /// <returns>True when they are different elements.</returns>
    public static bool operator !=(AutomationElement left, AutomationElement right) => !Equals(left, right);

    /// <summary>Determines whether another object is an element with the same runtime identifier.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>True when the object is the same element.</returns>
    public override bool Equals(object obj) =>
        obj is AutomationElement other && (ReferenceEquals(this, other) || Automation.Compare(GetRuntimeId(), other.GetRuntimeId()));

    /// <summary>Finds all the elements in a scope that satisfy a condition.</summary>
    /// <param name="scope">The part of the tree to search.</param>
    /// <param name="condition">The condition.</param>
    /// <returns>The elements in the order of the tree; empty when none satisfies the condition.</returns>
    public AutomationElementCollection FindAll(TreeScope scope, Condition condition)
    {
        ValidateSearch(scope, condition);
        var request = CacheRequest.Current;
        List<IRawElementProviderSimple> found = [];
        ElementSearch.Run(_provider, scope, condition, false, found);
        List<AutomationElement> elements = [with(found.Count)];
        for (var index = 0; index < found.Count; index++)
        {
            elements.Add(CreateCached(found[index], request));
        }

        return new(elements);
    }

    /// <summary>Finds the first element in a scope that satisfies a condition.</summary>
    /// <param name="scope">The part of the tree to search.</param>
    /// <param name="condition">The condition.</param>
    /// <returns>The element, or null when none satisfies the condition.</returns>
    public AutomationElement FindFirst(TreeScope scope, Condition condition)
    {
        ValidateSearch(scope, condition);
        List<IRawElementProviderSimple> found = [];
        ElementSearch.Run(_provider, scope, condition, true, found);
        return found.Count == 0 ? null : CreateCached(found[0], CacheRequest.Current);
    }

    /// <summary>Gets a pattern that a cache request stored for the element.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The pattern, whose Cached information can be read.</returns>
    public object GetCachedPattern(AutomationPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return TryGetCachedPattern(pattern, out var found) ? found : throw new InvalidOperationException("The pattern is not cached or the element does not support it.");
    }

    /// <summary>Gets the value of a property that a cache request stored for the element.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The value, or the default of the property when the element does not support it.</returns>
    public object GetCachedPropertyValue(AutomationProperty property) => GetCachedPropertyValue(property, false);

    /// <summary>Gets the value of a property that a cache request stored for the element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="ignoreDefaultValue">True to get <see cref="NotSupported"/> instead of the default of a property the element does not support.</param>
    /// <returns>The value.</returns>
    public object GetCachedPropertyValue(AutomationProperty property, bool ignoreDefaultValue)
    {
        ArgumentNullException.ThrowIfNull(property);
        RequireCache();
        if (!_cache.TryGetProperty(property, out var value))
        {
            throw new InvalidOperationException("The property is not cached.");
        }

        return value ?? (ignoreDefaultValue ? NotSupported : DefaultOf(property));
    }

    /// <summary>Gets the point of the element where a click reaches it.</summary>
    /// <returns>The point.</returns>
    public Point GetClickablePoint() => TryGetClickablePoint(out var point) ? point : throw new NoClickablePointException();

    /// <summary>Gets a pattern of the element from its provider.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The pattern, whose Current information can be read.</returns>
    public object GetCurrentPattern(AutomationPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        return TryGetCurrentPattern(pattern, out var found) ? found : throw new InvalidOperationException("The element does not support the pattern.");
    }

    /// <summary>Gets the current value of a property from the provider.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The value, or the default of the property when the provider does not support it.</returns>
    public object GetCurrentPropertyValue(AutomationProperty property) => GetCurrentPropertyValue(property, false);

    /// <summary>Gets the current value of a property from the provider.</summary>
    /// <param name="property">The property.</param>
    /// <param name="ignoreDefaultValue">True to get <see cref="NotSupported"/> instead of the default of a property the provider does not support.</param>
    /// <returns>The value.</returns>
    public object GetCurrentPropertyValue(AutomationProperty property, bool ignoreDefaultValue)
    {
        ArgumentNullException.ThrowIfNull(property);
        RequireLive();
        return ReadLive(property) ?? (ignoreDefaultValue ? NotSupported : DefaultOf(property));
    }

    /// <summary>Gets a hash code that agrees with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        HashCode hash = default;
        var id = GetRuntimeId();
        for (var index = 0; index < id.Length; index++)
        {
            hash.Add(id[index]);
        }

        return hash.ToHashCode();
    }

    /// <summary>Gets the runtime identifier of the element.</summary>
    /// <returns>The identifier, which is unique among the elements of the tree for the lifetime of the element.</returns>
    public int[] GetRuntimeId() => _live ? ReadRuntimeId() : (int[])ReadCachedRuntimeId().Clone();

    /// <summary>Gets the patterns the provider supports.</summary>
    /// <returns>The patterns.</returns>
    public AutomationPattern[] GetSupportedPatterns()
    {
        RequireLive();
        List<AutomationPattern> supported = [];
        var patterns = Schema.Patterns;
        for (var index = 0; index < patterns.Length; index++)
        {
            if (_provider.GetPatternProvider(patterns[index].Pattern.Id) is not null)
            {
                supported.Add(patterns[index].Pattern);
            }
        }

        return supported.ToArray();
    }

    /// <summary>Gets the properties the provider supports.</summary>
    /// <returns>The properties, including the properties of the supported patterns and the properties that tell which patterns are supported.</returns>
    public AutomationProperty[] GetSupportedProperties()
    {
        RequireLive();
        List<AutomationProperty> supported = [];
        var all = Schema.AllProperties;
        for (var index = 0; index < all.Length; index++)
        {
            if (ReadLive(all[index]) is not null)
            {
                supported.Add(all[index]);
            }
        }

        return supported.ToArray();
    }

    /// <summary>Gets a new element for the same user interface element, with the information a cache request asks for.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The element.</returns>
    public AutomationElement GetUpdatedCache(CacheRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireLive();
        return CreateCached(_provider, request);
    }

    /// <summary>Gives the element the keyboard focus.</summary>
    public void SetFocus()
    {
        RequireLive();
        if (_provider is not IRawElementProviderFragment fragment)
        {
            throw new InvalidOperationException("The element cannot be given the keyboard focus.");
        }

        if (ReadLive(AutomationElementIdentifiers.IsKeyboardFocusableProperty) is not true)
        {
            throw new InvalidOperationException("The element cannot be given the keyboard focus.");
        }

        fragment.SetFocus();
    }

    /// <summary>Tries to get a pattern that a cache request stored for the element.</summary>
    /// <param name="pattern">The pattern to look for.</param>
    /// <param name="patternObject">The pattern, when it was cached.</param>
    /// <returns>True when the pattern was cached and the element supports it.</returns>
    public bool TryGetCachedPattern(AutomationPattern pattern, out object patternObject)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        RequireCache();
        if (_cache.TryGetPattern(pattern, out var cached) && cached is not null)
        {
            patternObject = cached;
            return true;
        }

        patternObject = null;
        return false;
    }

    /// <summary>Gets the point of the element where a click reaches it.</summary>
    /// <param name="pt">The point.</param>
    /// <returns>True when the element has such a point.</returns>
    public bool TryGetClickablePoint(out Point pt)
    {
        RequireLive();
        if (ReadLive(AutomationElementIdentifiers.ClickablePointProperty) is Point point)
        {
            pt = point;
            return true;
        }

        if (ReadLive(AutomationElementIdentifiers.BoundingRectangleProperty) is Rect { IsEmpty: false } bounds
            && bounds.Width > 0
            && bounds.Height > 0
            && ReadLive(AutomationElementIdentifiers.IsOffscreenProperty) is not true)
        {
            pt = new(bounds.X + (bounds.Width / HalfDivisor), bounds.Y + (bounds.Height / HalfDivisor));
            return true;
        }

        pt = default;
        return false;
    }

    /// <summary>Tries to get a pattern of the element from its provider.</summary>
    /// <param name="pattern">The pattern to look for.</param>
    /// <param name="patternObject">The pattern, when the element supports it.</param>
    /// <returns>True when the element supports the pattern.</returns>
    public bool TryGetCurrentPattern(AutomationPattern pattern, out object patternObject)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        RequireLive();
        patternObject = CreatePattern(pattern, false);
        return patternObject is not null;
    }

    /// <summary>Represents the properties of an element that are read in one go.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct AutomationElementInformation
    {
        /// <summary>The element.</summary>
        private readonly AutomationElement _element;

        /// <summary>Whether the values come from the cache.</summary>
        private readonly bool _cached;

        /// <summary>Initializes a new instance of the <see cref="AutomationElementInformation"/> struct.</summary>
        /// <param name="element">The element.</param>
        /// <param name="cached">Whether the values come from the cache.</param>
        internal AutomationElementInformation(AutomationElement element, bool cached)
        {
            _element = element;
            _cached = cached;
        }

        /// <summary>Gets the accelerator key.</summary>
        public string AcceleratorKey => (string)Read(AcceleratorKeyProperty);

        /// <summary>Gets the access key.</summary>
        public string AccessKey => (string)Read(AccessKeyProperty);

        /// <summary>Gets the automation identifier.</summary>
        public string AutomationId => (string)Read(AutomationIdProperty);

        /// <summary>Gets the bounding rectangle.</summary>
        public Rect BoundingRectangle => (Rect)Read(BoundingRectangleProperty);

        /// <summary>Gets the class name.</summary>
        public string ClassName => (string)Read(ClassNameProperty);

        /// <summary>Gets the control type.</summary>
        public ControlType ControlType => (ControlType)Read(ControlTypeProperty);

        /// <summary>Gets the name of the framework that hosts the element.</summary>
        public string FrameworkId => (string)Read(FrameworkIdProperty);

        /// <summary>Gets a value indicating whether the element has the keyboard focus.</summary>
        public bool HasKeyboardFocus => (bool)Read(HasKeyboardFocusProperty);

        /// <summary>Gets the help text.</summary>
        public string HelpText => (string)Read(HelpTextProperty);

        /// <summary>Gets a value indicating whether the element is part of the content view.</summary>
        public bool IsContentElement => (bool)Read(IsContentElementProperty);

        /// <summary>Gets a value indicating whether the element is part of the control view.</summary>
        public bool IsControlElement => (bool)Read(IsControlElementProperty);

        /// <summary>Gets a value indicating whether the element is enabled.</summary>
        public bool IsEnabled => (bool)Read(IsEnabledProperty);

        /// <summary>Gets a value indicating whether the element can have the keyboard focus.</summary>
        public bool IsKeyboardFocusable => (bool)Read(IsKeyboardFocusableProperty);

        /// <summary>Gets a value indicating whether the element is scrolled or clipped out of view.</summary>
        public bool IsOffscreen => (bool)Read(IsOffscreenProperty);

        /// <summary>Gets a value indicating whether the element holds a password.</summary>
        public bool IsPassword => (bool)Read(IsPasswordProperty);

        /// <summary>Gets a value indicating whether the element is required on a form.</summary>
        public bool IsRequiredForForm => (bool)Read(IsRequiredForFormProperty);

        /// <summary>Gets the item status.</summary>
        public string ItemStatus => (string)Read(ItemStatusProperty);

        /// <summary>Gets the item type.</summary>
        public string ItemType => (string)Read(ItemTypeProperty);

        /// <summary>Gets the element that labels this element.</summary>
        public AutomationElement LabeledBy => (AutomationElement)Read(LabeledByProperty);

        /// <summary>Gets the localized control type.</summary>
        public string LocalizedControlType => (string)Read(LocalizedControlTypeProperty);

        /// <summary>Gets the name.</summary>
        public string Name => (string)Read(NameProperty);

        /// <summary>Gets the native window handle.</summary>
        public int NativeWindowHandle => (int)Read(NativeWindowHandleProperty);

        /// <summary>Gets the orientation.</summary>
        public OrientationType Orientation => (OrientationType)Read(OrientationProperty);

        /// <summary>Gets the identifier of the process that hosts the element.</summary>
        public int ProcessId => (int)Read(ProcessIdProperty);

        /// <summary>Reads one property.</summary>
        /// <param name="property">The property.</param>
        /// <returns>The value.</returns>
        private object Read(AutomationProperty property) => _cached ? _element.GetCachedPropertyValue(property) : _element.GetCurrentPropertyValue(property);
    }
}
