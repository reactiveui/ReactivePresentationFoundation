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

    /// <summary>Tracks callback-producing work that has not advanced immutable publication.</summary>
    [ThreadStatic]
    private static Dictionary<Freezable, FreezeHookState>? _freezeHooks;

    /// <summary>Counts immutable publications on the active thread.</summary>
    [ThreadStatic]
    private static long _freezeProgress;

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

    /// <summary>Distinguishes callback-producing capture from virtual feasibility and preparation.</summary>
    private enum FreezeCallbackPhase
    {
        /// <summary>Resolves retained RPF fallback values or completes publication.</summary>
        Capture,

        /// <summary>Runs the overridable feasibility hook.</summary>
        CheckingHook,

        /// <summary>Runs the overridable preparation hook.</summary>
        PreparingHook,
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

    /// <summary>Runs a public freeze phase with its own cycle detection.</summary>
    /// <param name="checking">Whether to check eligibility instead of publishing.</param>
    /// <param name="baseOnly">Whether the protected base hook was invoked directly.</param>
    /// <param name="checkAccess">Whether this phase enters through the protected child helper.</param>
    /// <returns>Whether the requested phase succeeds.</returns>
    private bool RunFreeze(bool checking, bool baseOnly = false, bool checkAccess = true)
    {
        if (_freezeHooks?.TryGetValue(this, out var state) == true &&
            state.Generation == _freezeProgress && state.Phase != FreezeCallbackPhase.CheckingHook)
        {
            throw new InvalidOperationException("A freeze hook cannot reenter the same node without publication progress.");
        }

        var previous = _freezeSession;
        var session = new FreezeSession();
        _freezeSession = session;
        try
        {
            return baseOnly ? session.ProcessChildren(this, checking) : session.ProcessNode(this, checking, checkAccess);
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

    /// <summary>Captures the final effective values and their default origins for foreign readers.</summary>
    /// <param name="observed">Validated RPF fallback values selected before the hook.</param>
    private void CaptureFrozenValues(Dictionary<DependencyProperty, object?>? observed)
    {
        var values = DependencyProperty.CaptureApplicableDefaults(GetType());
        HashSet<DependencyProperty> defaults = [.. values.Keys];

        // Internal snapshot reads avoid refreshing an expression or allocating another factory default.
        _operationDepth++;
        try
        {
            foreach (var property in _readValues.Keys)
            {
                if (observed?.TryGetValue(property, out var fallback) == true)
                {
                    values[property] = fallback;
                    _ = defaults.Remove(property);
                    continue;
                }

                values[property] = ReadValueForFrozenCapture(property, out var metadataDefault);
                if (metadataDefault)
                {
                    _ = defaults.Add(property);
                }
                else
                {
                    _ = defaults.Remove(property);
                }
            }

            foreach (var pair in CaptureEffectiveValues())
            {
                values[pair.Key] = pair.Value;
                _ = defaults.Remove(pair.Key);
            }

            PublishFrozenValues(values, defaults);
        }
        finally
        {
            _operationDepth--;
        }
    }

    /// <summary>Runs one virtual hook while exposing its phase to nested public calls.</summary>
    /// <param name="checking">Whether the hook checks feasibility.</param>
    /// <returns>The hook's decision.</returns>
    private bool InvokeFreezeCore(bool checking)
    {
        FreezeHookScope.SetPhase(this, checking ? FreezeCallbackPhase.CheckingHook : FreezeCallbackPhase.PreparingHook);
        try
        {
            return FreezeCore(checking);
        }
        finally
        {
            FreezeHookScope.SetPhase(this, FreezeCallbackPhase.Capture);
        }
    }

    /// <summary>Retains a node's publication generation, callback phase and checking depth.</summary>
    /// <param name="Generation">The publication generation when this visit began.</param>
    /// <param name="Phase">The callback-producing phase currently executing.</param>
    /// <param name="CheckingDepth">The number of checking visits without publication progress.</param>
    private readonly record struct FreezeHookState(long Generation, FreezeCallbackPhase Phase, int CheckingDepth);

    /// <summary>Allows bounded feasibility reentry while protecting capture and preparation callbacks.</summary>
    private readonly struct FreezeHookScope : IDisposable
    {
        /// <summary>Bounds malformed recursive checking hooks as an RPF safety extension.</summary>
        private const int MaximumCheckingDepth = 64;

        /// <summary>The node whose callbacks are active.</summary>
        private readonly Freezable _node;

        /// <summary>The thread-local registration table.</summary>
        private readonly Dictionary<Freezable, FreezeHookState> _hooks;

        /// <summary>The previous registration restored after a progress-making nested visit.</summary>
        private readonly FreezeHookState _previous;

        /// <summary>Whether an outer visit already registered this node.</summary>
        private readonly bool _hadPrevious;

        /// <summary>Initializes a new instance of the <see cref="FreezeHookScope"/> struct.</summary>
        /// <param name="node">The node entering callback-producing work.</param>
        /// <param name="checking">Whether this visit checks feasibility.</param>
        internal FreezeHookScope(Freezable node, bool checking)
        {
            _node = node;
            _hooks = _freezeHooks ??= [with(comparer: ReferenceEqualityComparer.Instance)];
            _hadPrevious = _hooks.TryGetValue(node, out _previous);
            var sameGeneration = _hadPrevious && _previous.Generation == _freezeProgress;
            var checkingDepth = checking && sameGeneration ? _previous.CheckingDepth + 1 : 1;
            if (sameGeneration &&
                (_previous.Phase != FreezeCallbackPhase.CheckingHook || checkingDepth > MaximumCheckingDepth))
            {
                throw new InvalidOperationException("A freeze callback exceeded the supported reentry for its phase.");
            }

            _hooks[node] = new(_freezeProgress, FreezeCallbackPhase.Capture, checkingDepth);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_hadPrevious)
            {
                _hooks[_node] = _previous;
            }
            else
            {
                _ = _hooks.Remove(_node);
            }

            if (_hooks.Count != 0)
            {
                return;
            }

            _freezeHooks = null;
        }

        /// <summary>Marks the phase surrounding one virtual hook.</summary>
        /// <param name="node">The node whose callback phase changes.</param>
        /// <param name="phase">The phase now executing.</param>
        internal static void SetPhase(Freezable node, FreezeCallbackPhase phase)
        {
            var hooks = _freezeHooks!;
            hooks[node] = hooks[node] with { Phase = phase };
        }
    }

    /// <summary>Tracks the active forward paths during the virtual freeze phases.</summary>
    private sealed class FreezeSession
    {
        /// <summary>Tracks nodes whose feasibility hooks are active.</summary>
        private readonly HashSet<Freezable> _checking = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Tracks nodes whose preparation hooks are active.</summary>
        private readonly HashSet<Freezable> _preparing = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Tracks RPF field extensions until the current node's derived hook finishes.</summary>
        private FieldScope? _fields;

        /// <summary>Checks or freezes one object, skipping forward cycles during feasibility.</summary>
        /// <param name="node">The node to process.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <param name="checkAccess">Whether to validate dispatcher access before a feasibility hook.</param>
        /// <returns>The feasibility decision, or true after publication.</returns>
        internal bool ProcessNode(Freezable node, bool checking, bool checkAccess = true)
        {
            if (!checking && node.IsFrozen)
            {
                return true;
            }

            if (checking && checkAccess)
            {
                node.ReadPreamble();
            }

            var active = checking ? _checking : _preparing;
            if (!active.Add(node))
            {
                if (checking)
                {
                    return false;
                }

                throw new InvalidOperationException("A cyclic Freezable graph cannot become immutable.");
            }

            var previous = _fields;
            var observedDefault = previous?.VisitChild(node) == true;
            try
            {
                using var hook = new FreezeHookScope(node, checking);
                _fields = CaptureFields(node);
                return InvokePhase(node, checking, observedDefault);
            }
            finally
            {
                _fields = previous;
                _ = active.Remove(node);
            }
        }

        /// <summary>Walks the occupied effective slots and the initially present RPF extension values.</summary>
        /// <param name="node">The owner of the values.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <returns>Whether all visited children accepted the phase.</returns>
        internal bool ProcessChildren(Freezable node, bool checking)
        {
            // Public CanFreeze reaches the base hook without a dispatcher check. An
            // empty owner needs no thread-affine values to answer that query.
            if (!node.CheckAccess())
            {
                return node.CheckForeignFreezeValues();
            }

            var entries = node.CaptureCloneEntries();
            var extensions = node.CaptureCloneExtensionProperties(entries);
            for (var index = 0; index < entries.Count; index++)
            {
                if (entries.GetEntry(index).Property is { } property && !ProcessProperty(node, property, checking, entries, index))
                {
                    return false;
                }
            }

            foreach (var property in extensions)
            {
                if (!ProcessProperty(node, property, checking))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Captures field and observed fallback extensions when their owner is accessible.</summary>
        /// <param name="node">The owner of the fields.</param>
        /// <returns>The initially present retained children, or null when none are available.</returns>
        private static FieldScope? CaptureFields(Freezable node)
        {
            if (node.IsFrozen || !node.CheckAccess())
            {
                return null;
            }

            var values = CaptureObservedValues(node);
            var observed = CaptureObservedDefaults(values);
            if (node._fieldChildren.Count == 0 && values is null)
            {
                return null;
            }

            HashSet<Freezable> remaining = [with(comparer: ReferenceEqualityComparer.Instance), .. node._fieldChildren.Keys];
            if (observed is not null)
            {
                remaining.UnionWith(observed);
            }

            return new(remaining, observed, values);
        }

        /// <summary>Resolves previously observed fallback properties at the phase boundary.</summary>
        /// <param name="node">The owner that previously observed the fallbacks.</param>
        /// <returns>The actual fallback values selected for validation and frozen publication.</returns>
        private static Dictionary<DependencyProperty, object?>? CaptureObservedValues(Freezable node)
        {
            Dictionary<DependencyProperty, object?>? values = null;
            foreach (var pair in (KeyValuePair<DependencyProperty, object?>[])[.. node._readValues])
            {
                if (node.HasStoredFreezeProperty(pair.Key) || node._factoryDefaults.ContainsKey(pair.Key))
                {
                    continue;
                }

                object? value;
                bool metadataDefault;
                node._operationDepth++;
                try
                {
                    value = node.ReadValueForFrozenCapture(pair.Key, out metadataDefault);
                }
                finally
                {
                    node._operationDepth--;
                }

                if (!metadataDefault && !node.HasStoredFreezeProperty(pair.Key))
                {
                    (values ??= [])[pair.Key] = value;
                }
            }

            return values;
        }

        /// <summary>Finds getter-backed Freezable identities that retain an unassigned origin.</summary>
        /// <param name="values">The live fallback values selected for this phase.</param>
        /// <returns>The fallback identities that retain their source and identity.</returns>
        private static HashSet<Freezable>? CaptureObservedDefaults(Dictionary<DependencyProperty, object?>? values)
        {
            if (values is null)
            {
                return null;
            }

            HashSet<Freezable>? observed = null;
            foreach (var value in values.Values)
            {
                if (value is Freezable { IsFrozen: false } child)
                {
                    _ = (observed ??= [with(comparer: ReferenceEqualityComparer.Instance)]).Add(child);
                }
            }

            return observed;
        }

        /// <summary>Invokes a phase and traverses only field children omitted by the derived hook.</summary>
        /// <param name="node">The node to process.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <param name="observedDefault">Whether this is an owner-retained RPF fallback.</param>
        /// <returns>The feasibility decision, or true after publication.</returns>
        private bool InvokePhase(Freezable node, bool checking, bool observedDefault)
        {
            if (checking)
            {
                return node.InvokeFreezeCore(true) && ProcessFields(node, _fields, checking: true) && ProcessObservedValues(_fields, checking: true);
            }

            node.WritePreamble();
            _ = node.InvokeFreezeCore(false);
            _ = ProcessFields(node, _fields, checking: false);
            _ = ProcessObservedValues(_fields, checking: false);
            node.FreezeCachedDefaults();
            node.PublishFreeze(_fields?.ObservedValues);
            node.NotifyFreezeCompleted(notify: !observedDefault);
            return true;
        }

        /// <summary>Validates observed fallbacks that do not participate in Freezable field traversal.</summary>
        /// <param name="fields">The retained extension values.</param>
        /// <param name="checking">Whether this is the feasibility phase.</param>
        /// <returns>Whether every observed non-Freezable value is shareable.</returns>
        private bool ProcessObservedValues(FieldScope? fields, bool checking)
        {
            if (fields?.ObservedValues is not { } values)
            {
                return true;
            }

            foreach (var value in values.Values)
            {
                if (value is not Freezable && !ProcessValue(value, checking))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Processes tracked field children omitted by a derived freeze hook.</summary>
        /// <param name="node">The property owner.</param>
        /// <param name="fields">The remaining initially present field children.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <returns>Whether all remaining fields accepted the phase.</returns>
        private bool ProcessFields(Freezable node, FieldScope? fields, bool checking)
        {
            if (fields is null)
            {
                return true;
            }

            foreach (var field in (Freezable[])[.. fields.Remaining])
            {
                if ((node._fieldChildren.ContainsKey(field) || fields.ObservedDefaults?.Contains(field) == true) &&
                    !node.IsCachedFreezeDefault(field) && !ProcessNode(field, checking))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Resolves one slot after callbacks from its earlier siblings.</summary>
        /// <param name="node">The property owner.</param>
        /// <param name="property">The dependency property to visit.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <param name="entries">The captured cursor for an occupied effective slot.</param>
        /// <param name="index">The index to resolve in live effective storage.</param>
        /// <returns>Whether its selected values accept the phase.</returns>
        private bool ProcessProperty(Freezable node, DependencyProperty property, bool checking, CloneEntryCursor? entries = null, int index = 0)
        {
            var selected = entries is { } cursor ? (cursor.IsFrozen ? cursor.Entries : node._cloneEntries)![index].Property : property;
            if (selected is null)
            {
                return true;
            }

            if (checking && node.HasLocalExpression(selected))
            {
                return false;
            }

            // Storyboard's explicit Target is a live object reference in native WPF,
            // including on frozen timeline snapshots. Other object properties retain
            // the ordinary dispatcher-affinity and recursive-freeze checks below.
            if (selected.GetMetadata(node.GetType()).RetainsLiveReference)
            {
                return true;
            }

            if (property.PropertyType.IsValueType)
            {
                return true;
            }

            var value = entries is { } captured ? node.ReadCloneValue(captured, index, useCurrentValue: true) : node.GetValue(property);
            return ProcessPropertyValues(node, selected, value, checking);
        }

        /// <summary>Checks the selected effective value and separately retained RPF layers.</summary>
        /// <param name="node">The owner of the property.</param>
        /// <param name="selected">The property currently occupying the slot.</param>
        /// <param name="value">Its effective value.</param>
        /// <param name="checking">Whether this is the feasibility phase.</param>
        /// <returns>Whether the values accepted the phase.</returns>
        private bool ProcessPropertyValues(Freezable node, DependencyProperty selected, object? value, bool checking)
        {
            if (!ProcessValue(value, checking))
            {
                return false;
            }

            foreach (var retained in node.CaptureRetainedValues(selected))
            {
                if (!ReferenceEquals(retained, value) && !ProcessValue(retained, checking))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Processes a retained value that might prevent immutable publication.</summary>
        /// <param name="value">The selected value.</param>
        /// <param name="checking">Whether to run feasibility instead of preparation.</param>
        /// <returns>Whether the value accepts the phase.</returns>
        private bool ProcessValue(object? value, bool checking) => value switch
        {
            Freezable child => ProcessNode(child, checking),
            DispatcherObject { Dispatcher: not null } or Expression => false,
            _ => true,
        };

        /// <summary>Tracks implicit field visits and getter-backed RPF defaults for one owner.</summary>
        /// <param name="Remaining">Children that the derived hook has yet to visit.</param>
        /// <param name="ObservedDefaults">Getter-backed values that must preserve their unassigned origin.</param>
        /// <param name="ObservedValues">Validated fallback values selected for final publication.</param>
        private sealed record FieldScope(HashSet<Freezable> Remaining, HashSet<Freezable>? ObservedDefaults, Dictionary<DependencyProperty, object?>? ObservedValues)
        {
            /// <summary>Records a derived hook's explicit visit before falling back to automatic traversal.</summary>
            /// <param name="node">The child being visited.</param>
            /// <returns>Whether this child is an owner-retained observed default.</returns>
            internal bool VisitChild(Freezable node)
            {
                _ = Remaining.Remove(node);
                return ObservedDefaults?.Contains(node) == true;
            }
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
