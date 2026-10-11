// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Mentors resource values from their definition scope through composed ownership.</summary>
public partial class ResourceDictionary
{
    /// <summary>Tracks every live direct or merged ownership edge without retaining its owner.</summary>
    private readonly List<OwnerEdge> _inheritanceOwners = [];

    /// <summary>Remembers the current principal owner without retaining it through an empty dictionary.</summary>
    private WeakReference<DependencyObject>? _inheritanceOwner;

    /// <summary>Tracks resource values that were offered the definition context.</summary>
    private HashSet<DependencyObject>? _contextValues;

    /// <summary>Tracks owners propagated to merged scopes.</summary>
    private WeakReference<DependencyObject>[] _contextOwners = [];

    /// <summary>Tracks merged scopes that received the current owners.</summary>
    private ResourceDictionary[] _contextDictionaries = [];

    /// <summary>Prevents context callbacks from recursively reconciling the same dictionary.</summary>
    private bool _synchronizingContexts;

    /// <summary>Records mutations accepted during a context callback.</summary>
    private bool _contextsPending;

    /// <summary>Adds a direct framework owner idempotently.</summary>
    /// <param name="owner">The framework owner.</param>
    internal void AddOwner(DependencyObject owner) => AddOwner(owner, null);

    /// <summary>Removes a direct framework owner.</summary>
    /// <param name="owner">The former framework owner.</param>
    internal void RemoveOwner(DependencyObject owner) => RemoveOwner(owner, null);

    /// <summary>Reconciles accepted storage before resource observers see a mutation.</summary>
    /// <remarks>Mutations raised by context callbacks are reconciled after the current pass.</remarks>
    internal void SynchronizeInheritanceContexts()
    {
        if (_synchronizingContexts)
        {
            _contextsPending = true;
            return;
        }

        _synchronizingContexts = true;
        try
        {
            do
            {
                _contextsPending = false;
                SynchronizeInheritanceContextsCore();
            }
            while (_contextsPending);
        }
        finally
        {
            _synchronizingContexts = false;
        }
    }

    /// <summary>Adds one ownership edge supplied by a direct scope or merged parent.</summary>
    /// <param name="owner">The owner associated with the edge.</param>
    /// <param name="source">The merged parent supplying the edge, or <see langword="null"/> for a direct owner.</param>
    private void AddOwner(DependencyObject owner, ResourceDictionary? source)
    {
        PruneOwnerEdges();
        foreach (var edge in _inheritanceOwners)
        {
            if (edge.Matches(owner, source))
            {
                return;
            }
        }

        _inheritanceOwners.Add(new(owner, source));
        SynchronizeInheritanceContexts();
    }

    /// <summary>Removes one ownership edge supplied by a direct scope or merged parent.</summary>
    /// <param name="owner">The owner associated with the edge.</param>
    /// <param name="source">The merged parent that supplied the edge, or <see langword="null"/> for a direct owner.</param>
    private void RemoveOwner(DependencyObject owner, ResourceDictionary? source)
    {
        for (var index = _inheritanceOwners.Count - 1; index >= 0; index--)
        {
            if (_inheritanceOwners[index].Matches(owner, source))
            {
                _inheritanceOwners.RemoveAt(index);
            }
        }

        SynchronizeInheritanceContexts();
    }

    /// <summary>Reconciles principal mentoring and all merged ownership edges.</summary>
    /// <remarks>Resource values and merged scopes are updated from one consistent snapshot.</remarks>
    private void SynchronizeInheritanceContextsCore()
    {
        var owners = GetLiveOwners();
        var previousOwners = ResourceDictionaryInheritanceContextHelpers.ResolveOwners(_contextOwners);
        var owner = SelectOwner(owners);
        var values = GetContextValues();

        var previousValues = _contextValues;
        var previousDictionaries = _contextDictionaries;
        var dictionaries = _mergedDictionaries.GetSnapshot();
        _inheritanceOwner = owner is null ? null : new(owner);
        _contextValues = values;
        _contextOwners = ResourceDictionaryInheritanceContextHelpers.CreateOwnerReferences(owners);
        _contextDictionaries = dictionaries;

        ReconcileContextValues(previousValues, values, owner);
        SynchronizeMergedDictionaries(previousOwners, owners, previousDictionaries, dictionaries);
    }

