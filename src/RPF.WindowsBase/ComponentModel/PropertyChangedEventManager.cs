// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Windows;

namespace System.ComponentModel;

#nullable disable annotations

/// <summary>Manages weak listeners for the <see cref="INotifyPropertyChanged.PropertyChanged"/> event.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1225", Justification = "WPF exposes a nonsealed PropertyChangedEventManager with a private constructor; preserve its exact API shape.")]
public class PropertyChangedEventManager : WeakEventManager
{
    /// <summary>The reserved dictionary key for the combined delivery cache.</summary>
    private const string AllListenersKey = "<All Listeners>";

    /// <summary>The property keys whose removal must wait until direct enumeration has ended.</summary>
    private readonly List<string> _toRemove = [];

    /// <summary>The combined snapshot awaiting publication after successful delivery.</summary>
    private ListenerList _proposedAllListenersList;

    /// <summary>Initializes a new instance of the <see cref="PropertyChangedEventManager"/> class.</summary>
    private PropertyChangedEventManager()
    {
    }

    /// <summary>Gets the event manager registered on the current thread.</summary>
    private static PropertyChangedEventManager CurrentManager
    {
        get
        {
            var managerType = typeof(PropertyChangedEventManager);
            var manager = (PropertyChangedEventManager)GetCurrentManager(managerType);
            if (manager is null)
            {
                manager = new();
                SetCurrentManager(managerType, manager);
            }

            return manager;
        }
    }

    /// <summary>Adds a listener for the given source and property.</summary>
    /// <param name="source">The source to observe.</param>
    /// <param name="listener">The listener to add.</param>
    /// <param name="propertyName">The property name, or an empty string to observe every property.</param>
    public static void AddListener(INotifyPropertyChanged source, IWeakEventListener listener, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.AddListener(source, propertyName, listener, null);
    }

    /// <summary>Removes a listener for the given source and property.</summary>
    /// <param name="source">The observed source, or null for a no-op.</param>
    /// <param name="listener">The listener to remove.</param>
    /// <param name="propertyName">The property name, or an empty string for the all-property registration.</param>
    public static void RemoveListener(INotifyPropertyChanged source, IWeakEventListener listener, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(listener);
        CurrentManager.RemoveListener(source, propertyName, listener, null);
    }

    /// <summary>Adds a handler for the given source and property.</summary>
    /// <param name="source">The source to observe.</param>
    /// <param name="handler">The handler to add.</param>
    /// <param name="propertyName">The property name, or an empty string to observe every property.</param>
    public static void AddHandler(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.AddListener(source, propertyName, null, handler);
    }

    /// <summary>Removes a handler for the given source and property.</summary>
    /// <param name="source">The observed source.</param>
    /// <param name="handler">The handler to remove.</param>
    /// <param name="propertyName">The property name, or an empty string for the all-property registration.</param>
    public static void RemoveHandler(INotifyPropertyChanged source, EventHandler<PropertyChangedEventArgs> handler, string propertyName)
    {
        ArgumentNullException.ThrowIfNull(handler);
        CurrentManager.RemoveListener(source, propertyName, null, handler);
    }

    /// <summary>Creates typed storage for property-change listeners and handlers.</summary>
    /// <returns>A new listener list.</returns>
    protected override ListenerList NewListenerList() => new ListenerList<PropertyChangedEventArgs>();

    /// <summary>Attaches to the source's property-change event.</summary>
    /// <param name="source">The source to observe.</param>
    protected override void StartListening(object source)
    {
        var typedSource = (INotifyPropertyChanged)source;
        typedSource.PropertyChanged += OnPropertyChanged;
    }

    /// <summary>Detaches from the source's property-change event.</summary>
    /// <param name="source">The observed source.</param>
    protected override void StopListening(object source)
    {
        var typedSource = (INotifyPropertyChanged)source;
        typedSource.PropertyChanged -= OnPropertyChanged;
    }

    /// <summary>Purges dead registrations and detaches sources with no property buckets.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="data">The source's property dictionary.</param>
    /// <param name="purgeAll">Whether all source data is being discarded.</param>
    /// <returns>Whether dead registrations or the entire source entry were removed.</returns>
    protected override bool Purge(object source, object data, bool purgeAll)
    {
        var foundDirt = false;
        if (!purgeAll)
        {
            var dictionary = (HybridDictionary)data;
            foundDirt = CompatibilitySwitches.EnableWeakEventMemoryImprovements
                ? PurgeDictionaryDirect(source, dictionary, out var isEmpty)
                : PurgeDictionary(source, dictionary, out isEmpty);
            if (isEmpty)
            {
                purgeAll = true;
                if (source is not null)
                {
                    Remove(source);
                }
            }
            else if (foundDirt)
            {
                InvalidateCache(dictionary);
            }
        }

        if (purgeAll)
        {
            if (source is not null)
            {
                StopListening(source);
            }

            foundDirt = true;
        }

        return foundDirt;
    }

