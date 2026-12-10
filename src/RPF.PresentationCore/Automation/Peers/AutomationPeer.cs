// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;
using RPF.Presentation.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a UI element to UI automation clients through a provider-neutral peer model.</summary>
[SuppressMessage("Maintainability", "SST1202", Justification = "Retains the WPF AutomationPeer member layout.")]
[SuppressMessage("Design", "CA1024", Justification = "GetParent is a method in the WPF AutomationPeer surface.")]
[SuppressMessage("Maintainability", "SST1438", Justification = "No-op members keep the WPF surface until the automation event pipeline exists.")]
[SuppressMessage("Style", "SST1420", Justification = "The protected constructor matches the WPF AutomationPeer surface.")]
public abstract class AutomationPeer : Threading.DispatcherObject
{
    /// <summary>Stands in for the child list of a peer known to have no children. It is never handed out, so nobody can add to it.</summary>
    private static readonly List<AutomationPeer> NoChildren = [];

    /// <summary>Stores the peer that supplies the events for this peer.</summary>
    private AutomationPeer? _eventsSource;

    /// <summary>Stores the parent recorded when this peer was last returned as a child.</summary>
    private AutomationPeer? _parent;

    /// <summary>Stores the cached child peers.</summary>
    private List<AutomationPeer>? _children;

    /// <summary>Stores the provider that presents this peer to pattern code.</summary>
    private AutomationPeerProvider? _provider;

    /// <summary>Initializes a new instance of the <see cref="AutomationPeer"/> class.</summary>
    protected AutomationPeer()
    {
    }

    /// <summary>Gets or sets the peer that supplies the automation events for this peer.</summary>
    public AutomationPeer? EventsSource
    {
        get => _eventsSource;
        set => _eventsSource = value;
    }

    /// <summary>Gets or sets a value that indicates whether the peer hosts a window whose provider is its only child, as the peer of an HWND host does.</summary>
    internal bool IsInteropPeer { get; set; }

    /// <summary>Gets a value that indicates whether the peer represents an HWND host.</summary>
    protected virtual bool IsHwndHost => false;

    /// <summary>Gets the accelerator key of the element.</summary>
    /// <returns>The accelerator key.</returns>
    public string GetAcceleratorKey() => GetAcceleratorKeyCore();

    /// <summary>Gets the accelerator key of the element.</summary>
    /// <returns>The accelerator key.</returns>
    protected abstract string GetAcceleratorKeyCore();

    /// <summary>Gets the access key of the element.</summary>
    /// <returns>The access key.</returns>
    public string GetAccessKey() => GetAccessKeyCore();

    /// <summary>Gets the access key of the element.</summary>
    /// <returns>The access key.</returns>
    protected abstract string GetAccessKeyCore();

    /// <summary>Gets the automation control type of the element.</summary>
    /// <returns>The control type.</returns>
    public AutomationControlType GetAutomationControlType() => GetAutomationControlTypeCore();

    /// <summary>Gets the automation control type of the element.</summary>
    /// <returns>The control type.</returns>
    protected abstract AutomationControlType GetAutomationControlTypeCore();

    /// <summary>Gets the automation identifier of the element.</summary>
    /// <returns>The automation identifier.</returns>
    public string GetAutomationId() => GetAutomationIdCore();

    /// <summary>Gets the automation identifier of the element.</summary>
    /// <returns>The automation identifier.</returns>
    protected abstract string GetAutomationIdCore();

    /// <summary>Gets the bounding rectangle of the element.</summary>
    /// <returns>The bounding rectangle.</returns>
    public Rect GetBoundingRectangle() => GetBoundingRectangleCore();

    /// <summary>Gets the bounding rectangle of the element.</summary>
    /// <returns>The bounding rectangle.</returns>
    protected abstract Rect GetBoundingRectangleCore();

    /// <summary>Gets the part of the bounding rectangle of the element that can be seen.</summary>
    /// <returns>The visible bounding rectangle.</returns>
    internal Rect GetVisibleBoundingRect() => GetVisibleBoundingRectCore();

