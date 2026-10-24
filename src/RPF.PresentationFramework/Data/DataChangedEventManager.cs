// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Manages weak listeners for the <see cref="DataSourceProvider.DataChanged"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes a nonsealed DataChangedEventManager with a private constructor; preserve its exact API shape.")]
public class DataChangedEventManager : WeakEventManager
{
    /// <summary>Initializes a new instance of the <see cref="DataChangedEventManager"/> class.</summary>
    private DataChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static DataChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(DataChangedEventManager);
            var manager = (DataChangedEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a listener to the given provider's event.</summary>
    /// <param name="source">The provider to observe.</param>
    /// <param name="listener">The listener to add.</param>
    public static void AddListener(DataSourceProvider source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedAddListener(source, listener);
    }

    /// <summary>Removes a listener from the given provider's event.</summary>
    /// <param name="source">The observed provider, or null for a no-op.</param>
    /// <param name="listener">The listener to remove.</param>
    public static void RemoveListener(DataSourceProvider source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.ProtectedRemoveListener(source, listener);
    }

    /// <summary>Adds a handler to the given provider's event.</summary>
    /// <param name="source">The provider to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddHandler(DataSourceProvider source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedAddHandler(source, handler);
    }

    /// <summary>Removes a handler from the given provider's event.</summary>
    /// <param name="source">The observed provider.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveHandler(DataSourceProvider source, EventHandler<EventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.ProtectedRemoveHandler(source, handler);
    }

    /// <summary>Creates typed storage for the event's listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<EventArgs>();

    /// <summary>Attaches to the provider's data-change event.</summary>
    /// <param name="source">The provider to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (DataSourceProvider)source;
        typedSource.DataChanged += OnDataChanged;
    }

    /// <summary>Detaches from the provider's data-change event.</summary>
    /// <param name="source">The observed provider.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (DataSourceProvider)source;
        typedSource.DataChanged -= OnDataChanged;
    }

    /// <summary>Delivers a provider notification to its weak listeners.</summary>
    /// <param name="sender">The provider that raised the event.</param>
    /// <param name="args">The original notification arguments.</param>
    private void OnDataChanged(object sender, EventArgs args) => DeliverEvent(sender, args);
}

#nullable restore annotations