    /// <summary>Appends the original live entries from one list to a combined snapshot.</summary>
    /// <param name="source">The list whose registrations are copied.</param>
    /// <param name="destination">The combined delivery snapshot.</param>
    private static void AppendEntries(ListenerList source, ListenerList destination)
    {
        var count = source.Count;
        for (var index = 0; index < count; index++)
        {
            destination.AddEntry(source.GetEntry(index));
        }
    }

    /// <summary>Builds a property-specific snapshot followed by wildcard registrations.</summary>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="propertyName">The nonempty raised property name.</param>
    /// <returns>The ordered listeners for this notification.</returns>
    private static ListenerList GetPropertyListeners(HybridDictionary dictionary, string propertyName)
    {
        var listeners = (ListenerList<PropertyChangedEventArgs>)dictionary[propertyName];
        var genericListeners = (ListenerList<PropertyChangedEventArgs>)dictionary[string.Empty];
        if (genericListeners is null)
        {
            return listeners ?? ListenerList.Empty;
        }

        if (listeners is null)
        {
            return genericListeners;
        }

        var combined = new ListenerList<PropertyChangedEventArgs>(listeners.Count + genericListeners.Count);
        AppendEntries(listeners, combined);
        AppendEntries(genericListeners, combined);
        return combined;
    }

    /// <summary>Purges property buckets using a snapshot of the dictionary keys.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="isEmpty">Whether only the reserved cache entry remains.</param>
    /// <returns>Whether any dead listener entries were purged.</returns>
    private static bool PurgeDictionary(object source, HybridDictionary dictionary, out bool isEmpty)
    {
        var dictionaryKeys = dictionary.Keys;
        var keys = new string[dictionaryKeys.Count];
        dictionaryKeys.CopyTo(keys, 0);
        var ignoredKeys = 0;
        var foundDirt = false;
        for (var index = keys.Length - 1; index >= 0; index--)
        {
            var key = keys[index];
            if (key == AllListenersKey)
            {
                ignoredKeys++;
                continue;
            }

            if (PurgeProperty(source, dictionary, key, ref foundDirt))
            {
                dictionary.Remove(key);
            }
        }

        isEmpty = dictionary.Count == ignoredKeys;
        return foundDirt;
    }

    /// <summary>Purges a single property list, publishing its writable clone before mutation.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="propertyName">The dictionary key being examined.</param>
    /// <param name="foundDirt">Whether any dead registrations have been removed.</param>
    /// <returns>Whether this property bucket should be removed.</returns>
    private static bool PurgeProperty(object source, HybridDictionary dictionary, string propertyName, ref bool foundDirt)
    {
        if (source is null)
        {
            return true;
        }

        var list = (ListenerList)dictionary[propertyName];
        if (ListenerList.PrepareForWriting(ref list))
        {
            dictionary[propertyName] = list;
        }

        foundDirt |= list.Purge();
        return list.IsEmpty;
    }

    /// <summary>Publishes cloned property buckets after direct enumeration has finished.</summary>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="toInstall">The changed clones, or null when no clone changed.</param>
    private static void InstallPropertyClones(HybridDictionary dictionary, HybridDictionary toInstall)
    {
        if (toInstall is null)
        {
            return;
        }

        var enumerator = toInstall.GetEnumerator();
        while (enumerator.MoveNext())
        {
            dictionary[(string)enumerator.Key] = (ListenerList)enumerator.Value;
        }
    }

    /// <summary>Purges one directly enumerated property bucket without publishing a clone during iteration.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="enumerator">The enumerator positioned at the property bucket.</param>
    /// <param name="toInstall">The lazily allocated collection of changed clones.</param>
    /// <param name="foundDirt">Whether any dead registrations have been removed.</param>
    /// <returns>Whether this property bucket should be removed.</returns>
    private static bool PurgePropertyDirect(
        object source,
        IDictionaryEnumerator enumerator,
        ref HybridDictionary toInstall,
        ref bool foundDirt)
    {
        if (source is null)
        {
            return true;
        }

        var list = (ListenerList)enumerator.Value;
        var inUse = ListenerList.PrepareForWriting(ref list);
        var isChanged = list.Purge();
        foundDirt |= isChanged;
        if (inUse && isChanged)
        {
            toInstall ??= new HybridDictionary();
            toInstall[(string)enumerator.Key] = list;
        }

        return list.IsEmpty;
    }