    /// <summary>Gets the part of the bounding rectangle of the element that can be seen, which is all of it unless a peer knows better.</summary>
    /// <returns>The visible bounding rectangle.</returns>
    internal virtual Rect GetVisibleBoundingRectCore() => GetBoundingRectangle();

    /// <summary>Gets the child peers of this peer.</summary>
    /// <returns>The child peers.</returns>
    public List<AutomationPeer> GetChildren()
    {
        var children = ReadChildren();
        return ReferenceEquals(children, NoChildren) ? [] : children;
    }

    /// <summary>Gets the child peers of this peer.</summary>
    /// <returns>The child peers.</returns>
    protected abstract List<AutomationPeer> GetChildrenCore();

    /// <summary>Gets the class name of the element.</summary>
    /// <returns>The class name.</returns>
    public string GetClassName() => GetClassNameCore();

    /// <summary>Gets the class name of the element.</summary>
    /// <returns>The class name.</returns>
    protected abstract string GetClassNameCore();

    /// <summary>Gets a point on the element that can be clicked.</summary>
    /// <returns>The clickable point.</returns>
    public Point GetClickablePoint() => GetClickablePointCore();

    /// <summary>Gets a point on the element that can be clicked.</summary>
    /// <returns>The clickable point.</returns>
    protected abstract Point GetClickablePointCore();

    /// <summary>Gets the peers controlled by this peer.</summary>
    /// <returns>The controlled peers.</returns>
    public List<AutomationPeer> GetControlledPeers() => GetControlledPeersCore();

    /// <summary>Gets the peers controlled by this peer.</summary>
    /// <returns>The controlled peers.</returns>
    protected virtual List<AutomationPeer> GetControlledPeersCore() => [];

    /// <summary>Gets the heading level of the element.</summary>
    /// <returns>The heading level.</returns>
    public AutomationHeadingLevel GetHeadingLevel() => GetHeadingLevelCore();

    /// <summary>Gets the heading level of the element.</summary>
    /// <returns>The heading level.</returns>
    protected virtual AutomationHeadingLevel GetHeadingLevelCore() => AutomationHeadingLevel.None;

    /// <summary>Gets the help text of the element.</summary>
    /// <returns>The help text.</returns>
    public string GetHelpText() => GetHelpTextCore();

    /// <summary>Gets the help text of the element.</summary>
    /// <returns>The help text.</returns>
    protected abstract string GetHelpTextCore();

    /// <summary>Gets the hosted window wrapper for an HWND host peer.</summary>
    /// <returns>The hosted window wrapper, or null.</returns>
    protected virtual HostedWindowWrapper? GetHostRawElementProviderCore() => null;

    /// <summary>Gets the item status of the element.</summary>
    /// <returns>The item status.</returns>
    public string GetItemStatus() => GetItemStatusCore();

    /// <summary>Gets the item status of the element.</summary>
    /// <returns>The item status.</returns>
    protected abstract string GetItemStatusCore();

    /// <summary>Gets the item type of the element.</summary>
    /// <returns>The item type.</returns>
    public string GetItemType() => GetItemTypeCore();

    /// <summary>Gets the item type of the element.</summary>
    /// <returns>The item type.</returns>
    protected abstract string GetItemTypeCore();

    /// <summary>Gets the peer that labels this element.</summary>
    /// <returns>The labeling peer, or null.</returns>
    public AutomationPeer? GetLabeledBy() => GetLabeledByCore();

    /// <summary>Gets the peer that labels this element.</summary>
    /// <returns>The labeling peer, or null.</returns>
    protected abstract AutomationPeer? GetLabeledByCore();

    /// <summary>Gets the live region setting of the element.</summary>
    /// <returns>The live setting.</returns>
    public AutomationLiveSetting GetLiveSetting() => GetLiveSettingCore();

    /// <summary>Gets the live region setting of the element.</summary>
    /// <returns>The live setting.</returns>
    protected virtual AutomationLiveSetting GetLiveSettingCore() => AutomationLiveSetting.Off;

