// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides a routed-event CLR wrapper that must be bypassed by the schema member invoker.</summary>
public sealed class SchemaEventTarget : UIElement
{
    /// <summary>The custom bubbling routed event exposed by this target.</summary>
    public static readonly RoutedEvent SignalEvent = EventManager.RegisterRoutedEvent(
        nameof(Signal),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(SchemaEventTarget));

    /// <summary>The failure used to prove that the schema invoker bypasses CLR accessors.</summary>
    private const string AccessorInvocationMessage = "The routed-event CLR accessor must not be invoked.";

    /// <summary>Occurs when the custom bubbling event is raised.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "This fixture verifies WPF's RoutedEventHandler registration and dispatch contract.")]
    public event RoutedEventHandler Signal
    {
        add => throw new InvalidOperationException(AccessorInvocationMessage);
        remove => throw new InvalidOperationException(AccessorInvocationMessage);
    }
}