    /// <summary>Selects the prior principal owner when it remains live, or the first current owner.</summary>
    /// <param name="owners">The distinct live owners in ownership-edge order.</param>
    /// <returns>The principal owner, or <see langword="null"/> when the dictionary is unowned.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1859",
        Justification = "Canonical WPF contract: owner selection intentionally consumes the read-only ownership snapshot abstraction used by merged dictionaries.")]
    private DependencyObject? SelectOwner(IReadOnlyList<DependencyObject> owners)
    {
        if (_inheritanceOwner?.TryGetTarget(out var previousOwner) == true &&
            ResourceDictionaryInheritanceContextHelpers.ContainsOwner(owners, previousOwner))
        {
            return previousOwner;
        }

        return owners.Count == 0 ? null : owners[0];
    }

    /// <summary>Captures all distinct, unfrozen dependency-object resource values.</summary>
    /// <returns>The resource values that can receive an inheritance context.</returns>
    private HashSet<DependencyObject> GetContextValues()
    {
        var values = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        foreach (var entry in GetEntriesSnapshot())
        {
            AddContextValue(values, entry.Value);
        }

        return values;
    }

    /// <summary>Adds an eligible resource value to the context snapshot.</summary>
    /// <param name="values">The identity-based resource value set.</param>
    /// <param name="resource">The stored resource value.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1204",
        Justification = "Canonical WPF contract: the resource-value filter remains adjacent to the snapshot construction that defines inheritance-context eligibility.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1208",
        Justification = "Canonical WPF contract: the positive eligibility branch mirrors the dependency-object and unfrozen-Freezable admission rule.")]
    private static void AddContextValue(HashSet<DependencyObject> values, object resource)
    {
        if (resource is DependencyObject value && value is not Freezable { IsFrozen: true })
        {
            _ = values.Add(value);
        }
    }

    /// <summary>Removes stale value candidates and updates current resource value candidates.</summary>
    /// <param name="previousValues">The values offered context during the prior pass, if available.</param>
    /// <param name="values">The values present in the current local snapshot.</param>
    /// <param name="owner">The current principal owner.</param>
    private void ReconcileContextValues(
        HashSet<DependencyObject>? previousValues,
        HashSet<DependencyObject> values,
        DependencyObject? owner)
    {
        if (previousValues is not null)
        {
            foreach (var value in previousValues)
            {
                RemoveStaleContextValue(values, value);
            }
        }

        foreach (var value in values)
        {
            ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, owner, value);
        }
    }

    /// <summary>Removes the dictionary candidate for a value no longer stored locally.</summary>
    /// <param name="values">The current local resource values.</param>
    /// <param name="value">A value from the previous local snapshot.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1208",
        Justification = "Canonical WPF contract: context removal is intentionally expressed only for values absent from the current resource snapshot.")]
    private void RemoveStaleContextValue(HashSet<DependencyObject> values, DependencyObject value)
    {
        if (!values.Contains(value))
        {
            ResourceDictionaryInheritanceContextHelpers.ReconcileContext(this, null, value);
        }
    }

    /// <summary>Updates every current merged scope from the previous and current owner sets.</summary>
    /// <param name="previousOwners">The owner snapshot previously propagated to merged scopes.</param>
    /// <param name="owners">The current live owner snapshot.</param>
    /// <param name="previousDictionaries">The merged dictionary snapshot from the prior pass.</param>
    /// <param name="dictionaries">The current merged dictionary snapshot.</param>
    private void SynchronizeMergedDictionaries(
        IReadOnlyList<DependencyObject> previousOwners,
        IReadOnlyList<DependencyObject> owners,
        ResourceDictionary[] previousDictionaries,
        ResourceDictionary[] dictionaries)
    {
        foreach (var dictionary in previousDictionaries)
        {
            RemoveDetachedDictionaryOwners(dictionary, dictionaries, previousOwners);
        }

        foreach (var dictionary in dictionaries)
        {
            SynchronizeDictionaryOwners(dictionary, previousOwners, owners);
        }
    }

    /// <summary>Removes propagated edges from a dictionary no longer in the merged snapshot.</summary>
    /// <param name="dictionary">The previously merged dictionary.</param>
    /// <param name="dictionaries">The current merged dictionary snapshot.</param>
    /// <param name="previousOwners">The owners previously propagated to the dictionary.</param>
    private void RemoveDetachedDictionaryOwners(
        ResourceDictionary dictionary,
        ResourceDictionary[] dictionaries,
        IReadOnlyList<DependencyObject> previousOwners)
    {
        if (ResourceDictionaryInheritanceContextHelpers.ContainsDictionary(dictionaries, dictionary))
        {
            return;
        }

        foreach (var previousOwner in previousOwners)
        {
            dictionary.RemoveOwner(previousOwner, this);
        }
    }

    /// <summary>Removes obsolete owner edges and adds all current owner edges to one merged dictionary.</summary>
    /// <param name="dictionary">The merged dictionary to update.</param>
    /// <param name="previousOwners">The owners previously propagated to the dictionary.</param>
    /// <param name="owners">The current owners to propagate.</param>
    private void SynchronizeDictionaryOwners(
        ResourceDictionary dictionary,
        IReadOnlyList<DependencyObject> previousOwners,
        IReadOnlyList<DependencyObject> owners)
    {
        foreach (var previousOwner in previousOwners)
        {
            RemoveObsoleteDictionaryOwner(dictionary, owners, previousOwner);
        }

        foreach (var currentOwner in owners)
        {
            dictionary.AddOwner(currentOwner, this);
        }
    }

    /// <summary>Removes a previously propagated owner when it is absent from the current snapshot.</summary>
    /// <param name="dictionary">The merged dictionary to update.</param>
    /// <param name="owners">The current owner snapshot.</param>
    /// <param name="previousOwner">An owner from the previous snapshot.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1208",
        Justification = "Canonical WPF contract: merged-dictionary ownership is removed only when the propagated owner identity is no longer present.")]
    private void RemoveObsoleteDictionaryOwner(
        ResourceDictionary dictionary,
        IReadOnlyList<DependencyObject> owners,
        DependencyObject previousOwner)
    {
        if (!ResourceDictionaryInheritanceContextHelpers.ContainsOwner(owners, previousOwner))
        {
            dictionary.RemoveOwner(previousOwner, this);
        }
    }

    /// <summary>Returns distinct live owners in first-edge order and prunes dead edges.</summary>
    /// <returns>The distinct live owners, ordered by their first ownership edge.</returns>
    private List<DependencyObject> GetLiveOwners()
    {
        PruneOwnerEdges();
        var owners = new List<DependencyObject>(_inheritanceOwners.Count);
        foreach (var edge in _inheritanceOwners)
        {
            if (edge.TryGetOwner(out var owner) && !ResourceDictionaryInheritanceContextHelpers.ContainsOwner(owners, owner))
            {
                owners.Add(owner);
            }
        }

        return owners;
    }

    /// <summary>Prunes edges whose owner or merged parent is no longer alive.</summary>
    /// <remarks>Removing dead edges does not alter the relative order of surviving edges.</remarks>
    private void PruneOwnerEdges()
    {
        for (var index = _inheritanceOwners.Count - 1; index >= 0; index--)
        {
            if (!_inheritanceOwners[index].IsAlive)
            {
                _inheritanceOwners.RemoveAt(index);
            }
        }
    }

    /// <summary>Represents one weak direct or merged owner edge.</summary>
    /// <param name="owner">The owner associated with this edge.</param>
    /// <param name="source">The merged parent that supplied the edge, or <see langword="null"/> for a direct owner.</param>
    private sealed class OwnerEdge(DependencyObject owner, ResourceDictionary? source)
    {
        /// <summary>The owner target without extending its lifetime.</summary>
        private readonly WeakReference<DependencyObject> _owner = new(owner);

        /// <summary>The optional merged parent target without extending its lifetime.</summary>
        private readonly WeakReference<ResourceDictionary>? _source = source is null ? null : new(source);

        /// <summary>Gets whether both the owner and its optional merged parent remain alive.</summary>
        internal bool IsAlive => _owner.TryGetTarget(out _) && IsSourceAlive();

        /// <summary>Checks whether this edge identifies the supplied owner and source.</summary>
        /// <param name="owner">The owner to compare by identity.</param>
        /// <param name="source">The merged parent to compare by identity, or <see langword="null"/> for a direct edge.</param>
        /// <returns><see langword="true"/> when the edge matches both supplied identities.</returns>
        internal bool Matches(DependencyObject owner, ResourceDictionary? source) =>
            _owner.TryGetTarget(out var candidate) && ReferenceEquals(candidate, owner) &&
            MatchesSource(source);

        /// <summary>Resolves this edge's owner when the complete edge is still live.</summary>
        /// <param name="owner">The resolved owner, or null when either weak target has expired.</param>
        /// <returns><see langword="true"/> when the owner was resolved.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "RCS1208",
            Justification = "Canonical WPF contract: a weak ownership edge resolves only while both owner and merged-parent identities remain live.")]
        internal bool TryGetOwner(out DependencyObject owner)
        {
            if (IsAlive && _owner.TryGetTarget(out var candidate))
            {
                owner = candidate;
                return true;
            }

            owner = null!;
            return false;
        }

        /// <summary>Checks whether the optional source has the expected identity and remains alive.</summary>
        /// <param name="source">The expected source, or <see langword="null"/> for a direct edge.</param>
        /// <returns><see langword="true"/> when the source identity matches.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "SST1197",
            Justification = "Canonical WPF contract: direct ownership and merged-parent ownership are deliberately distinct identity branches.")]
        private bool MatchesSource(ResourceDictionary? source)
        {
            if (source is null)
            {
                return _source is null;
            }

            return _source?.TryGetTarget(out var candidate) == true && ReferenceEquals(candidate, source);
        }

        /// <summary>Checks whether the optional merged parent remains alive.</summary>
        /// <returns><see langword="true"/> when the source is absent or its weak target is alive.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "RCS1146",
            Justification = "Canonical WPF contract: a missing merged-parent reference denotes a live direct ownership edge.")]
        private bool IsSourceAlive() => _source is null || _source.TryGetTarget(out _);
    }
}