    /// <summary>Gets the localized control type of the element.</summary>
    /// <returns>The localized control type.</returns>
    public string GetLocalizedControlType() => GetLocalizedControlTypeCore();

    /// <summary>Gets the localized control type of the element.</summary>
    /// <returns>The localized control type.</returns>
    protected virtual string GetLocalizedControlTypeCore() => string.Empty;

    /// <summary>Gets the name of the element.</summary>
    /// <returns>The name.</returns>
    public string GetName() => GetNameCore();

    /// <summary>Gets the name of the element.</summary>
    /// <returns>The name.</returns>
    protected abstract string GetNameCore();

    /// <summary>Gets the orientation of the element.</summary>
    /// <returns>The orientation.</returns>
    public AutomationOrientation GetOrientation() => GetOrientationCore();

    /// <summary>Gets the orientation of the element.</summary>
    /// <returns>The orientation.</returns>
    protected abstract AutomationOrientation GetOrientationCore();

    /// <summary>Gets the parent peer of this peer.</summary>
    /// <returns>The parent peer, or null.</returns>
    public AutomationPeer? GetParent() => ResolveParent() ?? _parent;

    /// <summary>Finds the parent from the live element tree instead of the cached child lists.</summary>
    /// <returns>The parent peer, or null when the tree cannot say.</returns>
    internal virtual AutomationPeer? ResolveParent() => null;

    /// <summary>Gets the control pattern implementation for the requested pattern.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The pattern implementation, or null when the pattern is not supported.</returns>
    public abstract object? GetPattern(PatternInterface patternInterface);

    /// <summary>Gets the peer at a point within this peer.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The peer at the point, or null.</returns>
    public AutomationPeer? GetPeerFromPoint(Point point) => GetPeerFromPointCore(point);

    /// <summary>Gets the peer at a point within this peer.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The peer at the point, or null.</returns>
    protected virtual AutomationPeer? GetPeerFromPointCore(Point point)
    {
        if (!GetVisibleBoundingRect().Contains(point))
        {
            return null;
        }

        var children = GetChildren();
        for (var index = children.Count - 1; index >= 0; index--)
        {
            if (children[index].GetPeerFromPoint(point) is { } hit)
            {
                return hit;
            }
        }

        return this;
    }

    /// <summary>Gets the position of the element within its set.</summary>
    /// <returns>The one-based position.</returns>
    public int GetPositionInSet() => GetPositionInSetCore();

    /// <summary>Gets the position of the element within its set.</summary>
    /// <returns>The one-based position.</returns>
    protected virtual int GetPositionInSetCore() => 0;

    /// <summary>Gets the size of the set that contains the element.</summary>
    /// <returns>The set size.</returns>
    public int GetSizeOfSet() => GetSizeOfSetCore();

    /// <summary>Gets the size of the set that contains the element.</summary>
    /// <returns>The set size.</returns>
    protected virtual int GetSizeOfSetCore() => 0;

    /// <summary>Gets a value that indicates whether the element has keyboard focus.</summary>
    /// <returns>True when the element has keyboard focus.</returns>
    public bool HasKeyboardFocus() => HasKeyboardFocusCore();

    /// <summary>Gets a value that indicates whether the element has keyboard focus.</summary>
    /// <returns>True when the element has keyboard focus.</returns>
    protected abstract bool HasKeyboardFocusCore();

    /// <summary>Invalidates the peer so that it is recreated on the next request.</summary>
    public void InvalidatePeer() => NotifyInvalidated(AutomationPeerInvalidation.Children);

    /// <summary>Gets a value that indicates whether the element is a content element.</summary>
    /// <returns>True when the element is a content element.</returns>
    public bool IsContentElement() => IsContentElementCore();

    /// <summary>Gets a value that indicates whether the element is a content element.</summary>
    /// <returns>True when the element is a content element.</returns>
    protected abstract bool IsContentElementCore();

