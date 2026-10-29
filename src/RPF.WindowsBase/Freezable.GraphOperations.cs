// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Coordinates cloning and immutable publication across shared or cyclic graphs.</summary>
public abstract partial class Freezable
{
    /// <summary>Stores the freeze operation active on this thread.</summary>
    [ThreadStatic]
    private static FreezeSession? _freezeSession;

    /// <summary>Stores the clone operation active on this thread.</summary>
    [ThreadStatic]
    private static CloneSession? _cloneSession;

    /// <summary>Distinguishes base/current copies and frozen-descendant reuse.</summary>
    private enum CloneKind
    {
        /// <summary>Copies local base values into a mutable graph.</summary>
        Base,

        /// <summary>Copies effective current values into a mutable graph.</summary>
        Current,

        /// <summary>Copies base values and reuses frozen descendants.</summary>
        FrozenBase,

        /// <summary>Copies current values and reuses frozen descendants.</summary>
        FrozenCurrent,
    }

    /// <summary>Copies a collection slot independently while preserving references to active ancestors.</summary>
    /// <param name="useCurrentValue">Whether to copy current rather than base values.</param>
    /// <param name="freeze">Whether to share frozen descendants and freeze the result.</param>
    /// <returns>The copied collection item.</returns>
    internal Freezable CloneCollectionItem(bool useCurrentValue, bool freeze)
    {
        var kind = (useCurrentValue, freeze) switch
        {
            (true, true) => CloneKind.FrozenCurrent,
            (true, false) => CloneKind.Current,
            (false, true) => CloneKind.FrozenBase,
            (false, false) => CloneKind.Base,
        };
        return RunClone(kind, independent: true);
    }

    /// <summary>Determines whether a clone variant shares already frozen descendants.</summary>
    /// <param name="kind">The copy variant.</param>
    /// <returns>Whether the result must be frozen.</returns>
    private static bool IsFrozenClone(CloneKind kind) => kind is CloneKind.FrozenBase or CloneKind.FrozenCurrent;

    /// <summary>Executes both feasibility and preparation before publishing frozen state.</summary>
    /// <param name="checking">Whether to stop after checking eligibility.</param>
    /// <returns>Whether every graph node accepts the operation.</returns>
    private bool RunFreeze(bool checking)
    {
        ReadPreamble();
        if (_freezeSession is { } active)
        {
            return active.ProcessNode(this, checking);
        }

        using var graph = new GraphSnapshot(this);
        var session = new FreezeSession(graph);
        var previous = _freezeSession;
        _freezeSession = session;
        try
        {
            return !session.CheckAll() || checking ? session.CheckSucceeded : session.PrepareAll();
        }
        finally
        {
            _freezeSession = previous;
        }
    }

    /// <summary>Executes one deep clone without retaining a graph map after completion.</summary>
    /// <param name="kind">The base/current and mutable/frozen clone variant.</param>
    /// <param name="independent">Whether a collection slot starts its own descendant identity map.</param>
    /// <returns>The completed clone.</returns>
    private Freezable RunClone(CloneKind kind, bool independent = false)
    {
        ReadPreamble();
        if (IsFrozen && IsFrozenClone(kind))
        {
            return this;
        }

        if (_cloneSession is { } active && active.Kind == kind)
        {
            return independent ? active.CloneIndependentNode(this) : active.CloneNode(this);
        }

        var session = new CloneSession(kind);
        var previous = _cloneSession;
        _cloneSession = session;
        Freezable result;
        try
        {
            result = session.CloneNode(this);
        }
        finally
        {
            _cloneSession = previous;
        }

        if (IsFrozenClone(kind))
        {
            result.Freeze();
        }

        return result;
    }

    /// <summary>Copies writable properties through an existing graph identity map.</summary>
    /// <param name="source">The source object.</param>
    /// <param name="kind">The requested copy variant.</param>
    private void CopyProperties(Freezable source, CloneKind kind)
    {
        ArgumentNullException.ThrowIfNull(source);
        WritePreamble();
        if (_cloneSession is { } active && active.Kind == kind)
        {
            active.CopyValues(source, this);
            return;
        }

        var session = new CloneSession(kind);
        session.RegisterTarget(source, this);
        var previous = _cloneSession;
        _cloneSession = session;
        try
        {
            session.CopyValues(source, this);
        }
        finally
        {
            _cloneSession = previous;
        }
    }

