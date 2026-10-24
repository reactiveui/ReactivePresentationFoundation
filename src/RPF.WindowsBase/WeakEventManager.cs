// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Provides weak listener storage and event delivery for event-specific managers.</summary>
public abstract partial class WeakEventManager : DispatcherObject
{
    /// <summary>The base delivery method used to adapt reflected event delegate types.</summary>
    internal static readonly MethodInfo DeliverEventMethodInfo = typeof(WeakEventManager).GetMethod(nameof(DeliverEvent), BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>Represents the target or source of a static event.</summary>
    private static readonly object StaticSource = new();

    /// <summary>The registry captured when this manager was constructed.</summary>
    private readonly EventTable _table;

    /// <summary>Initializes a new instance of the <see cref="WeakEventManager"/> class.</summary>
    protected WeakEventManager() => _table = EventTable.Current;

    /// <summary>Gets a scope that holds the captured table's read lock.</summary>
    protected IDisposable ReadLock => _table.AcquireLock(false);

    /// <summary>Gets a scope that holds the captured table's write lock.</summary>
    protected IDisposable WriteLock => _table.AcquireLock(true);

    /// <summary>Gets or sets the data associated with a source.</summary>
    /// <param name="source">The source whose data is requested.</param>
    /// <returns>The manager-specific data, or null when no entry exists.</returns>
    protected object this[object source]
    {
        get => _table.GetData(this, source);
        set => _table.SetData(this, source, value);
    }

    /// <summary>Gets the manager registered for a named source event on the current thread.</summary>
    /// <param name="eventSourceType">The declared event source type.</param>
    /// <param name="eventName">The case-sensitive public event name.</param>
    /// <returns>The registered manager, or null.</returns>
    internal static WeakEventManager GetCurrentNamedManager(Type eventSourceType, string eventName) => EventTable.Current.GetManager(eventSourceType, eventName);

    /// <summary>Registers a manager for a named source event on the current thread.</summary>
    /// <param name="eventSourceType">The declared event source type.</param>
    /// <param name="eventName">The case-sensitive public event name.</param>
    /// <param name="manager">The manager to register.</param>
    internal static void SetCurrentNamedManager(Type eventSourceType, string eventName, WeakEventManager manager) => EventTable.Current.SetManager(eventSourceType, eventName, manager);

    /// <summary>Gets the manager registered for a type on the current thread.</summary>
    /// <param name="managerType">The event manager type.</param>
    /// <returns>The registered manager, or null.</returns>
    protected static WeakEventManager GetCurrentManager(Type managerType) => EventTable.Current.GetManager(managerType);

    /// <summary>Registers a manager on the current thread.</summary>
    /// <param name="managerType">The event manager type.</param>
    /// <param name="manager">The manager to register.</param>
    protected static void SetCurrentManager(Type managerType, WeakEventManager manager) => EventTable.Current.SetManager(managerType, manager);

    /// <summary>Creates the listener list used for a new source.</summary>
    /// <returns>A new mutable listener list.</returns>
    protected virtual ListenerList NewListenerList() => new();

    /// <summary>Attaches this manager's event handler to a source.</summary>
    /// <param name="source">The source, or null for a static event.</param>
    protected abstract void StartListening(object source);

    /// <summary>Detaches this manager's event handler from a source.</summary>
    /// <param name="source">The source, or null for a static event.</param>
    protected abstract void StopListening(object source);

    /// <summary>Discards the data associated with a source.</summary>
    /// <param name="source">The source whose entry is removed.</param>
    protected void Remove(object source) => _table.RemoveData(this, source);

    /// <summary>Adds a weak listener for the source's event.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="listener">The listener to add.</param>
    protected void ProtectedAddListener(object source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        AddListener(source, listener, null);
    }

    /// <summary>Removes the last matching weak listener.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="listener">The listener to remove.</param>
    protected void ProtectedRemoveListener(object source, IWeakEventListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        RemoveListener(source, listener, null);
    }

    /// <summary>Adds a handler whose target is held weakly.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="handler">The handler to add.</param>
    protected void ProtectedAddHandler(object source, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        AddListener(source, null, handler);
    }

    /// <summary>Removes the last matching handler.</summary>
    /// <param name="source">The event source, or null for a static event.</param>
    /// <param name="handler">The handler to remove.</param>
    protected void ProtectedRemoveHandler(object source, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RemoveListener(source, null, handler);
    }

    /// <summary>Delivers an event using the source's listener snapshot.</summary>
    /// <param name="sender">The event source, or null for a static event.</param>
    /// <param name="args">The original event arguments.</param>
    protected void DeliverEvent(object sender, EventArgs args)
    {
        ListenerList list;
        using (ReadLock)
        {
            list = (ListenerList)_table.GetData(this, sender ?? StaticSource) ?? ListenerList.Empty;
            _ = list.BeginUse();
        }

        try
        {
            DeliverEventToList(sender, args, list);
        }
        finally
        {
            list.EndUse();
        }
    }

    /// <summary>Delivers an event to a caller-supplied list.</summary>
    /// <param name="sender">The original sender.</param>
    /// <param name="args">The original event arguments.</param>
    /// <param name="list">The list already protected against concurrent mutation.</param>
    protected void DeliverEventToList(object sender, EventArgs args, ListenerList list)
    {
        if (!list.DeliverEvent(sender, args, GetType()))
        {
            return;
        }

        ScheduleCleanup();
    }

    /// <summary>Requests cleanup on the captured owner dispatcher.</summary>
    protected void ScheduleCleanup() => _table.ScheduleCleanup();

    /// <summary>Removes dead listener entries and detaches sources whose lists become empty.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="data">The data associated with the source.</param>
    /// <param name="purgeAll">Whether all entries are being removed.</param>
    /// <returns>Whether a stale listener or an empty live-source entry was removed.</returns>
    protected virtual bool Purge(object source, object data, bool purgeAll)
    {
        var foundDirt = false;
        var removeList = purgeAll || source is null;
        if (!removeList)
        {
            var list = (ListenerList)data;
            if (ListenerList.PrepareForWriting(ref list))
            {
                _table.SetData(this, source, list);
            }

            foundDirt = list.Purge();
            removeList = list.IsEmpty;
        }

        if (removeList && source is not null)
        {
            StopListening(source);
            if (!purgeAll)
            {
                _table.RemoveData(this, source);
                foundDirt = true;
            }
        }

        return foundDirt;
    }

    /// <summary>Installs a list before attaching to the source, then adds the requested entry.</summary>
    /// <param name="source">The original event source.</param>
    /// <param name="listener">The listener, when not adding a delegate.</param>
    /// <param name="handler">The delegate, when not adding a listener.</param>
    private void AddListener(object source, IWeakEventListener listener, Delegate handler)
    {
        var sourceKey = source ?? StaticSource;
        using (WriteLock)
        {
            var list = (ListenerList)_table.GetData(this, sourceKey);
            if (list is null)
            {
                list = NewListenerList();
                _table.SetData(this, sourceKey, list);
                StartListening(source);
            }

            if (ListenerList.PrepareForWriting(ref list))
            {
                _table.SetData(this, source, list);
            }

            if (handler is not null)
            {
                list.AddHandler(handler);
            }
            else
            {
                list.Add(listener);
            }

            ScheduleCleanup();
        }
    }

    /// <summary>Removes an entry and detaches after discarding the final source list.</summary>
    /// <param name="source">The original event source.</param>
    /// <param name="listener">The listener, when not removing a delegate.</param>
    /// <param name="handler">The delegate, when not removing a listener.</param>
    private void RemoveListener(object source, IWeakEventListener listener, Delegate handler)
    {
        var sourceKey = source ?? StaticSource;
        using (WriteLock)
        {
            var list = (ListenerList)_table.GetData(this, sourceKey);
            if (list is null)
            {
                return;
            }

            if (ListenerList.PrepareForWriting(ref list))
            {
                _table.SetData(this, sourceKey, list);
            }

            if (handler is not null)
            {
                list.RemoveHandler(handler);
            }
            else
            {
                list.Remove(listener);
            }

            if (list.IsEmpty)
            {
                _table.RemoveData(this, sourceKey);
                StopListening(source);
            }
        }
    }
}