    /// <summary>Gets a value that indicates whether the element is a control element.</summary>
    /// <returns>True when the element is a control element.</returns>
    public bool IsControlElement() => IsControlElementCore();

    /// <summary>Gets a value that indicates whether the element is a control element.</summary>
    /// <returns>True when the element is a control element.</returns>
    protected abstract bool IsControlElementCore();

    /// <summary>Gets a value that indicates whether the element is a dialog.</summary>
    /// <returns>True when the element is a dialog.</returns>
    public bool IsDialog() => IsDialogCore();

    /// <summary>Gets a value that indicates whether the element is a dialog.</summary>
    /// <returns>True when the element is a dialog.</returns>
    protected virtual bool IsDialogCore() => false;

    /// <summary>Gets a value that indicates whether the element is enabled.</summary>
    /// <returns>True when the element is enabled.</returns>
    public bool IsEnabled() => IsEnabledCore();

    /// <summary>Gets a value that indicates whether the element is enabled.</summary>
    /// <returns>True when the element is enabled.</returns>
    protected abstract bool IsEnabledCore();

    /// <summary>Gets a value that indicates whether the element can receive keyboard focus.</summary>
    /// <returns>True when the element can receive keyboard focus.</returns>
    public bool IsKeyboardFocusable() => IsKeyboardFocusableCore();

    /// <summary>Gets a value that indicates whether the element can receive keyboard focus.</summary>
    /// <returns>True when the element can receive keyboard focus.</returns>
    protected abstract bool IsKeyboardFocusableCore();

    /// <summary>Gets a value that indicates whether the element is offscreen.</summary>
    /// <returns>True when the element is offscreen.</returns>
    public bool IsOffscreen() => IsOffscreenCore();

    /// <summary>Gets a value that indicates whether the element is offscreen.</summary>
    /// <returns>True when the element is offscreen.</returns>
    protected abstract bool IsOffscreenCore();

    /// <summary>Gets a value that indicates whether the element holds a password.</summary>
    /// <returns>True when the element holds a password.</returns>
    public bool IsPassword() => IsPasswordCore();

    /// <summary>Gets a value that indicates whether the element holds a password.</summary>
    /// <returns>True when the element holds a password.</returns>
    protected abstract bool IsPasswordCore();

    /// <summary>Gets a value that indicates whether the element is required for a form.</summary>
    /// <returns>True when the element is required for a form.</returns>
    public bool IsRequiredForForm() => IsRequiredForFormCore();

    /// <summary>Gets a value that indicates whether the element is required for a form.</summary>
    /// <returns>True when the element is required for a form.</returns>
    protected abstract bool IsRequiredForFormCore();

    /// <summary>Gets a value that indicates whether any automation client is listening for an event.</summary>
    /// <param name="eventId">The event.</param>
    /// <returns>True when a listener exists.</returns>
    public static bool ListenerExists(AutomationEvents eventId) => AutomationPeerObservers.HasListener(eventId);

    /// <summary>Gets the peer for a provider.</summary>
    /// <param name="provider">The provider.</param>
    /// <returns>The peer, or null.</returns>
    protected AutomationPeer? PeerFromProvider(IRawElementProviderSimple provider) => (provider as AutomationPeerProvider)?.Peer;

    /// <summary>Gets the provider for a peer.</summary>
    /// <param name="peer">The peer.</param>
    /// <returns>The provider, or null.</returns>
    protected IRawElementProviderSimple? ProviderFromPeer(AutomationPeer peer)
    {
        ArgumentNullException.ThrowIfNull(peer);
        return peer.GetProvider();
    }

    /// <summary>Raises the asynchronous content loaded event.</summary>
    /// <param name="args">The event data.</param>
    public void RaiseAsyncContentLoadedEvent(AsyncContentLoadedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        RaiseAutomationEvent(AutomationEvents.AsyncContentLoaded);
    }

    /// <summary>Raises an automation event.</summary>
    /// <param name="eventId">The event.</param>
    public void RaiseAutomationEvent(AutomationEvents eventId)
        => AutomationPeerObservers.RaiseEvent(EventsSource ?? this, eventId);