    /// <summary>Adds either a weak listener or a handler to a writable property bucket.</summary>
    /// <param name="list">The writable list.</param>
    /// <param name="listener">The legacy listener, when no handler is supplied.</param>
    /// <param name="handler">The handler, or null for a legacy listener.</param>
    private static void AddRegistration(ListenerList list, IWeakEventListener listener, EventHandler<PropertyChangedEventArgs> handler)
    {
        if (handler is not null)
        {
            ((ListenerList<PropertyChangedEventArgs>)list).AddHandler(handler);
        }
        else
        {
            list.Add(listener);
        }
    }

    /// <summary>Removes either a weak listener or a handler from a writable property bucket.</summary>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="propertyName">The registration's property name.</param>
    /// <param name="listener">The legacy listener, when no handler is supplied.</param>
    /// <param name="handler">The handler, or null for a legacy listener.</param>
    private static void RemoveRegistration(
        HybridDictionary dictionary,
        string propertyName,
        IWeakEventListener listener,
        EventHandler<PropertyChangedEventArgs> handler)
    {
        var list = (ListenerList)dictionary[propertyName];
        if (list is null)
        {
            return;
        }

        if (ListenerList.PrepareForWriting(ref list))
        {
            dictionary[propertyName] = list;
        }

        if (handler is not null)
        {
            ((ListenerList<PropertyChangedEventArgs>)list).RemoveHandler(handler);
        }
        else
        {
            list.Remove(listener);
        }

        if (!list.IsEmpty)
        {
            return;
        }

        dictionary.Remove(propertyName);
    }

    /// <summary>Purges directly and defers both empty-key removal and changed-clone publication.</summary>
    /// <param name="source">The live source, or null when it has been collected.</param>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <param name="isEmpty">Whether only the reserved cache entry remains.</param>
    /// <returns>Whether any dead listener entries were purged.</returns>
    private bool PurgeDictionaryDirect(object source, HybridDictionary dictionary, out bool isEmpty)
    {
        System.Diagnostics.Debug.Assert(_toRemove.Count == 0, "The deferred removal list should be empty.");
        HybridDictionary toInstall = null;
        var ignoredKeys = 0;
        var foundDirt = false;
        var enumerator = dictionary.GetEnumerator();
        while (enumerator.MoveNext())
        {
            var key = (string)enumerator.Key;
            if (key == AllListenersKey)
            {
                ignoredKeys++;
                continue;
            }

            if (PurgePropertyDirect(source, enumerator, ref toInstall, ref foundDirt))
            {
                _toRemove.Add(key);
            }
        }

        RemoveDeferredProperties(dictionary);
        InstallPropertyClones(dictionary, toInstall);
        isEmpty = dictionary.Count == ignoredKeys;
        return foundDirt;
    }

    /// <summary>Drains empty property keys before clones are installed and releases retained storage.</summary>
    /// <param name="dictionary">The source's property dictionary.</param>
    private void RemoveDeferredProperties(HybridDictionary dictionary)
    {
        if (_toRemove.Count == 0)
        {
            return;
        }

        foreach (var key in _toRemove)
        {
            dictionary.Remove(key);
        }

        _toRemove.Clear();
        _toRemove.TrimExcess();
    }

    /// <summary>Installs the source dictionary before subscribing and adding the registration.</summary>
    /// <param name="source">The original source.</param>
    /// <param name="propertyName">The registration's property name.</param>
    /// <param name="listener">The legacy listener, when no handler is supplied.</param>
    /// <param name="handler">The handler, or null for a legacy listener.</param>
    private void AddListener(INotifyPropertyChanged source, string propertyName, IWeakEventListener listener, EventHandler<PropertyChangedEventArgs> handler)
    {
        using (WriteLock)
        {
            var dictionary = GetOrCreateDictionary(source);
            var list = (ListenerList)dictionary[propertyName];
            if (list is null)
            {
                list = new ListenerList<PropertyChangedEventArgs>();
                dictionary[propertyName] = list;
            }

            if (ListenerList.PrepareForWriting(ref list))
            {
                dictionary[propertyName] = list;
            }

            AddRegistration(list, listener, handler);
            InvalidateCache(dictionary);
            ScheduleCleanup();
        }
    }