    /// <summary>Owns graph snapshots and releases every reservation after failure or success.</summary>
    private sealed class GraphSnapshot : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="GraphSnapshot"/> class.</summary>
        /// <param name="root">The root whose graph is captured.</param>
        internal GraphSnapshot(Freezable root)
        {
            try
            {
                Add(root);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>Gets the captured nodes indexed by reference identity.</summary>
        internal Dictionary<Freezable, NodeSnapshot> Nodes { get; } = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var snapshot in Nodes.Values)
            {
                if (snapshot.Reserved)
                {
                    snapshot.Node._operationDepth--;
                    snapshot.Reserved = false;
                }
            }
        }

        /// <summary>Captures one node before descending, so cycles stop at existing snapshots.</summary>
        /// <param name="node">The node to capture.</param>
        internal void Add(Freezable node)
        {
            if (Nodes.ContainsKey(node))
            {
                return;
            }

            node.ReadPreamble();
            var reserved = !node.IsFrozen;
            if (reserved && node._operationDepth != 0)
            {
                throw new InvalidOperationException("A graph node is already reserved by another operation.");
            }

            var snapshot = new NodeSnapshot(node, reserved);
            Nodes.Add(node, snapshot);
            if (reserved)
            {
                node._operationDepth++;
            }

            snapshot.Capture();
            foreach (var child in snapshot.Children)
            {
                Add(child);
            }
        }

