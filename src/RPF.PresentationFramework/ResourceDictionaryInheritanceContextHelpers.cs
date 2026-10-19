// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>Provides resource-definition context reconciliation helpers.</summary>
internal static class ResourceDictionaryInheritanceContextHelpers
{
    /// <summary>Stores candidate owners without keeping resource values alive.</summary>
    private static readonly ConditionalWeakTable<DependencyObject, ContextCandidates> Candidates = new();

    /// <summary>Updates one dictionary's candidate and selects the first live definition context.</summary>
    /// <param name="dictionary">The dictionary that stores the resource value.</param>
    /// <param name="owner">The dictionary's principal owner, or <see langword="null"/> when it has none.</param>
    /// <param name="value">The resource value whose inheritance context is reconciled.</param>
    internal static void ReconcileContext(ResourceDictionary dictionary, DependencyObject? owner, DependencyObject value) =>
        Candidates.GetValue(value, static _ => new()).Reconcile(dictionary, owner, value);

    /// <summary>Checks whether an owner collection contains the candidate by identity.</summary>
    /// <param name="owners">The owner collection to scan.</param>
    /// <param name="candidate">The owner identity to locate.</param>
    /// <returns><see langword="true"/> when the candidate is present.</returns>
    internal static bool ContainsOwner(IReadOnlyList<DependencyObject> owners, DependencyObject candidate)
    {
        foreach (var owner in owners)
        {
            if (ReferenceEquals(owner, candidate))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a merged-dictionary snapshot contains a dictionary.</summary>
    /// <param name="dictionaries">The merged dictionary snapshot to scan.</param>
    /// <param name="candidate">The dictionary identity to locate.</param>
    /// <returns><see langword="true"/> when the candidate is present.</returns>
    internal static bool ContainsDictionary(ResourceDictionary[] dictionaries, ResourceDictionary candidate)
    {
        foreach (var dictionary in dictionaries)
        {
            if (ReferenceEquals(dictionary, candidate))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates weak propagation storage for a live owner snapshot.</summary>
    /// <param name="owners">The live owners to store without retaining them.</param>
    /// <returns>A weak reference for each owner, in the supplied order.</returns>
    internal static WeakReference<DependencyObject>[] CreateOwnerReferences(IReadOnlyList<DependencyObject> owners)
    {
        var references = new WeakReference<DependencyObject>[owners.Count];
        for (var index = 0; index < owners.Count; index++)
        {
            references[index] = new(owners[index]);
        }

        return references;
    }

    /// <summary>Resolves the live identities from a weak owner snapshot.</summary>
    /// <param name="references">The weak owner references to resolve.</param>
    /// <returns>The distinct owners that remain alive, in reference order.</returns>
    internal static List<DependencyObject> ResolveOwners(WeakReference<DependencyObject>[] references)
    {
        var owners = new List<DependencyObject>(references.Length);
        foreach (var reference in references)
        {
            if (reference.TryGetTarget(out var owner) && !ContainsOwner(owners, owner))
            {
                owners.Add(owner);
            }
        }

        return owners;
    }

    /// <summary>Tracks weak candidate edges for one resource value.</summary>
    private sealed class ContextCandidates
    {
        /// <summary>The weak dictionary-owner pairs in candidate selection order.</summary>
        private readonly List<Candidate> _candidates = [];

        /// <summary>Updates this dictionary's candidate and applies the selected inheritance context.</summary>
        /// <param name="dictionary">The dictionary that stores the resource value.</param>
        /// <param name="owner">The dictionary's principal owner, or <see langword="null"/> when it has none.</param>
        /// <param name="value">The resource value whose inheritance context is reconciled.</param>
        internal void Reconcile(ResourceDictionary dictionary, DependencyObject? owner, DependencyObject value)
        {
            UpdateCandidate(dictionary, owner);
            ApplySelectedContext(SelectOwner(), value);
        }

        /// <summary>Updates or removes this dictionary's candidate and prunes expired candidates.</summary>
        /// <param name="dictionary">The dictionary whose candidate is updated.</param>
        /// <param name="owner">The current owner, or <see langword="null"/> to remove the candidate.</param>
        private void UpdateCandidate(ResourceDictionary dictionary, DependencyObject? owner)
        {
            var existingIndex = FindCandidateAndPruneExpired(dictionary);
            if (existingIndex >= 0)
            {
                UpdateExistingCandidate(existingIndex, dictionary, owner);
                return;
            }

            AddCandidate(dictionary, owner);
        }

        /// <summary>Finds this dictionary's candidate while removing expired weak pairs.</summary>
        /// <param name="dictionary">The dictionary identity to locate.</param>
        /// <returns>The matching index, or -1 when no candidate remains.</returns>
        private int FindCandidateAndPruneExpired(ResourceDictionary dictionary)
        {
            var existingIndex = -1;
            for (var index = _candidates.Count - 1; index >= 0; index--)
            {
                if (!_candidates[index].TryGet(out var candidateDictionary, out _))
                {
                    _candidates.RemoveAt(index);
                    continue;
                }

                if (ReferenceEquals(candidateDictionary, dictionary))
                {
                    existingIndex = index;
                }
            }

            return existingIndex;
        }

        /// <summary>Replaces or removes the candidate at a known index.</summary>
        /// <param name="index">The index of the existing dictionary candidate.</param>
        /// <param name="dictionary">The dictionary represented by the candidate.</param>
        /// <param name="owner">The replacement owner, or <see langword="null"/> to remove the candidate.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "RCS1208",
            Justification = "Canonical WPF contract: candidate removal and identity replacement remain visibly separate resource-mentoring transitions.")]
        private void UpdateExistingCandidate(int index, ResourceDictionary dictionary, DependencyObject? owner)
        {
            if (owner is null)
            {
                _candidates.RemoveAt(index);
                return;
            }

            if (!_candidates[index].HasOwner(owner))
            {
                _candidates[index] = new(dictionary, owner);
            }
        }

        /// <summary>Adds a candidate when the dictionary currently has an owner.</summary>
        /// <param name="dictionary">The dictionary that stores the resource value.</param>
        /// <param name="owner">The current owner, or <see langword="null"/> when unowned.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "RCS1208",
            Justification = "Canonical WPF contract: an ownerless resource dictionary contributes no inheritance-context candidate.")]
        private void AddCandidate(ResourceDictionary dictionary, DependencyObject? owner)
        {
            if (owner is not null)
            {
                _candidates.Add(new(dictionary, owner));
            }
        }

        /// <summary>Selects the first candidate whose dictionary and owner are still alive.</summary>
        /// <returns>The selected owner, or <see langword="null"/> when no candidates remain live.</returns>
        private DependencyObject? SelectOwner()
        {
            foreach (var candidate in _candidates)
            {
                if (candidate.TryGet(out _, out var owner))
                {
                    return owner;
                }
            }

            return null;
        }

        /// <summary>Applies the selected owner while preserving an unrelated existing context.</summary>
        /// <param name="selected">The first live candidate owner.</param>
        /// <param name="value">The resource value whose context is reconciled.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "SST1204",
            Justification = "Canonical WPF contract: context application remains adjacent to candidate selection so promotion order is explicit.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "RCS1208",
            Justification = "Canonical WPF contract: a selected owner is applied only after any stale sealed inheritance context is removed.")]
        private static void ApplySelectedContext(DependencyObject? selected, DependencyObject value)
        {
            var current = value.InheritanceContext;
            if (ShouldRemoveCurrentContext(value, current, selected))
            {
                RemoveCurrentContext(value, current);
                current = value.InheritanceContext;
            }

            if (current is null && selected?.ProvideSelfAsInheritanceContext(value, null) == true)
            {
                value.IsInheritanceContextSealed = true;
            }
        }

        /// <summary>Determines whether the sealed context differs from the selected owner.</summary>
        /// <param name="value">The resource value being checked.</param>
        /// <param name="current">The value's current inheritance context.</param>
        /// <param name="selected">The selected candidate owner.</param>
        /// <returns><see langword="true"/> when the prior context should be removed.</returns>
        private static bool ShouldRemoveCurrentContext(
            DependencyObject value,
            DependencyObject? current,
            DependencyObject? selected) =>
            value.IsInheritanceContextSealed && !ReferenceEquals(current, selected);

        /// <summary>Unseals and removes the prior dictionary-provided inheritance context.</summary>
        /// <param name="value">The resource value whose context is removed.</param>
        /// <param name="current">The current inheritance context, if any.</param>
        private static void RemoveCurrentContext(DependencyObject value, DependencyObject? current)
        {
            value.IsInheritanceContextSealed = false;
            _ = current?.RemoveSelfAsInheritanceContext(value, null);
        }
    }

    /// <summary>Represents a weak dictionary-owner candidate pair.</summary>
    /// <param name="dictionary">The dictionary that contributes the candidate context.</param>
    /// <param name="owner">The candidate owner for that dictionary.</param>
    private sealed class Candidate(ResourceDictionary dictionary, DependencyObject owner)
    {
        /// <summary>The dictionary target without extending its lifetime.</summary>
        private readonly WeakReference<ResourceDictionary> _dictionary = new(dictionary);

        /// <summary>The owner target without extending its lifetime.</summary>
        private readonly WeakReference<DependencyObject> _owner = new(owner);

        /// <summary>Checks whether this pair currently refers to the supplied owner.</summary>
        /// <param name="owner">The owner identity to compare.</param>
        /// <returns><see langword="true"/> when the candidate owner matches.</returns>
        internal bool HasOwner(DependencyObject owner) => _owner.TryGetTarget(out var candidate) && ReferenceEquals(candidate, owner);

        /// <summary>Resolves both weak targets when the candidate pair remains alive.</summary>
        /// <param name="dictionary">The resolved dictionary, or null when either target expired.</param>
        /// <param name="owner">The resolved owner, or null when either target expired.</param>
        /// <returns><see langword="true"/> when both targets were resolved.</returns>
        internal bool TryGet(out ResourceDictionary dictionary, out DependencyObject owner)
        {
            if (_dictionary.TryGetTarget(out var candidateDictionary) && _owner.TryGetTarget(out var candidateOwner))
            {
                dictionary = candidateDictionary;
                owner = candidateOwner;
                return true;
            }

            dictionary = null!;
            owner = null!;
            return false;
        }
    }
}