    /// <summary>Removes a registration, tests for source detachment, and then invalidates the cache.</summary>
    /// <param name="source">The observed source.</param>
    /// <param name="propertyName">The registration's property name.</param>
    /// <param name="listener">The legacy listener, when no handler is supplied.</param>
    /// <param name="handler">The handler, or null for a legacy listener.</param>
    private void RemoveListener(INotifyPropertyChanged source, string propertyName, IWeakEventListener listener, EventHandler<PropertyChangedEventArgs> handler)
    {
        using (WriteLock)
        {
            var dictionary = (HybridDictionary)this[source];
            if (dictionary is null)
            {
                return;
            }

            RemoveRegistration(dictionary, propertyName, listener, handler);
            if (dictionary.Count == 0)
            {
                StopListening(source);
                Remove(source);
            }

            InvalidateCache(dictionary);
        }
    }

    /// <summary>Gets the existing dictionary or installs one before attaching to the source.</summary>
    /// <param name="source">The source to observe.</param>
    /// <returns>The source's case-insensitive property dictionary.</returns>
    private HybridDictionary GetOrCreateDictionary(INotifyPropertyChanged source)
    {
        var dictionary = (HybridDictionary)this[source];
        if (dictionary is null)
        {
            dictionary = new(caseInsensitive: true);
            this[source] = dictionary;
            StartListening(source);
        }

        return dictionary;
    }

    /// <summary>Discards both the cached aggregate and any proposal awaiting publication.</summary>
    /// <param name="dictionary">The source dictionary being changed.</param>
    private void InvalidateCache(HybridDictionary dictionary)
    {
        dictionary.Remove(AllListenersKey);
        _proposedAllListenersList = null;
    }

    /// <summary>Gets or proposes the combined snapshot for an all-properties notification.</summary>
    /// <param name="dictionary">The source's property dictionary.</param>
    /// <returns>The cached or newly combined listener list.</returns>
    private ListenerList GetAllListeners(HybridDictionary dictionary)
    {
        var list = (ListenerList)dictionary[AllListenersKey];
        if (list is not null)
        {
            return list;
        }

        var size = 0;
        foreach (DictionaryEntry entry in dictionary)
        {
            size += ((ListenerList)entry.Value!).Count;
        }

        list = new ListenerList<PropertyChangedEventArgs>(size);
        foreach (DictionaryEntry entry in dictionary)
        {
            AppendEntries((ListenerList)entry.Value, list);
        }

        _proposedAllListenersList = list;
        return list;
    }

    /// <summary>Looks up the source's delivery list while its caller holds the read lock.</summary>
    /// <param name="sender">The original source.</param>
    /// <param name="propertyName">The raised property name.</param>
    /// <returns>The matching listener snapshot.</returns>
    private ListenerList GetListeners(object sender, string propertyName)
    {
        var dictionary = (HybridDictionary)this[sender];
        if (dictionary is null)
        {
            return ListenerList.Empty;
        }

        return string.IsNullOrEmpty(propertyName) ? GetAllListeners(dictionary) : GetPropertyListeners(dictionary, propertyName);
    }

    /// <summary>Delivers the event outside the table lock and publishes a successful aggregate proposal.</summary>
    /// <param name="sender">The original source.</param>
    /// <param name="args">The original property-change arguments.</param>
    private void OnPropertyChanged(object sender, PropertyChangedEventArgs args)
    {
        ListenerList list;
        var propertyName = args.PropertyName;
        using (ReadLock)
        {
            list = GetListeners(sender, propertyName);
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

        PublishProposedList(sender, list);
    }

    /// <summary>Publishes only the proposal that survived delivery and the write-lock identity recheck.</summary>
    /// <param name="sender">The original source.</param>
    /// <param name="list">The successfully delivered list.</param>
    private void PublishProposedList(object sender, ListenerList list)
    {
        if (!ReferenceEquals(_proposedAllListenersList, list))
        {
            return;
        }

        using (WriteLock)
        {
            if (ReferenceEquals(_proposedAllListenersList, list))
            {
                var dictionary = (HybridDictionary)this[sender];
                dictionary?[AllListenersKey] = list;
                _proposedAllListenersList = null;
            }
        }
    }
}

#nullable restore annotations
