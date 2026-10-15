// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Runtime.ExceptionServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks local origins, snapshot traversal and dispatcher/frozen read boundaries.</summary>
[NotInParallel]
public sealed class LocalValueEnumerationTests
{
    /// <summary>Enumeration captures local identities while excluding initialized lower layers and effective modifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturesLocalValuesWithoutReadingEffectiveLayers()
    {
        const int LocalNumber = 5;
        const int CapturedLocalCount = 3;
        var owner = new LayerOwner();
        owner.AssignLowerLayers();
        _ = owner.GetValue(LayerOwner.DefaultProperty);
        _ = owner.GetValue(LayerOwner.StyleProperty);
        owner.SetValue(LayerOwner.ModifiedProperty, LocalNumber);
        owner.SetValue(LayerOwner.NullProperty, null);
        var identity = new object();
        owner.SetValue(LayerOwner.AttachedProperty, identity);
        var effective = owner.GetValue(LayerOwner.ModifiedProperty);
        owner.ResetReadCount();
        var snapshot = owner.GetLocalValueEnumerator();
        var count = snapshot.Count;
        var effectiveReads = owner.EffectiveReadCount;
        var entries = Capture(snapshot);
        var matches = entries.Count == count;
        foreach (var pair in entries)
        {
            matches &= ReferenceEquals(pair.Value, owner.ReadLocalValue(pair.Key));
        }

        await Assert.That(count).IsEqualTo(CapturedLocalCount);
        await Assert.That(effectiveReads).IsEqualTo(0);
        await Assert.That(matches).IsTrue();
        await Assert.That(entries.ContainsKey(LayerOwner.DefaultProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.StyleProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.InheritedProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.TemplateProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.StyleTriggerProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.TemplateTriggerProperty)).IsFalse();
        await Assert.That(entries.ContainsKey(LayerOwner.ParentTriggerProperty)).IsFalse();
        await Assert.That(entries[LayerOwner.ModifiedProperty]).IsEqualTo(LocalNumber);
        await Assert.That(effective).IsEqualTo(LayerOwner.CoercionLimit);
        await Assert.That(entries[LayerOwner.NullProperty]).IsNull();
        await Assert.That(ReferenceEquals(entries[LayerOwner.AttachedProperty], identity)).IsTrue();
    }

    /// <summary>Replacing, removing and adding local values cannot alter an existing snapshot or its reset traversal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutationDoesNotInvalidateOrChangeCapturedEntries()
    {
        const int SnapshotCount = 2;
        var owner = new DependencyObject();
        var original = new object();
        var replacement = new object();
        owner.SetValue(LayerOwner.AttachedProperty, original);
        owner.SetValue(LayerOwner.NullProperty, null);
        var captured = owner.GetLocalValueEnumerator();
        owner.SetValue(LayerOwner.AttachedProperty, replacement);
        owner.ClearValue(LayerOwner.NullProperty);
        owner.SetValue(LayerOwner.DefaultProperty, 1);
        var oldEntries = Capture(captured);
        _ = captured.MoveNext();
        captured.Reset();
        var resetEntries = Capture(captured);
        var newEntries = Capture(owner.GetLocalValueEnumerator());
        await Assert.That(captured.Count).IsEqualTo(SnapshotCount);
        await Assert.That(ReferenceEquals(oldEntries[LayerOwner.AttachedProperty], original)).IsTrue();
        await Assert.That(oldEntries.ContainsKey(LayerOwner.NullProperty)).IsTrue();
        await Assert.That(oldEntries.ContainsKey(LayerOwner.DefaultProperty)).IsFalse();
        await Assert.That(ReferenceEquals(resetEntries[LayerOwner.AttachedProperty], original)).IsTrue();
        await Assert.That(resetEntries.ContainsKey(LayerOwner.NullProperty)).IsTrue();
        await Assert.That(ReferenceEquals(newEntries[LayerOwner.AttachedProperty], replacement)).IsTrue();
        await Assert.That(newEntries.ContainsKey(LayerOwner.NullProperty)).IsFalse();
        await Assert.That(newEntries[LayerOwner.DefaultProperty]).IsEqualTo(1);
    }