        /// <summary>Copies the current node list before overridable hooks may discover more children.</summary>
        /// <returns>The stable node list.</returns>
        internal NodeSnapshot[] SnapshotNodes()
        {
            var nodes = new NodeSnapshot[Nodes.Count];
            Nodes.Values.CopyTo(nodes, 0);
            return nodes;
        }
    }

    /// <summary>Captures one node's local/current values and all owned descendants.</summary>
    /// <param name="node">The node whose values are captured.</param>
    /// <param name="reserved">Whether this operation reserves its mutable state.</param>
    private sealed class NodeSnapshot(Freezable node, bool reserved)
    {
        /// <summary>Gets the source node.</summary>
        internal Freezable Node { get; } = node;

        /// <summary>Gets or sets whether a mutable reservation must be released.</summary>
        internal bool Reserved { get; set; } = reserved;

        /// <summary>Gets the explicit base assignments.</summary>
        internal Dictionary<DependencyProperty, object?> Local { get; } = [];

        /// <summary>Gets the current effective values, including observed defaults.</summary>
        internal Dictionary<DependencyProperty, object?> Effective { get; } = [];

        /// <summary>Gets immutable defaults certified at capture rather than guessed from stored values.</summary>
        internal HashSet<DependencyProperty> DefaultSources { get; } = [];

        /// <summary>Gets effective assignments whose origins must survive current-value cloning.</summary>
        internal Dictionary<DependencyProperty, object?> CurrentAssignments { get; } = [];

        /// <summary>Gets cached defaults whose nonlocal origin survives cloning.</summary>
        internal Dictionary<DependencyProperty, Freezable> Defaults { get; } = [];

        /// <summary>Gets the owned child identities.</summary>
        internal HashSet<Freezable> Children { get; } = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Gets whether a mutable non-Freezable dependency object is retained.</summary>
        internal bool HasMutableDependencyObject { get; private set; }

        /// <summary>Gets whether a live expression prevents immutable publication.</summary>
        internal bool HasExpression { get; private set; }

        /// <summary>Captures values after reserving the node against callback mutation.</summary>
        internal void Capture()
        {
            Node.CopyLocalValuesTo(Local);
            var metadataDefaults = DependencyProperty.CaptureApplicableDefaults(Node.GetType());
            CopyLayer(metadataDefaults, Effective);
            DefaultSources.UnionWith(metadataDefaults.Keys);
            foreach (var pair in Node._factoryDefaults)
            {
                Defaults.Add(pair.Key, pair.Value.Value);
                Effective[pair.Key] = pair.Value.Value;
                _ = DefaultSources.Add(pair.Key);
            }

            foreach (var property in Node._readValues.Keys)
            {
                Effective[property] = Node.ReadValueForFrozenCapture(property, out var metadataDefault);
                if (metadataDefault)
                {
                    _ = DefaultSources.Add(property);
                }
                else
                {
                    _ = DefaultSources.Remove(property);
                }
            }

            var stored = Node.CaptureEffectiveValues();
            CopyLayer(stored, Effective);
            DefaultSources.ExceptWith(stored.Keys);
            Node.CopyCurrentAssignmentsTo(CurrentAssignments);

            // A current-value modifier hides the raw value from child traversal, but
            // it does not detach an expression that still owns the local property.
            foreach (var pair in Local)
            {
                if (pair.Value is Expression && Node.HasLocalExpression(pair.Key))
                {
                    HasExpression = true;
                    break;
                }
            }

            AddValues(Node.CaptureRetainedValues());
            AddValues(Effective.Values);
            foreach (var child in Node._fieldChildren.Keys)
            {
                _ = Children.Add(child);
            }
        }

        /// <summary>Copies one owned snapshot without sharing a mutable dictionary.</summary>
        /// <param name="source">The values to capture.</param>
        /// <param name="target">The private snapshot.</param>
        private static void CopyLayer(Dictionary<DependencyProperty, object?> source, Dictionary<DependencyProperty, object?> target)
        {
            foreach (var pair in source)
            {
                target[pair.Key] = pair.Value;
            }
        }

        /// <summary>Discovers Freezable children and unsupported mutable dependency objects.</summary>
        /// <param name="values">The retained values.</param>
        private void AddValues(IEnumerable<object?> values)
        {
            foreach (var value in values)
            {
                if (value is Expression)
                {
                    HasExpression = true;
                }
                else if (value is Freezable child)
                {
                    _ = Children.Add(child);
                }
                else if (value is DependencyObject)
                {
                    HasMutableDependencyObject = true;
                }
            }
        }
    }

    /// <summary>Runs virtual freeze hooks once per phase and immediately publishes each successful acyclic node.</summary>
    /// <param name="graph">The reserved graph snapshot.</param>
    private sealed class FreezeSession(GraphSnapshot graph)
    {
        /// <summary>Tracks nodes whose check hooks are active.</summary>
        private readonly HashSet<Freezable> _checking = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Tracks successful or vetoed check results.</summary>
        private readonly Dictionary<Freezable, bool> _checked = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Tracks nodes whose preparation hooks are active.</summary>
        private readonly HashSet<Freezable> _preparing = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Tracks completed preparation hooks.</summary>
        private readonly Dictionary<Freezable, bool> _prepared = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Prevents a checking hook from publishing immutable state.</summary>
        private bool _checkingPhase = true;

        /// <summary>Gets whether graph checking completed successfully.</summary>
        internal bool CheckSucceeded { get; private set; }

        /// <summary>Checks every node, including children of derived hooks that omit the base call.</summary>
        /// <returns>Whether every node permits freezing.</returns>
        internal bool CheckAll()
        {
            foreach (var snapshot in graph.SnapshotNodes())
            {
                if (!ProcessNode(snapshot.Node, true))
                {
                    return false;
                }
            }

            CheckSucceeded = true;
            return true;
        }

        /// <summary>Freezes every node, retaining already frozen children after later preparation failures.</summary>
        /// <returns>Whether every preparation hook succeeds.</returns>
        internal bool PrepareAll()
        {
            _checkingPhase = false;
            foreach (var snapshot in graph.SnapshotNodes())
            {
                if (!ProcessNode(snapshot.Node, false))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Checks or prepares one node exactly once, using reference identity for cycles.</summary>
        /// <param name="node">The node to process.</param>
        /// <param name="checking">The current hook phase.</param>
        /// <returns>The phase result.</returns>
        internal bool ProcessNode(Freezable node, bool checking)
        {
            if (node.IsFrozen)
            {
                return true;
            }

            graph.Add(node);
            if (!CanProcessPhase(node, checking))
            {
                return false;
            }

            var complete = checking ? _checked : _prepared;
            var active = checking ? _checking : _preparing;
            if (complete.TryGetValue(node, out var result))
            {
                return result;
            }

            if (!active.Add(node))
            {
                // This bounded implementation refuses forward cycles rather than
                // claiming a child is frozen before its parent can become immutable.
                return false;
            }

            try
            {
                return ProcessReservedNode(node, checking, complete);
            }
            finally
            {
                _ = active.Remove(node);
            }
        }

        /// <summary>Processes the children discovered before invoking a node's virtual hook.</summary>
        /// <param name="node">The parent node.</param>
        /// <param name="checking">The current hook phase.</param>
        /// <returns>Whether every child succeeds.</returns>
        internal bool ProcessChildren(Freezable node, bool checking)
        {
            foreach (var child in graph.Nodes[node].Children)
            {
                if (!ProcessNode(child, checking))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Publishes one prepared node only after all its forward children are immutable.</summary>
        /// <param name="snapshot">The successfully prepared node.</param>
        private static void PublishNode(NodeSnapshot snapshot)
        {
            var node = snapshot.Node;
            var publication = new FreezePublication();
            node.PublishFrozenValues(snapshot.Effective, snapshot.DefaultSources);
            node.ReleaseFreezableChildren();
            node._fieldChildren.Clear();
            node._owners.Clear();
            node._singletonContextOwner = null;
            node._usingContextList = false;
            node.ClearInheritanceContextListeners();
            node._contextRequests.Clear();
            node._changed = null;
            node._readValues.Clear();
            Volatile.Write(ref node._publication, publication);
            node.DetachFromDispatcher();
            publication.Complete();
        }

        /// <summary>Validates preparation phase entry and its preceding feasibility check.</summary>
        /// <param name="node">The node to check.</param>
        /// <param name="checking">The requested phase.</param>
        /// <returns>Whether processing may continue.</returns>
        private bool CanProcessPhase(Freezable node, bool checking)
        {
            if (!checking && _checkingPhase)
            {
                throw new InvalidOperationException("A feasibility check cannot freeze a child.");
            }

            return checking || ProcessNode(node, true);
        }

        /// <summary>Invokes one reserved node's hook and immediately publishes successful preparation.</summary>
        /// <param name="node">The reserved node.</param>
        /// <param name="checking">The current phase.</param>
        /// <param name="complete">The phase result cache.</param>
        /// <returns>The node's phase result.</returns>
        private bool ProcessReservedNode(Freezable node, bool checking, Dictionary<Freezable, bool> complete)
        {
            var snapshot = graph.Nodes[node];
            var result = !snapshot.HasExpression && !snapshot.HasMutableDependencyObject && node.FreezeCore(checking);
            if (result)
            {
                result = ProcessChildren(node, checking);
            }

            complete[node] = result;
            if (result && !checking)
            {
                PublishNode(graph.Nodes[node]);
            }

            return result;
        }
    }

    /// <summary>Copies each property occurrence while preserving references to active ancestors.</summary>
    /// <param name="kind">The requested clone variant.</param>
    private sealed class CloneSession(CloneKind kind)
    {
        /// <summary>Stores clones before copying their descendants.</summary>
        private readonly Dictionary<Freezable, Freezable> _copies = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Retains only ancestors whose clone hooks are still running.</summary>
        private readonly Dictionary<Freezable, Freezable> _activeCopies = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Gets the current clone variant.</summary>
        internal CloneKind Kind { get; } = kind;

        /// <summary>Registers a target used by a directly invoked protected core hook.</summary>
        /// <param name="source">The source identity.</param>
        /// <param name="target">The target identity.</param>
        internal void RegisterTarget(Freezable source, Freezable target)
        {
            _copies.Add(source, target);
            _activeCopies.Add(source, target);
        }

        /// <summary>Starts an independent item map while preserving back references to active ancestors.</summary>
        /// <param name="source">The collection item's source identity.</param>
        /// <returns>The copied or frozen reused item.</returns>
        internal Freezable CloneIndependentNode(Freezable source)
        {
            if (source.IsFrozen && IsFrozenClone(Kind))
            {
                return source;
            }

            var session = new CloneSession(Kind);
            foreach (var pair in _activeCopies)
            {
                session._copies.Add(pair.Key, pair.Value);
                session._activeCopies.Add(pair.Key, pair.Value);
            }

            var previous = _cloneSession;
            _cloneSession = session;
            try
            {
                return session.CloneNode(source);
            }
            finally
            {
                _cloneSession = previous;
            }
        }

        /// <summary>Returns an existing copy or initializes a fresh node before descending.</summary>
        /// <param name="source">The source identity.</param>
        /// <returns>The copied or reused node.</returns>
        internal Freezable CloneNode(Freezable source)
        {
            if (source.IsFrozen && IsFrozenClone(Kind))
            {
                return source;
            }

            if (_copies.TryGetValue(source, out var existing))
            {
                return existing;
            }

            source.ReadPreamble();
            var copy = source.CreateInstance();
            _copies.Add(source, copy);
            _activeCopies.Add(source, copy);
            try
            {
                InvokeCore(source, copy);
            }
            finally
            {
                _ = _activeCopies.Remove(source);
            }

            return copy;
        }

        /// <summary>Copies writable dependency properties and deeply copies Freezable values.</summary>
        /// <param name="source">The source at the time its base copy hook runs.</param>
        /// <param name="target">The fresh target.</param>
        internal void CopyValues(Freezable source, Freezable target)
        {
            source.ReadPreamble();

            // Cloning permits same-thread source edits from derived hooks. Only freezing
            // reserves the graph; read each value after preceding copy callbacks.
            var useCurrentValue = Kind is CloneKind.Current or CloneKind.FrozenCurrent;
            var entries = source.CaptureCloneEntries();
            var extensions = useCurrentValue ? source.CaptureCloneExtensionProperties(entries) : [];

            var defaults = new Dictionary<DependencyProperty, Freezable>();
            foreach (var pair in source._factoryDefaults)
            {
                defaults.Add(pair.Key, pair.Value.Value);
            }

            foreach (var pair in defaults)
            {
                target.InstallFactoryDefault(pair.Key, CloneNode(pair.Value));
            }

            CopyEntries(source, target, entries, extensions, useCurrentValue);
        }

        /// <summary>Merges observed extension candidates without changing the native captured cursor.</summary>
        /// <param name="source">The source object.</param>
        /// <param name="target">The target object.</param>
        /// <param name="entries">The captured native entry array and count.</param>
        /// <param name="extensions">The initially observed properties absent from native storage.</param>
        /// <param name="useCurrentValue">Whether to copy current values.</param>
        private void CopyEntries(Freezable source, Freezable target, CloneEntryCursor entries, DependencyProperty[] extensions, bool useCurrentValue)
        {
            var index = 0;
            var extensionIndex = 0;
            while (index < entries.Count || extensionIndex < extensions.Length)
            {
                if (index == entries.Count)
                {
                    CopyExtensionValue(source, target, extensions[extensionIndex]);
                    extensionIndex++;
                    continue;
                }

                var entry = entries.GetEntry(index);
                if (extensionIndex < extensions.Length)
                {
                    var extension = extensions[extensionIndex];
                    if (extension.GlobalIndex < entry.Property.GlobalIndex)
                    {
                        CopyExtensionValue(source, target, extension);
                        extensionIndex++;
                        continue;
                    }

                    if (ReferenceEquals(extension, entry.Property))
                    {
                        extensionIndex++;
                    }
                }

                if (entry.Property.ReadOnly)
                {
                    index++;
                    continue;
                }

                // Retain identity and flags before resolving the current numeric slot.
                var value = source.ReadCloneValue(entries, index, useCurrentValue);
                CopyValue(target, entry.Property, !useCurrentValue && entry.IsExpression, value);
                index++;
            }
        }

        /// <summary>Preserves clone-time extension evaluation after preceding property callbacks.</summary>
        /// <param name="source">The source object.</param>
        /// <param name="target">The target object.</param>
        /// <param name="property">The initially observed candidate.</param>
        private void CopyExtensionValue(Freezable source, Freezable target, DependencyProperty property)
        {
            if (property.ReadOnly)
            {
                return;
            }

            CopyValue(target, property, false, source.ReadCurrentCloneValue(property));
        }

        /// <summary>Copies one writable value using the selected base or current projection.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="property">The property to copy.</param>
        /// <param name="hasExpression">Whether the captured base-value entry contains an expression.</param>
        /// <param name="value">The value resolved after preceding callbacks.</param>
        private void CopyValue(Freezable target, DependencyProperty property, bool hasExpression, object? value)
        {
            if (value == DependencyProperty.UnsetValue)
            {
                return;
            }

            if (hasExpression)
            {
                var localExpression = (Expression)value!;
                target.AttachLocalExpression(property, localExpression.CopyForFreezable(target, property));
                return;
            }

            if (value is Expression expression)
            {
                target.AttachLocalExpression(property, expression.CopyForFreezable(target, property));
                return;
            }

            var copy = value switch
            {
                Freezable child => CloneIndependentNode(child),
                _ => value,
            };
            target.SetValue(property, copy);
        }

        /// <summary>Invokes the variant-specific virtual copy hook.</summary>
        /// <param name="source">The captured source.</param>
        /// <param name="copy">The fresh target.</param>
        private void InvokeCore(Freezable source, Freezable copy)
        {
            if (Kind == CloneKind.Base)
            {
                copy.CloneCore(source);
            }
            else if (Kind == CloneKind.Current)
            {
                copy.CloneCurrentValueCore(source);
            }
            else if (Kind == CloneKind.FrozenBase)
            {
                copy.GetAsFrozenCore(source);
            }
            else
            {
                copy.GetCurrentValueAsFrozenCore(source);
            }
        }
    }
}