    /// <summary>Raises a notification event.</summary>
    /// <param name="notificationKind">The notification kind.</param>
    /// <param name="notificationProcessing">The notification processing.</param>
    /// <param name="displayString">The text to announce.</param>
    /// <param name="activityId">The activity identifier.</param>
    public void RaiseNotificationEvent(AutomationNotificationKind notificationKind, AutomationNotificationProcessing notificationProcessing, string displayString, string activityId)
        => AutomationPeerObservers.RaiseNotification(EventsSource ?? this, notificationKind, notificationProcessing, displayString, activityId);

    /// <summary>Raises a property changed event.</summary>
    /// <param name="property">The property.</param>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The new value.</param>
    public void RaisePropertyChangedEvent(AutomationProperty property, object oldValue, object newValue)
    {
        ArgumentNullException.ThrowIfNull(property);
        AutomationPeerObservers.RaisePropertyChanged(EventsSource ?? this, property, oldValue, newValue);
    }

    /// <summary>Clears the cached child peers.</summary>
    public void ResetChildrenCache() => InvalidatePeer();

    /// <summary>Raises an automation event that carries data for the in-process client.</summary>
    /// <param name="eventId">The event.</param>
    /// <param name="args">The data that goes with the event.</param>
    internal void RaiseAutomationEvent(AutomationEvents eventId, AutomationEventArgs args)
        => AutomationPeerObservers.RaiseEvent(EventsSource ?? this, eventId, args);

    /// <summary>Gets the provider of the window that this peer hosts, which appears as its only child in the automation tree.</summary>
    /// <returns>The provider, or null when the peer hosts no window.</returns>
    internal virtual InteropAutomationProvider? GetInteropChild() => null;

    /// <summary>Gets the hosted window wrapper of the peer.</summary>
    /// <returns>The hosted window wrapper, or null.</returns>
    internal HostedWindowWrapper? GetHostRawElementProvider() => GetHostRawElementProviderCore();

    /// <summary>Gets the provider that presents this peer, creating it on first use.</summary>
    /// <returns>The provider.</returns>
    internal AutomationPeerProvider GetProvider()
    {
        if (Volatile.Read(ref _provider) is { } existing)
        {
            return existing;
        }

        AutomationPeerProvider created = new(this);
        return Interlocked.CompareExchange(ref _provider, created, null) ?? created;
    }

    /// <summary>Gets the child peers for reading only, without allocating a list for a peer that has none.</summary>
    /// <returns>The cached child peers; the caller must not change them.</returns>
    internal ReadOnlySpan<AutomationPeer> GetChildrenForRead() => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ReadChildren());

    /// <summary>Creates the child list for this peer, or returns null when it has none.</summary>
    /// <returns>The children, or null for a peer with no children.</returns>
    internal virtual List<AutomationPeer>? CreateChildren() => GetChildrenCore();

    /// <summary>Reports that part of the tree at or below this peer changed.</summary>
    /// <param name="invalidation">How much of the tree changed.</param>
    internal void NotifyInvalidated(AutomationPeerInvalidation invalidation)
    {
        if (invalidation != AutomationPeerInvalidation.Data)
        {
            _children = null;
        }

        AutomationPeerObservers.Invalidate(EventsSource ?? this, invalidation);
    }

    /// <summary>Sets keyboard focus to the element.</summary>
    public void SetFocus() => SetFocusCore();

    /// <summary>Sets keyboard focus to the element.</summary>
    protected abstract void SetFocusCore();

    /// <summary>Gets the cached child list, creating it on first use.</summary>
    /// <returns>The children, or the shared empty list for a peer with none. The caller must not hand the shared list out or change it.</returns>
    private List<AutomationPeer> ReadChildren()
    {
        if (_children is { } cached)
        {
            return cached;
        }

        var children = CreateChildren() ?? NoChildren;
        for (var index = 0; index < children.Count; index++)
        {
            children[index]._parent = this;
        }

        _children = children;
        return children;
    }
}