    /// <summary>Typed and boxed traversal enforce Current boundaries, exhaust repeatedly and reset without recapturing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedAndBoxedCursorsRespectTraversalState()
    {
        var owner = new DependencyObject();
        owner.SetValue(LayerOwner.NullProperty, null);
        var cursor = owner.GetLocalValueEnumerator();
        var initial = CaptureFailure(() => _ = cursor.Current);
        IEnumerator boxed = cursor;
        var boxedInitial = CaptureFailure(() => _ = boxed.Current);
        var advanced = cursor.MoveNext();
        var entry = cursor.Current;
        var end = !cursor.MoveNext();
        var repeatedEnd = !cursor.MoveNext();
        var finished = CaptureFailure(() => _ = cursor.Current);
        cursor.Reset();
        var resetInitial = CaptureFailure(() => _ = cursor.Current);
        var restarted = cursor.MoveNext();
        var boxedAdvanced = boxed.MoveNext();
        var boxedEntry = (LocalValueEntry)boxed.Current;
        boxed.Reset();
        var boxedReset = CaptureFailure(() => _ = boxed.Current);
        await Assert.That(initial is InvalidOperationException).IsTrue();
        await Assert.That(boxedInitial is InvalidOperationException).IsTrue();
        await Assert.That(advanced && end && repeatedEnd && restarted && boxedAdvanced).IsTrue();
        await Assert.That(finished is InvalidOperationException).IsTrue();
        await Assert.That(resetInitial is InvalidOperationException).IsTrue();
        await Assert.That(boxedReset is InvalidOperationException).IsTrue();
        await Assert.That(ReferenceEquals(entry.Property, LayerOwner.NullProperty)).IsTrue();
        await Assert.That(entry.Value).IsNull();
        await Assert.That(entry == boxedEntry).IsTrue();
    }

    /// <summary>Default and empty cursors have no current assignment even after repeated moves and reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultAndEmptyEnumeratorsAreSafe()
    {
        LocalValueEnumerator defaultCursor = default;
        var empty = new DependencyObject().GetLocalValueEnumerator();
        var defaultInitial = CaptureFailure(() => _ = defaultCursor.Current);
        var emptyInitial = CaptureFailure(() => _ = empty.Current);
        var defaultEnd = !defaultCursor.MoveNext() && !defaultCursor.MoveNext();
        var emptyEnd = !empty.MoveNext() && !empty.MoveNext();
        defaultCursor.Reset();
        empty.Reset();
        var resetEnd = !defaultCursor.MoveNext() && !empty.MoveNext();
        await Assert.That(defaultCursor.Count).IsEqualTo(0);
        await Assert.That(empty.Count).IsEqualTo(0);
        await Assert.That(defaultInitial is InvalidOperationException).IsTrue();
        await Assert.That(emptyInitial is InvalidOperationException).IsTrue();
        await Assert.That(defaultEnd && emptyEnd && resetEnd).IsTrue();
        await Assert.That(default(LocalValueEntry).Equals(default(LocalValueEntry))).IsTrue();
    }

