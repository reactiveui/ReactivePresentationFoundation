// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.UiaCore;

namespace System.Windows.Automation.Provider;

#nullable disable annotations

/// <summary>Connects provider implementations to the platform's accessibility clients.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2311", Justification = "WPF declares these values as public constants.")]
public static class AutomationInteropProvider
{
    /// <summary>The first value of a runtime identifier that the provider framework completes.</summary>
    public const int AppendRuntimeId = 3;

    /// <summary>The number of invalidations after which a whole subtree is reported as changed.</summary>
    public const int InvalidateLimit = 20;

    /// <summary>The object identifier that requests the root provider of a window.</summary>
    public const int RootObjectId = -25;

    /// <summary>The number of item invalidations after which the items are reported as changed together.</summary>
    public const int ItemsInvalidateLimit = 5;

    /// <summary>Stores the platform bridge that receives provider notifications, if one is installed.</summary>
    private static IAutomationInteropSink _sink;

    /// <summary>Gets a value indicating whether any accessibility client is listening for events.</summary>
    public static bool ClientsAreListening => Volatile.Read(ref _sink)?.ClientsAreListening == true || AutomationInteropCore.Current?.ClientsAreListening == true;

    /// <summary>Gets the host provider for a native window: the root provider registered for the handle by a top-level window of this process.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <returns>The host provider, or <see langword="null"/> when no window of this process has the handle.</returns>
    public static IRawElementProviderSimple HostProviderFromHandle(IntPtr hwnd)
    {
        return hwnd == IntPtr.Zero
            ? throw new ArgumentException("hwnd must not be IntPtr.Zero (0) or null.")
            : AutomationRootRegistry.FromHandle(hwnd) ?? AutomationInteropCore.Current?.HostProviderFromHandle(hwnd);
    }

    /// <summary>Answers a native request for a window's provider. Returns zero when the platform has no native request to answer.</summary>
    /// <param name="hwnd">The window handle.</param>
    /// <param name="wParam">The first message parameter.</param>
    /// <param name="lParam">The second message parameter.</param>
    /// <param name="el">The provider for the window.</param>
    /// <returns>The value to return from the window procedure.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1305", Justification = "WPF declares these parameter names, which callers may use as named arguments.")]
    public static IntPtr ReturnRawElementProvider(IntPtr hwnd, IntPtr wParam, IntPtr lParam, IRawElementProviderSimple el)
    {
        if (hwnd == IntPtr.Zero)
        {
            throw new ArgumentException("hwnd must not be IntPtr.Zero (0) or null.");
        }

        ArgumentNullException.ThrowIfNull(el);
        return AutomationInteropCore.Current?.ReturnRawElementProvider(hwnd, wParam, lParam, el) ?? IntPtr.Zero;
    }

    /// <summary>Raises an automation event for a provider.</summary>
    /// <param name="eventId">The event to raise.</param>
    /// <param name="provider">The provider that raises the event.</param>
    /// <param name="e">The event data.</param>
    public static void RaiseAutomationEvent(AutomationEvent eventId, IRawElementProviderSimple provider, AutomationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(eventId);
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(e);
        ValidateEventData(e);
        var sink = Volatile.Read(ref _sink);
        var core = AutomationInteropCore.Current;
        if (sink is null && core is null)
        {
            return;
        }

        var dispatched = UsesSpecializedEventPath(e) || (e is WindowClosedEventArgs && ReferenceEquals(e.EventId, eventId))
            ? e
            : new AutomationEventArgs(eventId);
        sink?.Raise(provider, dispatched);
        core?.RaiseAutomationEvent(eventId, provider, dispatched);
    }

    /// <summary>Raises a property changed event for a provider.</summary>
    /// <param name="element">The provider whose property changed.</param>
    /// <param name="e">The event data.</param>
    public static void RaiseAutomationPropertyChangedEvent(IRawElementProviderSimple element, AutomationPropertyChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(e);
        Volatile.Read(ref _sink)?.Raise(element, e);
        AutomationInteropCore.Current?.RaiseAutomationPropertyChangedEvent(element, e);
    }

    /// <summary>Raises a structure changed event for a provider.</summary>
    /// <param name="provider">The provider whose subtree changed.</param>
    /// <param name="e">The event data.</param>
    public static void RaiseStructureChangedEvent(IRawElementProviderSimple provider, StructureChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(e);
        Volatile.Read(ref _sink)?.Raise(provider, e);
        AutomationInteropCore.Current?.RaiseStructureChangedEvent(provider, e);
    }

    /// <summary>Gets whether a client asked for an event: an in-process client listens for every event, the platform core answers for what its clients requested.</summary>
    /// <param name="eventId">The event identifier.</param>
    /// <returns><see langword="true"/> when a client listens for the event.</returns>
    internal static bool IsEventAdvised(int eventId) =>
        Volatile.Read(ref _sink)?.ClientsAreListening == true || (AutomationInteropCore.Current is { ClientsAreListening: true } core && core.IsEventAdvised(eventId));

    /// <summary>Installs or removes the platform bridge that receives provider notifications.</summary>
    /// <param name="sink">The bridge, or <see langword="null"/> to remove it.</param>
    internal static void SetSink(IAutomationInteropSink sink) => Volatile.Write(ref _sink, sink);

    /// <summary>Checks whether WPF dispatches this payload through a specialized native event function.</summary>
    /// <param name="e">The event data to classify.</param>
    /// <returns>Whether the payload selects a specialized event path.</returns>
    private static bool UsesSpecializedEventPath(AutomationEventArgs e) =>
        ReferenceEquals(e.EventId, AutomationElementIdentifiers.AsyncContentLoadedEvent)
        || ReferenceEquals(e.EventId, AutomationElementIdentifiers.NotificationEvent)
        || ReferenceEquals(e.EventId, AutomationElementIdentifiers.ActiveTextPositionChangedEvent);

    /// <summary>Checks WPF's specialized event identifiers against their corresponding payload types.</summary>
    /// <param name="e">The event data to validate.</param>
    private static void ValidateEventData(AutomationEventArgs e)
    {
        var invalid = (ReferenceEquals(e.EventId, AutomationElementIdentifiers.AsyncContentLoadedEvent) && e is not AsyncContentLoadedEventArgs)
            || (ReferenceEquals(e.EventId, AutomationElementIdentifiers.NotificationEvent) && e is not NotificationEventArgs)
            || (ReferenceEquals(e.EventId, AutomationElementIdentifiers.ActiveTextPositionChangedEvent) && e is not ActiveTextPositionChangedEventArgs)
            || (ReferenceEquals(e.EventId, WindowPatternIdentifiers.WindowClosedEvent) && e is not WindowClosedEventArgs);
        if (!invalid)
        {
            return;
        }

        throw new ArgumentException("The argument 'e' was of an invalid type or had an invalid value.");
    }
}
