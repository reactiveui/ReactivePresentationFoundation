// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Name scope completion and adapter behavior adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable
using System.Runtime.InteropServices;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Registers object names and completes assignments that require forward references.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Indexes unresolved direct and reparse names in the native graph's bucket order.</summary>
    private readonly Dictionary<string, List<NameFixup>> _fixupsByName = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Preserves native FIFO ordering across completion notifications.</summary>
    private readonly Queue<(NameFixup Fixup, ObjectFrame Parent)> _readyNameFixups = new();

    /// <summary>Retains objects awaiting their descendants after leaving the live stack.</summary>
    private readonly Dictionary<object, ObjectFrame> _deferredObjects = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Retains the objects that were incomplete when final reparses began.</summary>
    private readonly HashSet<object> _uninitializedAtParseEnd = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Counts active fixup callbacks that must return before their targets initialize.</summary>
    private readonly Dictionary<object, int> _inFlightFixupTargets = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the scope visible to services after the live root is popped.</summary>
    private WriterNameScope ServiceNameScope => _scopeDepth == 0 ? _externalNameScope : _nameScope;

    /// <summary>Preserves the construction context when conversion returns another token.</summary>
    /// <param name="fixup">The consumed assignment token.</param>
    /// <param name="next">The replacement token.</param>
    private static void TransferInitializationFixup(NameFixup fixup, NameFixup next)
    {
        if (!fixup.IsInitializationValueFixup)
        {
            return;
        }

        next.IsInitializationValueFixup = !next.Direct;
        next.InitializationFrame = fixup.InitializationFrame;
        next.InitializationType = fixup.InitializationType;
        next.ConverterInput = fixup.ConverterInput;
        next.InitializationFrame.Instance = next;
    }

    /// <summary>Adds an assignment to the object and unresolved-name indexes together.</summary>
    /// <param name="fixup">The new assignment dependency.</param>
    private void AddNameFixup(NameFixup fixup)
    {
        _fixups.Add(fixup);
        foreach (var name in fixup.RemainingNames)
        {
            ref var dependencies = ref CollectionsMarshal.GetValueRefOrAddDefault(_fixupsByName, name, out _);
            dependencies ??= new();
            dependencies.Add(fixup);
        }
    }

    /// <summary>Consumes an assignment before its callbacks can reenter the writer.</summary>
    /// <param name="fixup">The assignment being removed.</param>
    /// <returns>Whether the assignment was still pending.</returns>
    private bool RemoveNameFixup(NameFixup fixup)
    {
        if (!_fixups.Remove(fixup))
        {
            return false;
        }

        foreach (var name in fixup.RemainingNames.ToArray())
        {
            RemoveFixupName(fixup, name);
        }

        return true;
    }

    /// <summary>Consumes one satisfied name independently of the token's other dependencies.</summary>
    /// <param name="fixup">The assignment requiring the name.</param>
    /// <param name="name">The name whose dependency is being consumed.</param>
    private void RemoveFixupName(NameFixup fixup, string name)
    {
        _ = fixup.RemainingNames.Remove(name);
        if (!_fixupsByName.TryGetValue(name, out var dependencies))
        {
            return;
        }

        _ = dependencies.Remove(fixup);
        if (dependencies.Count != 0)
        {
            return;
        }

        _ = _fixupsByName.Remove(name);
    }

    /// <summary>Checks direct and transitive initialization dependencies by object identity.</summary>
    /// <param name="instance">The object whose properties are being initialized.</param>
    /// <returns>Whether initialization still depends on unresolved values.</returns>
    private bool HasObjectDependencies(object instance)
    {
        if (instance is null)
        {
            return false;
        }

        if (HasReadyNameFixupTarget(instance) ||
            _inFlightFixupTargets.ContainsKey(instance) ||
            _fixups.Exists(fixup => ReferenceEquals(fixup.GraphTarget?.Instance, instance)))
        {
            return true;
        }

        var frame = FindInitializationFrame(instance);

        return frame?.CompletingInitialization == true || frame?.UnresolvedChildren?.Exists(child =>
            _deferredObjects.ContainsKey(child)) == true;
    }

    /// <summary>Checks queued assignments for a destination identity.</summary>
    /// <param name="instance">The destination identity.</param>
    /// <returns>Whether a queued assignment targets the object.</returns>
    private bool HasReadyNameFixupTarget(object instance)
    {
        foreach (var work in _readyNameFixups)
        {
            if (ReferenceEquals((work.Parent ?? work.Fixup.GraphTarget)?.Instance, instance))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the live or retained initialization scope for an object identity.</summary>
    /// <param name="instance">The object being initialized.</param>
    /// <returns>The matching scope, if one is available.</returns>
    private ObjectFrame FindInitializationFrame(object instance)
    {
        foreach (var candidate in _frames)
        {
            if (ReferenceEquals(candidate.Instance, instance))
            {
                return candidate;
            }
        }

        _ = _deferredObjects.TryGetValue(instance, out var frame);
        return frame;
    }

    /// <summary>Captures a completed scope that still has initialization dependencies.</summary>
    /// <param name="frame">The scope being completed.</param>
    private void RetainDeferredObject(ObjectFrame frame)
    {
        if (!HasObjectDependencies(frame.Instance))
        {
            return;
        }

        frame.EndLineNumber = _lineNumber;
        frame.EndLinePosition = _linePosition;
        _deferredObjects[frame.Instance] = frame;
    }

    /// <summary>Connects an ordinary child scope to its parent's initialization.</summary>
    /// <param name="parent">The containing scope.</param>
    /// <param name="child">The child awaiting initialization.</param>
    private void TrackChildDependency(ObjectFrame parent, object child)
    {
        if (parent is null || child is null || !_deferredObjects.ContainsKey(child))
        {
            return;
        }

        (parent.UnresolvedChildren ??= new()).Add(child);
    }

    /// <summary>Completes off-stack objects after their last dependency and pending add.</summary>
    private void CompleteDeferredObjects()
    {
        bool progressed;
        do
        {
            progressed = false;
            foreach (var pair in new List<KeyValuePair<object, ObjectFrame>>(_deferredObjects))
            {
                var frame = pair.Value;
                if (!_deferredObjects.TryGetValue(pair.Key, out var current) || !ReferenceEquals(current, frame) ||
                    _frames.Contains(frame) || frame.CompletingInitialization || HasObjectDependencies(pair.Key))
                {
                    continue;
                }

                FinishDeferredObject(pair.Key, frame);
                progressed = true;
            }
        }
        while (progressed);
    }

    /// <summary>Finishes one consumed deferred initialization before notifying its parent.</summary>
    /// <param name="instance">The object's identity.</param>
    /// <param name="frame">The saved completion scope.</param>
    /// <param name="final">Whether name resolution has reached the final graph pass.</param>
    private void FinishDeferredObject(object instance, ObjectFrame frame, bool final = false)
    {
        frame.CompletingInitialization = true;
        FlushPendingCollection(frame);
        if (!frame.Retrieved && !frame.Initialized)
        {
            using (OverrideRuntimeLineInfo(frame.EndLineNumber, frame.EndLinePosition))
            {
                _initializationRuntime.Initialize(this, frame.Type, frame.Instance, false);
            }

            frame.Initialized = true;
            OnAfterEndInit(frame.Instance);
        }

        if (frame.DeferredMarkupFixup is { } markupFixup && RemoveNameFixup(markupFixup))
        {
            if (final)
            {
                if (markupFixup.Provider is WriterServiceProvider provider)
                {
                    provider.CompleteNameResolution();
                }

                _ = ResolveAndAssignFixup(markupFixup, true, false);
            }
            else
            {
                _readyNameFixups.Enqueue((markupFixup, null));
            }
        }

        _ = _deferredObjects.Remove(instance);
        frame.CompletingInitialization = false;
        if (final)
        {
            return;
        }

        ResolveDependenciesTo(instance, frame.RegisteredName);
    }

    /// <summary>Collects distinct unresolved names in the dependency closure of an extension.</summary>
    /// <param name="instance">The object whose dependencies are inspected.</param>
    /// <param name="names">The ordered distinct names accumulated so far.</param>
    /// <param name="visited">The identities already inspected.</param>
    private void CollectMarkupDependentNames(object instance, List<string> names, HashSet<object> visited)
    {
        if (instance is null || !visited.Add(instance))
        {
            return;
        }

        if (instance is NameFixup token)
        {
            CollectMarkupFixupNames(token, names, visited);
            return;
        }

        foreach (var fixup in _fixups.ToArray())
        {
            if (ReferenceEquals(fixup.GraphTarget?.Instance, instance))
            {
                CollectMarkupFixupNames(fixup, names, visited);
            }
        }

        CollectMarkupChildNames(instance, names, visited);
    }

    /// <summary>Collects a token's names before descending into a delayed first evaluation.</summary>
    /// <param name="fixup">The unresolved assignment token.</param>
    /// <param name="names">The ordered distinct names accumulated so far.</param>
    /// <param name="visited">The identities already inspected.</param>
    private void CollectMarkupFixupNames(NameFixup fixup, List<string> names, HashSet<object> visited)
    {
        foreach (var name in fixup.RemainingNames)
        {
            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }

        CollectMarkupDependentNames(fixup.DeferredMarkupFrame?.Instance, names, visited);
    }

    /// <summary>Collects names in ordinary structural and pending collection descendants.</summary>
    /// <param name="instance">The containing object or collection.</param>
    /// <param name="names">The ordered distinct names accumulated so far.</param>
    /// <param name="visited">The identities already inspected.</param>
    private void CollectMarkupChildNames(object instance, List<string> names, HashSet<object> visited)
    {
        var children = FindInitializationFrame(instance)?.UnresolvedChildren;
        if (children is not null)
        {
            foreach (var child in children)
            {
                CollectMarkupDependentNames(child, names, visited);
            }
        }

        if (!_pendingCollectionAdds.TryGetValue(instance, out var pending))
        {
            return;
        }

        foreach (var add in pending.Adds)
        {
            CollectMarkupDependentNames(add.Key, names, visited);
            CollectMarkupDependentNames(add.Value, names, visited);
        }
    }

    /// <summary>Processes eligible first evaluations before reporting remaining cycles.</summary>
    private void DrainDeferredMarkupEvaluations()
    {
        bool progressed;
        do
        {
            progressed = false;
            foreach (var fixup in _fixups.ToArray())
            {
                if (fixup.DeferredMarkupFrame is not { } frame || !_fixups.Contains(fixup))
                {
                    continue;
                }

                HashSet<object> visiting = [with(comparer: ReferenceEqualityComparer.Instance)];
                _ = CompleteFinalObjectDependency(frame.Instance, visiting);
                progressed |= !_fixups.Contains(fixup);
            }
        }
        while (progressed);
    }

    /// <summary>Rejects dependency cycles containing a first markup evaluation.</summary>
    private void VerifyDeferredMarkupCycles()
    {
        var pending = _fixups.FindAll(static fixup => fixup.DeferredMarkupFrame is not null && fixup.Member is not null);
        if (!pending.Exists(fixup => IsCyclicDeferredMarkupFrame(fixup.DeferredMarkupFrame)))
        {
            return;
        }

        var message = new System.Text.StringBuilder(
            "Cannot call MarkupExtension.ProvideValue because of a cyclical dependency. " +
            "Properties inside a MarkupExtension cannot reference objects that reference the result of the MarkupExtension. " +
            "The affected MarkupExtensions are:");
        foreach (var fixup in pending)
        {
            _ = message.AppendLine();
            AppendDeferredMarkupCycleDescription(message, fixup.DeferredMarkupFrame);
        }

        throw new XamlObjectWriterException(message.ToString());
    }

    /// <summary>Traverses unresolved dependencies while allowing cycles containing only ordinary objects.</summary>
    /// <param name="origin">The first evaluation whose dependency closure is inspected.</param>
    /// <param name="instance">The current object identity.</param>
    /// <param name="visited">The identities already inspected for this first evaluation.</param>
    /// <returns>Whether a dependency leads back to the first evaluation.</returns>
    private bool HasDeferredMarkupCycle(object origin, object instance, HashSet<object> visited)
    {
        if (instance is null || !visited.Add(instance))
        {
            return false;
        }

        return HasMarkupChildCycle(origin, FindInitializationFrame(instance), visited) ||
            HasMarkupCollectionCycle(origin, instance, visited) || HasMarkupFirstRunCycle(origin, instance, visited);
    }

    /// <summary>Inspects structural child dependencies for a markup cycle.</summary>
    /// <param name="origin">The first evaluation being inspected.</param>
    /// <param name="frame">The retained or live construction scope.</param>
    /// <param name="visited">The identities already inspected.</param>
    /// <returns>Whether a structural child reaches the first evaluation.</returns>
    private bool HasMarkupChildCycle(object origin, ObjectFrame frame, HashSet<object> visited)
    {
        if (frame?.UnresolvedChildren is null)
        {
            return false;
        }

        foreach (var child in frame.UnresolvedChildren)
        {
            if (IsMarkupCycleEdge(origin, child, visited))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Inspects collection keys and items for a markup cycle.</summary>
    /// <param name="origin">The first evaluation being inspected.</param>
    /// <param name="instance">The collection destination.</param>
    /// <param name="visited">The identities already inspected.</param>
    /// <returns>Whether a pending add reaches the first evaluation.</returns>
    private bool HasMarkupCollectionCycle(object origin, object instance, HashSet<object> visited)
    {
        if (!_pendingCollectionAdds.TryGetValue(instance, out var pending))
        {
            return false;
        }

        foreach (var add in pending.Adds)
        {
            if (IsMarkupCycleEdge(origin, add.Key, visited) || IsMarkupCycleEdge(origin, add.Value, visited))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Inspects delayed first evaluations assigned to the current object.</summary>
    /// <param name="origin">The first evaluation being inspected.</param>
    /// <param name="instance">The assignment destination.</param>
    /// <param name="visited">The identities already inspected.</param>
    /// <returns>Whether a first evaluation reaches the origin.</returns>
    private bool HasMarkupFirstRunCycle(object origin, object instance, HashSet<object> visited)
    {
        foreach (var fixup in _fixups.ToArray())
        {
            if (fixup.DeferredMarkupFrame is { } frame && ReferenceEquals(fixup.GraphTarget?.Instance, instance) &&
                IsMarkupCycleEdge(origin, frame.Instance, visited, true))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Follows a concrete object or reserved first-evaluation collection slot.</summary>
    /// <param name="origin">The first evaluation being inspected.</param>
    /// <param name="value">The dependency object or pending slot.</param>
    /// <param name="visited">The identities already inspected.</param>
    /// <param name="firstRun">Whether this edge requires the extension result rather than its object identity.</param>
    /// <returns>Whether this edge leads back to the first evaluation.</returns>
    private bool IsMarkupCycleEdge(object origin, object value, HashSet<object> visited, bool firstRun = false)
    {
        if (value is NameFixup token)
        {
            value = token.DeferredMarkupFrame?.Instance;
            firstRun = token.DeferredMarkupFrame is not null;
        }

        return (firstRun && ReferenceEquals(origin, value)) || HasDeferredMarkupCycle(origin, value, visited);
    }

    /// <summary>Drains ordinary object cycles in deepest-first order after final name resolution.</summary>
    private void CompleteFinalObjectDependencies()
    {
        HashSet<object> visiting = [with(comparer: ReferenceEqualityComparer.Instance)];
        _ = CompleteFinalObjectDependency(Current?.Instance, visiting);
        foreach (var instance in new List<object>(_deferredObjects.Keys))
        {
            _ = CompleteFinalObjectDependency(instance, visiting);
        }
    }

    /// <summary>Visits an ordinary dependency, ignoring a revisited edge within the same traversal.</summary>
    /// <param name="instance">The dependency being traversed.</param>
    /// <param name="visiting">The active identity path, separate from executing callbacks.</param>
    /// <returns>Whether every unresolved token and descendant was processed.</returns>
    private bool CompleteFinalObjectDependency(object instance, HashSet<object> visiting)
    {
        if (instance is null || !visiting.Add(instance))
        {
            return true;
        }

        try
        {
            _ = _deferredObjects.TryGetValue(instance, out var frame);
            if (IsCyclicDeferredMarkupFrame(frame))
            {
                return false;
            }

            if (!CompleteFinalMarkupDependencies(instance, visiting) || IsFinalDependencyBlocked(instance, frame))
            {
                return false;
            }

            if (!CompleteFinalChildDependencies(frame, visiting))
            {
                return false;
            }

            if (IsDeferredFrameOffStack(instance, frame))
            {
                FinishDeferredObject(instance, frame, true);
            }

            return true;
        }
        finally
        {
            _ = visiting.Remove(instance);
        }
    }

    /// <summary>Checks whether a pending first evaluation participates in a result dependency cycle.</summary>
    /// <param name="frame">The retained extension scope.</param>
    /// <returns>Whether the extension must remain unevaluated.</returns>
    private bool IsCyclicDeferredMarkupFrame(ObjectFrame frame)
    {
        if (frame?.DeferredMarkupFixup is null)
        {
            return false;
        }

        HashSet<object> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        return HasDeferredMarkupCycle(frame.Instance, frame.Instance, visited);
    }

    /// <summary>Finishes deferred first evaluations targeting an ordinary dependency.</summary>
    /// <param name="instance">The destination identity.</param>
    /// <param name="visiting">The active dependency traversal.</param>
    /// <returns>Whether all first evaluations were able to finish.</returns>
    private bool CompleteFinalMarkupDependencies(object instance, HashSet<object> visiting)
    {
        foreach (var fixup in _fixups.ToArray())
        {
            if (fixup.DeferredMarkupFrame is { } extensionFrame &&
                ReferenceEquals(fixup.GraphTarget?.Instance, instance) &&
                !CompleteFinalObjectDependency(extensionFrame.Instance, visiting))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks callbacks and assignment tokens still blocking final initialization.</summary>
    /// <param name="instance">The destination identity.</param>
    /// <param name="frame">The retained initialization scope.</param>
    /// <returns>Whether initialization must remain pending.</returns>
    private bool IsFinalDependencyBlocked(object instance, ObjectFrame frame) =>
        HasReadyNameFixupTarget(instance) ||
        _inFlightFixupTargets.ContainsKey(instance) || frame?.CompletingInitialization == true ||
        _fixups.Exists(fixup => ReferenceEquals(fixup.GraphTarget?.Instance, instance));

    /// <summary>Checks whether a retained initialization still belongs to this off-stack scope.</summary>
    /// <param name="instance">The object identity.</param>
    /// <param name="frame">The captured scope.</param>
    /// <returns>Whether this traversal should finish initialization.</returns>
    private bool IsDeferredFrameOffStack(object instance, ObjectFrame frame) =>
        frame is not null && _deferredObjects.ContainsKey(instance) && !_frames.Contains(frame);

    /// <summary>Visits structural children before completing their parent.</summary>
    /// <param name="frame">The retained parent frame, if any.</param>
    /// <param name="visiting">The active ordinary dependency path.</param>
    /// <returns>Whether every structural child can complete.</returns>
    private bool CompleteFinalChildDependencies(ObjectFrame frame, HashSet<object> visiting)
    {
        if (frame?.UnresolvedChildren is null)
        {
            return true;
        }

        foreach (var child in frame.UnresolvedChildren.ToArray())
        {
            if (!CompleteFinalObjectDependency(child, visiting))
            {
                return false;
            }

            var index = frame.UnresolvedChildren.FindIndex(candidate => ReferenceEquals(candidate, child));
            if (index >= 0)
            {
                frame.UnresolvedChildren.RemoveAt(index);
            }
        }

        return true;
    }

    /// <summary>Resolves a name and reports whether its object completed initialization.</summary>
    /// <param name="name">The requested name.</param>
    /// <param name="allowUninitialized">Whether an active object can be returned.</param>
    /// <param name="initialized">Receives whether the resolved object finished initialization.</param>
    /// <param name="scope">The service scope, or null for the current graph.</param>
    /// <returns>The resolved object permitted by the requested initialization policy.</returns>
    private object ResolveName(string name, bool allowUninitialized, out bool initialized, WriterNameScope scope = null)
    {
        var value = (scope ?? _nameScope).Resolve(name);
        initialized = value is not null && !HasObjectDependencies(value) &&
            !(allowUninitialized && _uninitializedAtParseEnd.Contains(value));
        initialized = initialized && !IsOnUninitializedFrame(value);

        return initialized || allowUninitialized ? value : null;
    }

    /// <summary>Checks whether a resolved object is still initializing on the live stack.</summary>
    /// <param name="value">The object resolved by name.</param>
    /// <returns>Whether its live initialization has not completed.</returns>
    private bool IsOnUninitializedFrame(object value)
    {
        foreach (var frame in _frames)
        {
            if (ReferenceEquals(frame.Instance, value) && !frame.Initialized)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Completes available name assignments and rejects final unresolved references.</summary>
    /// <param name="final">Whether graph completion requires every reference to resolve.</param>
    private void ResolveFixups(bool final)
    {
        if (final && _readyNameFixups.Count != 0)
        {
            ResolveAvailableFixupWaves();
        }

        if (final)
        {
            foreach (var instance in _deferredObjects.Keys)
            {
                _ = _uninitializedAtParseEnd.Add(instance);
            }

            CompleteDirectFixups();
        }

        if (final)
        {
            foreach (var fixup in _fixups.ToArray())
            {
                if (fixup.DeferredMarkupFrame is not null || !_fixups.Contains(fixup))
                {
                    continue;
                }

                PrepareFinalFixup(fixup);
                _ = ResolveAndAssignFixup(fixup, true, true);
            }

            DrainDeferredMarkupEvaluations();
            VerifyDeferredMarkupCycles();
            CompleteFinalObjectDependencies();
            return;
        }

        ResolveAvailableFixupWaves();
    }

    /// <summary>Consumes only the name bucket made available by this completion event.</summary>
    /// <param name="instance">The completed object identity.</param>
    /// <param name="name">The name registered for that identity.</param>
    private void ResolveDependenciesTo(object instance, string name)
    {
        QueueCompletedChildDependencies(instance);
        if (name is null || !_fixupsByName.TryGetValue(name, out var dependencies))
        {
            return;
        }

        foreach (var fixup in dependencies.ToArray())
        {
            if (!_fixups.Contains(fixup) || !ReferenceEquals(instance, fixup.Scope.Resolve(name)))
            {
                continue;
            }

            if (fixup.Direct)
            {
                fixup.ReferencedObject = instance;
            }

            RemoveFixupName(fixup, name);
            if (fixup.RemainingNames.Count == 0 && fixup.DeferredMarkupFrame is null && RemoveNameFixup(fixup))
            {
                _readyNameFixups.Enqueue((fixup, null));
            }
        }
    }

    /// <summary>Queues structural edges before named edges from the same completion.</summary>
    /// <param name="instance">The completed child identity.</param>
    private void QueueCompletedChildDependencies(object instance)
    {
        HashSet<ObjectFrame> parents = new(_frames);
        parents.UnionWith(_deferredObjects.Values);
        foreach (var parent in parents)
        {
            if (parent.UnresolvedChildren is null ||
                parent.UnresolvedChildren.RemoveAll(child => ReferenceEquals(child, instance)) == 0)
            {
                continue;
            }

            _readyNameFixups.Enqueue((null, parent));
        }
    }

    /// <summary>Drains ready siblings before processing dependencies appended by their callbacks.</summary>
    private void ResolveAvailableFixupWaves()
    {
        do
        {
            while (_readyNameFixups.TryDequeue(out var work))
            {
                if (work.Parent is { } parent)
                {
                    if (IsDeferredFrameOffStack(parent.Instance, parent) && !HasObjectDependencies(parent.Instance))
                    {
                        FinishDeferredObject(parent.Instance, parent);
                    }

                    continue;
                }

                var fixup = work.Fixup;
                _ = ResolveAndAssignFixup(fixup, true, false);
                var frame = fixup.InitializationFrame;
                if (!fixup.Direct && frame?.RegisteredName is not null && !_frames.Contains(frame))
                {
                    ResolveDependenciesTo(frame.Instance, frame.RegisteredName);
                }

                CompleteDeferredObjects();
            }

            CompleteDeferredObjects();
        }
        while (_readyNameFixups.Count != 0);
    }

    /// <summary>Consumes a final reparse token and disables additional token requests.</summary>
    /// <param name="fixup">The final assignment token.</param>
    private void PrepareFinalFixup(NameFixup fixup)
    {
        _ = RemoveNameFixup(fixup);
        if (fixup.Provider is not WriterServiceProvider provider)
        {
            return;
        }

        provider.CompleteNameResolution();
    }

    /// <summary>Consumes direct dependencies in the persistent name index's enumeration order.</summary>
    /// <returns>The direct assignments, removed before each callback is invoked.</returns>
    private IEnumerable<NameFixup> GetRemainingDirectFixups()
    {
        foreach (var name in new List<string>(_fixupsByName.Keys))
        {
            if (!_fixupsByName.TryGetValue(name, out var dependencies))
            {
                continue;
            }

            var index = 0;
            while (index < dependencies.Count)
            {
                var fixup = dependencies[index];
                if (!fixup.Direct)
                {
                    index++;
                    continue;
                }

                if (RemoveNameFixup(fixup))
                {
                    yield return fixup;
                }
                else
                {
                    index++;
                }
            }
        }
    }

    /// <summary>Drains simple references before reporting unresolved names at graph completion.</summary>
    private void CompleteDirectFixups()
    {
        List<NameFixup> unresolved = new();
        foreach (var fixup in GetRemainingDirectFixups())
        {
            var value = ResolveAndAssignFixup(fixup, unresolved.Count == 0, true);
            if (value is null)
            {
                unresolved.Add(fixup);
            }
        }

        if (unresolved.Count == 0)
        {
            return;
        }

        List<string> messages = [];
        foreach (var fixup in unresolved)
        {
            var message = $"Unresolved reference '{fixup.Names[0]}'.";
            if (fixup.LineNumber != 0)
            {
                if (fixup.LinePosition != 0)
                {
                    message += string.Create(System.Globalization.CultureInfo.CurrentCulture, $"'' Line number '{fixup.LineNumber}' and line position '{fixup.LinePosition}'.");
                }

                message += string.Create(System.Globalization.CultureInfo.CurrentCulture, $"'' Line number '{fixup.LineNumber}'.");
            }

            messages.Add(message);
        }

        throw new XamlObjectWriterException(string.Join(Environment.NewLine, messages));
    }

    /// <summary>Keeps a consumed token's target incomplete until its resolution callbacks return.</summary>
    /// <param name="fixup">The consumed assignment token.</param>
    /// <param name="assign">Whether earlier unresolved references still permit assignment.</param>
    /// <param name="retainDependency">Whether final resolution must retain the referenced child edge.</param>
    /// <returns>The resolved value, or null when a direct reference is missing.</returns>
    private object ResolveAndAssignFixup(NameFixup fixup, bool assign, bool retainDependency)
    {
        using var lineInfo = OverrideRuntimeLineInfo(fixup.LineNumber, fixup.LinePosition);
        var target = fixup.GraphTarget?.Instance;
        if (target is not null)
        {
            _ = _inFlightFixupTargets.TryGetValue(target, out var count);
            _inFlightFixupTargets[target] = count + 1;
        }

        try
        {
            if (fixup.DeferredMarkupFrame is not null)
            {
                return CompleteDeferredMarkupExtension(fixup);
            }

            var value = ReadResolvedFixupValue(fixup);
            if (!fixup.Direct && value is NameFixup next)
            {
                TransferInitializationFixup(fixup, next);

                TransferDeferredMarkupFixup(fixup, next, fixup.Extension);
                return value;
            }

            if (assign && (!fixup.Direct || value is not null))
            {
                AssignResolvedFixup(fixup, value);
                if (retainDependency)
                {
                    // Final references retain their child edge after the assignment token is consumed.
                    TrackChildDependency(fixup.GraphTarget, value);
                }
            }

            return value;
        }
        finally
        {
            ReleaseFixupTarget(target);
        }
    }

    /// <summary>Resolves a reference or invokes a delayed extension through the runtime exception boundary.</summary>
    /// <param name="fixup">The consumed assignment token with its original service context.</param>
    /// <returns>The named object or the extension's new value.</returns>
    private object ReadResolvedFixupValue(NameFixup fixup)
    {
        if (fixup.Direct)
        {
            return fixup.ReferencedObject ?? fixup.Scope.Resolve(fixup.Names[0]);
        }

        if (fixup.IsInitializationValueFixup)
        {
            return ConvertConstructionValue(
                fixup.InitializationFrame,
                fixup.InitializationType.TypeConverter,
                fixup.ConverterInput,
                XamlLanguage.Initialization,
                fixup.InitializationType.Name,
                (WriterServiceProvider)fixup.Provider);
        }

        if (fixup.IsPropertyValueFixup)
        {
            var descriptor = fixup.Member.TypeConverter;
            if (descriptor == XamlLanguage.String.TypeConverter || descriptor == XamlLanguage.Object.TypeConverter)
            {
                return fixup.ConverterInput;
            }

            var converter = descriptor?.ConverterInstance;
            return converter is null
                ? fixup.ConverterInput
                : ConvertScalar(converter, (WriterServiceProvider)fixup.Provider, fixup.Member, fixup.ConverterInput);
        }

        return fixup.Extension is { } extension ? _initializationRuntime.ProvideValue(this, extension, fixup.Provider) : null;
    }

    /// <summary>Releases one active callback while preserving nested callbacks for the same target.</summary>
    /// <param name="target">The identity captured before invoking resolution callbacks.</param>
    private void ReleaseFixupTarget(object target)
    {
        if (target is null)
        {
            return;
        }

        var count = _inFlightFixupTargets[target];
        if (count == 1)
        {
            _ = _inFlightFixupTargets.Remove(target);
        }
        else
        {
            _inFlightFixupTargets[target] = count - 1;
        }
    }

    /// <summary>Updates a queued slot or applies a resolved ordinary member.</summary>
    /// <param name="fixup">The assignment token.</param>
    /// <param name="value">The resolved value.</param>
    private void AssignResolvedFixup(NameFixup fixup, object value)
    {
        if (fixup.InitializationFrame is { } initializationFrame)
        {
            initializationFrame.Instance = value;
            initializationFrame.Initialized = true;
            if (initializationFrame.PendingInitializationName is { } name)
            {
                try
                {
                    initializationFrame.PendingInitializationNameScope.RegisterName(name, value);
                }
                catch (Exception error) when (!IsCriticalUriContextError(error))
                {
                    // WPF attaches the saved target context, whose line coordinates default to zero.
                    using var lineInfo = OverrideRuntimeLineInfo(0, 0);
                    throw RuntimeWriterError($"Could not register named object. {error.Message}", error);
                }

                initializationFrame.RegisteredName = name;
                initializationFrame.PendingInitializationName = null;
            }
        }

        if (fixup.Member is null)
        {
            _result = value;
            return;
        }

        if (fixup.PendingCollectionFrame is null)
        {
            AssignMember(fixup.Target, fixup.Member, value, fixup.Key);
            return;
        }

        var pending = GetPendingAdd(fixup);

        if (fixup.Member == XamlLanguage.Key)
        {
            pending.ResolveKey(value);
        }
        else
        {
            pending.ResolveValue(value);
        }
    }

    /// <summary>Locates a token's pending slot through the collection equality bucket.</summary>
    /// <param name="fixup">The token carrying the collection and original slot index.</param>
    /// <returns>The queued add currently at that index.</returns>
    private PendingCollectionAdd GetPendingAdd(NameFixup fixup) =>
        _pendingCollectionAdds[fixup.PendingCollectionFrame.Instance].Adds[fixup.PendingCollectionIndex];

    /// <summary>Creates a graph scope while preserving the provided scope's adapter identity.</summary>
    /// <returns>The private graph scope or the shared registration scope.</returns>
    private WriterNameScope CreateGraphNameScope() => _settings.RegisterNamesOnExternalNamescope
        ? _externalNameScope
        : new(_externalNameScope, false);

    /// <summary>Captures the current scope references for one event registration.</summary>
    /// <param name="handler">The subscribed callback.</param>
    /// <param name="scope">The live or saved scope visible to the subscribing provider.</param>
    private void AddNameScopeCompletionSubscriber(EventHandler handler, WriterNameScope scope) =>
        (_scopeCompleteSubscribers ??= new()).Add(new(handler, scope));

    /// <summary>Removes the first matching registration independently of its service provider.</summary>
    /// <param name="handler">The callback to remove.</param>
    private void RemoveNameScopeCompletionSubscriber(EventHandler handler)
    {
        var subscriber = _scopeCompleteSubscribers.Find(candidate => candidate.Handler == handler);
        if (subscriber is null)
        {
            return;
        }

        _ = _scopeCompleteSubscribers.Remove(subscriber);
    }

    /// <summary>Notifies the retained registrations after successful graph completion.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1022", Justification = "WPF allocates fresh EventArgs for each completion wave and shares that instance only within the wave.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1204", Justification = "WPF allocates fresh EventArgs for each completion wave and shares that instance only within the wave.")]
    private void RaiseNameScopeCompletion()
    {
        if (_scopeCompleteSubscribers is null)
        {
            return;
        }

        var args = new EventArgs();
        foreach (var subscriber in _scopeCompleteSubscribers)
        {
            subscriber.Handler(new CompletedNameResolver(subscriber.Scope), args);
        }
    }

    /// <summary>Resolves completed names through captured scopes independently of writer progress.</summary>
    private sealed class CompletedNameResolver : IXamlNameResolver
    {
        /// <summary>The live scope references captured by a single registration.</summary>
        private readonly WriterNameScope _scope;

        /// <summary>Initializes a new instance of the <see cref="CompletedNameResolver"/> class.</summary>
        /// <param name="scope">The captured completed scope.</param>
        internal CompletedNameResolver(WriterNameScope scope) => _scope = scope;

        /// <inheritdoc/>
        public event EventHandler OnNameScopeInitializationComplete
        {
            add
            {
            }

            remove
            {
            }
        }

        /// <inheritdoc/>
        public bool IsFixupTokenAvailable => false;

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names) => null;

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly) => null;

        /// <inheritdoc/>
        public object Resolve(string name) => _scope.Resolve(name);

        /// <inheritdoc/>
        public object Resolve(string name, out bool isFullyInitialized)
        {
            var value = Resolve(name);
            isFullyInitialized = value is not null;
            return value;
        }

        /// <inheritdoc/>
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => _scope.Entries;
    }

    /// <summary>Combines graph registrations with a persistent external scope adapter.</summary>
    private sealed class WriterNameScope : INameScope
    {
        /// <summary>The enclosing graph scope or the caller's provided scope.</summary>
        private readonly INameScope _external;

        /// <summary>Whether this scope delegates its registrations to the provided scope.</summary>
        private readonly bool _registerExternal;

        /// <summary>The names belonging to a private graph scope.</summary>
        private readonly Dictionary<string, object> _names = [with(comparer: StringComparer.Ordinal)];

        /// <summary>The registrations tracked by an adapter for a plain name scope.</summary>
        private readonly List<string> _registeredNames = new();

        /// <summary>Initializes a new instance of the <see cref="WriterNameScope"/> class.</summary>
        /// <param name="external">The enclosing graph scope or provided external scope.</param>
        /// <param name="registerExternal">Whether registrations delegate to the provided scope.</param>
        internal WriterNameScope(INameScope external, bool registerExternal)
        {
            _external = external;
            _registerExternal = registerExternal;
        }

        /// <summary>Gets the native dictionary identity when the provided scope already implements it.</summary>
        internal INameScope RootScope => _registerExternal && _external is INameScopeDictionary ? _external : this;

        /// <summary>Gets a nearest-first snapshot of the currently visible names.</summary>
        internal IEnumerable<KeyValuePair<string, object>> Entries
        {
            get
            {
                List<KeyValuePair<string, object>> entries = new();
                HashSet<string> names = [with(comparer: StringComparer.Ordinal)];
                foreach (var pair in EnumerateEntries())
                {
                    if (names.Add(pair.Key))
                    {
                        entries.Add(pair);
                    }
                }

                return entries;
            }
        }

        /// <inheritdoc/>
        public object FindName(string name)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ValidateAdapterName(name);
                }

                return _external.FindName(name);
            }

            return !string.IsNullOrEmpty(name) && _names.TryGetValue(name, out var value) ? value : null;
        }

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ArgumentNullException.ThrowIfNull(name);
                    ArgumentNullException.ThrowIfNull(scopedElement);
                    ValidateAdapterName(name);
                    if (!IsValidRegistrationName(name))
                    {
                        throw new ArgumentException($"'{name}' name is not valid for identifier.");
                    }

                    _registeredNames.Add(name);
                }

                _external.RegisterName(name, scopedElement);
                return;
            }

            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(scopedElement);
            if (_names.TryGetValue(name, out var prior) && !ReferenceEquals(prior, scopedElement))
            {
                throw new ArgumentException($"The name '{name}' is already registered.", nameof(name));
            }

            _names[name] = scopedElement;
        }

        /// <inheritdoc/>
        public void UnregisterName(string name)
        {
            if (_registerExternal)
            {
                if (_external is not INameScopeDictionary)
                {
                    ValidateAdapterName(name);
                }

                _external.UnregisterName(name);
                _ = _registeredNames.Remove(name);
                return;
            }

            _ = _names.Remove(name);
        }

        /// <summary>Resolves a name through this scope and its enclosing scope.</summary>
        /// <param name="name">The requested name.</param>
        /// <returns>The nearest available named value.</returns>
        internal object Resolve(string name) => FindName(name) ?? (_external is WriterNameScope scope ? scope.Resolve(name) : null);

        /// <summary>Checks registrations before attempting an early fixup.</summary>
        /// <param name="name">The required name.</param>
        /// <returns>Whether this graph registered the name.</returns>
        internal bool Contains(string name) => _registerExternal ? _external.FindName(name) is not null : _names.ContainsKey(name);

        /// <summary>Validates lookup and removal names before consulting a plain external scope.</summary>
        /// <param name="name">The requested name.</param>
        private static void ValidateAdapterName(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (name.Length != 0)
            {
                return;
            }

            throw new ArgumentException("Name cannot be an empty string.");
        }

        /// <summary>Checks the canonical UTF-16 identifier grammar used for scope registrations.</summary>
        /// <param name="name">The nonempty candidate name.</param>
        /// <returns>Whether every character is permitted at its position.</returns>
        private static bool IsValidRegistrationName(string name)
        {
            for (var index = 0; index < name.Length; index++)
            {
                var category = char.GetUnicodeCategory(name[index]);
                var startsIdentifier = IsIdentifierStart(name[index], category);
                var extendsIdentifier = IsIdentifierExtension(category);
                if (!startsIdentifier && (index == 0 || !extendsIdentifier))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Checks the categories permitted at the beginning of an identifier.</summary>
        /// <param name="character">The UTF-16 character.</param>
        /// <param name="category">The character's Unicode category.</param>
        /// <returns>Whether the character starts a name.</returns>
        private static bool IsIdentifierStart(char character, System.Globalization.UnicodeCategory category) => character == '_' || category is
            System.Globalization.UnicodeCategory.UppercaseLetter or
            System.Globalization.UnicodeCategory.LowercaseLetter or
            System.Globalization.UnicodeCategory.TitlecaseLetter or
            System.Globalization.UnicodeCategory.OtherLetter or
            System.Globalization.UnicodeCategory.LetterNumber;

        /// <summary>Checks the additional categories permitted after the first character.</summary>
        /// <param name="category">The character's Unicode category.</param>
        /// <returns>Whether the character extends a name.</returns>
        private static bool IsIdentifierExtension(System.Globalization.UnicodeCategory category) => category is
            System.Globalization.UnicodeCategory.NonSpacingMark or
            System.Globalization.UnicodeCategory.SpacingCombiningMark or
            System.Globalization.UnicodeCategory.ModifierLetter or
            System.Globalization.UnicodeCategory.DecimalDigitNumber;

        /// <summary>Enumerates dictionaries in scope order without flattening their identities.</summary>
        /// <returns>The live values visible in each dictionary.</returns>
        private IEnumerable<KeyValuePair<string, object>> EnumerateEntries()
        {
            if (_registerExternal)
            {
                if (_external is INameScopeDictionary dictionary)
                {
                    foreach (var pair in dictionary)
                    {
                        yield return pair;
                    }
                }
                else
                {
                    foreach (var name in _registeredNames)
                    {
                        yield return new(name, _external.FindName(name));
                    }
                }

                yield break;
            }

            foreach (var pair in _names)
            {
                yield return pair;
            }

            if (_external is WriterNameScope scope)
            {
                foreach (var pair in scope.Entries)
                {
                    yield return pair;
                }
            }
        }
    }

    /// <summary>Retains a registration's callback and live scope references.</summary>
    /// <param name="Handler">The callback subscribed through a writer service.</param>
    /// <param name="Scope">The graph scope visible when the callback was registered.</param>
    private sealed record NameScopeCompletionSubscriber(EventHandler Handler, WriterNameScope Scope);
}