    /// <summary>Value entries retain reference identities, and cursor copies keep independent traversal positions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityPreservesAssignmentIdentityAndCursorPosition()
    {
        var owner = new DependencyObject();
        var identity = new EqualValue();
        owner.SetValue(LayerOwner.AttachedProperty, identity);
        var cursor = owner.GetLocalValueEnumerator();
        var copy = cursor;
        var equalBefore = cursor == copy && cursor.Equals(copy) && cursor.GetHashCode() == copy.GetHashCode();
        _ = cursor.MoveNext();
        var positionsDiffer = cursor != copy;
        _ = copy.MoveNext();
        var equalAfter = cursor == copy;
        var first = cursor.Current;
        var same = copy.Current;
        var independentlyCaptured = owner.GetLocalValueEnumerator();
        _ = independentlyCaptured.MoveNext();
        var sharedEntry = independentlyCaptured.Current;
        var independentCursor = independentlyCaptured != cursor;
        owner.SetValue(LayerOwner.AttachedProperty, new EqualValue());
        var changed = owner.GetLocalValueEnumerator();
        _ = changed.MoveNext();
        var differentEntry = changed.Current;
        await Assert.That(equalBefore && positionsDiffer && equalAfter && independentCursor).IsTrue();
        await Assert.That(first == same && first.Equals(same)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(first == sharedEntry).IsTrue();
        await Assert.That(first != differentEntry).IsTrue();
        await Assert.That(first.Equals(null)).IsFalse();
        await Assert.That(cursor.Equals(null)).IsFalse();
    }

    /// <summary>Identity hashing never invokes payload callbacks, and cursor hashing remains stable across traversal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityHashingDoesNotEvaluatePayloadAndCursorPosition()
    {
        var owner = new DependencyObject();
        var hashCalls = 0;
        var payload = new HashCallbackValue(() => hashCalls++);
        owner.SetValue(LayerOwner.AttachedProperty, payload);
        var cursor = owner.GetLocalValueEnumerator();
        var cursorHash = cursor.GetHashCode();
        var originalCursor = cursor;
        _ = cursor.MoveNext();
        var entry = cursor.Current;
        var entryHash = entry.GetHashCode();
        var changedHash = entry.GetHashCode();
        var traversalHash = cursor.GetHashCode();
        var typedEntryEqual = ((IEquatable<LocalValueEntry>)entry).Equals(entry);
        var typedCursorUnequal = !((IEquatable<LocalValueEnumerator>)cursor).Equals(originalCursor);
        cursor.Reset();
        var typedCursorEqual = ((IEquatable<LocalValueEnumerator>)cursor).Equals(originalCursor);
        await Assert.That(hashCalls).IsEqualTo(0);
        await Assert.That(entryHash).IsEqualTo(changedHash);
        await Assert.That(cursorHash).IsEqualTo(traversalHash);
        await Assert.That(typedEntryEqual && typedCursorUnequal && typedCursorEqual).IsTrue();
    }

    /// <summary>Read-only assignments are visible while their authorization and clearing behavior remain intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncludesAuthorizedReadOnlyLocalAssignments()
    {
        const int AssignedValue = 7;
        var owner = new DependencyObject();
        owner.SetValue(LayerOwner.ReadOnlyKey, AssignedValue);
        var captured = Capture(owner.GetLocalValueEnumerator());
        var rejected = CaptureFailure(() => owner.ClearValue(LayerOwner.ReadOnlyKey.DependencyProperty));
        var retained = owner.ReadLocalValue(LayerOwner.ReadOnlyKey.DependencyProperty);
        owner.ClearValue(LayerOwner.ReadOnlyKey);
        var cleared = owner.GetLocalValueEnumerator().Count;
        var absent = ReferenceEquals(owner.ReadLocalValue(LayerOwner.ReadOnlyKey.DependencyProperty), DependencyProperty.UnsetValue);
        await Assert.That(captured[LayerOwner.ReadOnlyKey.DependencyProperty]).IsEqualTo(AssignedValue);
        await Assert.That(rejected is InvalidOperationException).IsTrue();
        await Assert.That(retained).IsEqualTo(AssignedValue);
        await Assert.That(cleared).IsEqualTo(0);
        await Assert.That(absent).IsTrue();
    }

    /// <summary>UnsetValue is never exposed as a local entry, while explicit null is retained.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExcludesUnsetValueWithoutDroppingExplicitNull()
    {
        var owner = new DependencyObject();
        var absentBefore = ReferenceEquals(owner.ReadLocalValue(LayerOwner.AttachedProperty), DependencyProperty.UnsetValue);
        owner.SetValue(LayerOwner.NullProperty, null);

        // The current object-valued assignment path can retain this sentinel; enumeration must still treat it as unset.
        owner.SetValue(LayerOwner.AttachedProperty, DependencyProperty.UnsetValue);
        var entries = Capture(owner.GetLocalValueEnumerator());
        var sentinel = ReferenceEquals(owner.ReadLocalValue(LayerOwner.AttachedProperty), DependencyProperty.UnsetValue);
        owner.ClearValue(LayerOwner.NullProperty);
        var cleared = owner.GetLocalValueEnumerator().Count;
        await Assert.That(absentBefore && sentinel).IsTrue();
        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries.ContainsKey(LayerOwner.AttachedProperty)).IsFalse();
        await Assert.That(entries[LayerOwner.NullProperty]).IsNull();
        await Assert.That(cleared).IsEqualTo(0);
    }

    /// <summary>Only the mutable owner's thread can capture values; an existing snapshot no longer accesses its owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableCaptureRequiresOwnerThreadButSnapshotIsIndependent()
    {
        var owner = new DependencyObject();
        var identity = new object();
        owner.SetValue(LayerOwner.AttachedProperty, identity);
        var snapshot = owner.GetLocalValueEnumerator();
        var rejection = RunOnNewThread(() => CaptureFailure(() => _ = owner.GetLocalValueEnumerator()));
        var foreignEntries = RunOnNewThread(() => Capture(snapshot));
        await Assert.That(rejection is InvalidOperationException).IsTrue();
        await Assert.That(foreignEntries.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(foreignEntries[LayerOwner.AttachedProperty], identity)).IsTrue();
    }

    /// <summary>Frozen owners permit foreign-thread snapshots without promoting observed defaults to local assignments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCaptureCanReadAcrossThreads()
    {
        const int FrozenValue = 9;
        const int SnapshotCount = 2;
        var owner = new FrozenOwner();
        _ = owner.GetValue(LayerOwner.DefaultProperty);
        owner.SetValue(LayerOwner.ModifiedProperty, FrozenValue);
        owner.SetValue(LayerOwner.NullProperty, null);
        owner.Freeze();
        var entries = RunOnNewThread(() => Capture(owner.GetLocalValueEnumerator()));
        var rejected = RunOnNewThread(() => CaptureFailure(() => owner.SetValue(LayerOwner.ModifiedProperty, 0)));
        await Assert.That(entries.Count).IsEqualTo(SnapshotCount);
        await Assert.That(entries[LayerOwner.ModifiedProperty]).IsEqualTo(FrozenValue);
        await Assert.That(entries[LayerOwner.NullProperty]).IsNull();
        await Assert.That(entries.ContainsKey(LayerOwner.DefaultProperty)).IsFalse();
        await Assert.That(rejected is InvalidOperationException).IsTrue();
    }

    /// <summary>Reads each entry exactly once and rejects duplicate property identities.</summary>
    /// <param name="enumerator">The captured local entries.</param>
    /// <returns>The captured property/value identities.</returns>
    private static Dictionary<DependencyProperty, object?> Capture(LocalValueEnumerator enumerator)
    {
        var entries = new Dictionary<DependencyProperty, object?>();
        while (enumerator.MoveNext())
        {
            var entry = enumerator.Current;
            entries.Add(entry.Property, entry.Value);
        }

        return entries;
    }

    /// <summary>Captures a synchronous failure without moving dispatcher-sensitive work past an assertion await.</summary>
    /// <param name="action">The guarded action.</param>
    /// <returns>The actual failure, or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs an actual foreign-thread observation and propagates its failure after bounded completion.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="observe">The observation.</param>
    /// <returns>The completed observation.</returns>
    private static T RunOnNewThread<T>(Func<T> observe)
    {
        const int WorkerTimeoutSeconds = 10;
        T? result = default;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                result = observe();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            throw new TimeoutException("The local-value observation did not complete.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Supplies all lower precedence origins and a distinct animated/coerced effective value.</summary>
    private sealed class LayerOwner : DependencyObject
    {
        /// <summary>Defines the maximum coerced effective value.</summary>
        internal const int CoercionLimit = 10;

        /// <summary>Identifies an observed but unassigned default.</summary>
        internal static readonly DependencyProperty DefaultProperty = DependencyProperty.Register("LocalEnumerationDefault", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a style-only assignment.</summary>
        internal static readonly DependencyProperty StyleProperty = DependencyProperty.Register("LocalEnumerationStyle", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies an ancestor-only assignment.</summary>
        internal static readonly DependencyProperty InheritedProperty = DependencyProperty.Register("LocalEnumerationInherited", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a template-only assignment.</summary>
        internal static readonly DependencyProperty TemplateProperty = DependencyProperty.Register("LocalEnumerationTemplate", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a style-trigger-only assignment.</summary>
        internal static readonly DependencyProperty StyleTriggerProperty = DependencyProperty.Register("LocalEnumerationStyleTrigger", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a template-trigger-only assignment.</summary>
        internal static readonly DependencyProperty TemplateTriggerProperty = DependencyProperty.Register("LocalEnumerationTemplateTrigger", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a parent-trigger-only assignment.</summary>
        internal static readonly DependencyProperty ParentTriggerProperty = DependencyProperty.Register("LocalEnumerationParentTrigger", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Identifies a locally assigned null.</summary>
        internal static readonly DependencyProperty NullProperty = DependencyProperty.Register("LocalEnumerationNull", typeof(object), typeof(DependencyObject));

        /// <summary>Identifies an attached local reference value.</summary>
        internal static readonly DependencyProperty AttachedProperty = DependencyProperty.RegisterAttached("LocalEnumerationAttached", typeof(object), typeof(DependencyObject));

        /// <summary>Identifies a local base assignment with an independently modified effective value.</summary>
        internal static readonly DependencyProperty ModifiedProperty = DependencyProperty.Register(
            "LocalEnumerationModified",
            typeof(int),
            typeof(DependencyObject),
            new(0, null, static (_, value) => Math.Min((int)value!, CoercionLimit)));

        /// <summary>Identifies the authorization for a read-only local value.</summary>
        internal static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly("LocalEnumerationReadOnly", typeof(int), typeof(DependencyObject), new(0));

        /// <summary>Gets the number of effective-value reads.</summary>
        internal int EffectiveReadCount { get; private set; }

        /// <inheritdoc/>
        public override object? GetValue(DependencyProperty dependencyProperty)
        {
            EffectiveReadCount++;
            return base.GetValue(dependencyProperty);
        }

        /// <summary>Assigns values at every supported lower precedence origin.</summary>
        internal void AssignLowerLayers()
        {
            const int InheritedLayerValue = 2;
            const int TemplateLayerValue = 3;
            const int StyleTriggerLayerValue = 4;
            const int TemplateTriggerLayerValue = 5;
            const int ParentTriggerLayerValue = 6;
            SetStyleValue(StyleProperty, 1);
            SetInheritedValue(InheritedProperty, InheritedLayerValue);
            SetTemplateValue(TemplateProperty, TemplateLayerValue);
            SetStyleTriggerValue(StyleTriggerProperty, StyleTriggerLayerValue);
            SetTemplateTriggerValue(TemplateTriggerProperty, TemplateTriggerLayerValue);
            SetParentTemplateTriggerValue(ParentTriggerProperty, ParentTriggerLayerValue);
        }

        /// <summary>Starts an independent effective-read observation.</summary>
        internal void ResetReadCount() => EffectiveReadCount = 0;

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) =>
            ReferenceEquals(dependencyProperty, ModifiedProperty) ? (int)baseValue! + CoercionLimit : baseValue;

        /// <inheritdoc/>
        protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty) => ReferenceEquals(dependencyProperty, ModifiedProperty);
    }

    /// <summary>Provides a genuine Freezable owner with scalar local assignments.</summary>
    private sealed class FrozenOwner : Freezable
    {
        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FrozenOwner();
    }

    /// <summary>Records whether enumeration identity hashing invokes a payload callback.</summary>
    /// <param name="onHash">The callback to observe.</param>
    private sealed class HashCallbackValue(Action onHash)
    {
        /// <summary>Stores the hash callback.</summary>
        private readonly Action _onHash = onHash;

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            _onHash();
            return 0;
        }
    }

    /// <summary>Distinguishes reference identity from user-defined value equality.</summary>
    private sealed class EqualValue
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualValue;

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
