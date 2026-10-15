// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises genuine empty and first-use property contracts without inspecting storage fields.</summary>
[NotInParallel]
public sealed class LazyPropertyStorageTests
{
    /// <summary>The first independently assigned value.</summary>
    private const int AssignedValue = 23;

    /// <summary>The assignment made by a genuine coercion callback.</summary>
    private const int NestedValue = 17;

    /// <summary>The bounded foreign-owner handoff deadline.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The expected style precedence value.</summary>
    private const int StyleValue = 2;

    /// <summary>The expected template-trigger precedence value.</summary>
    private const int TemplateTriggerValue = 3;

    /// <summary>The expected style-trigger precedence value.</summary>
    private const int StyleTriggerValue = 4;

    /// <summary>The expected template precedence value.</summary>
    private const int TemplateValue = 5;

    /// <summary>The expected parent-template-trigger precedence value.</summary>
    private const int ParentValue = 6;

    /// <summary>The frozen-base result's position in the four public clone modes.</summary>
    private const int FrozenCopyIndex = 2;

    /// <summary>Empty reads and missing clears leave real local enumeration empty before the first assignment.</summary>
    /// <returns>The completed owner-thread assertions.</returns>
    [Test]
    public Task EmptyReadsAndClearsThenFirstLocalAssignment()
    {
        var owner = new LayerOwner();
        owner.ClearEveryLayer(LayerOwner.ValueProperty);
        var empty = owner.GetLocalValueEnumerator();
        Check(empty.Count == 0 && !empty.MoveNext(), "Missing clears must leave the actual local snapshot empty.");
        Check(Equals(owner.GetValue(LayerOwner.ValueProperty), 0), "A fresh default read must preserve the metadata value.");
        Check(!owner.HasLocalValue(LayerOwner.ValueProperty) && !owner.HasTemplateValue(LayerOwner.ValueProperty), "Default reads must not become assignments.");
        Check(ReferenceEquals(owner.ReadLocalValue(LayerOwner.ValueProperty), DependencyProperty.UnsetValue), "An absent local must remain UnsetValue.");
        owner.SetValue(LayerOwner.ValueProperty, AssignedValue);
        var assigned = owner.GetLocalValueEnumerator();
        owner.ClearValue(LayerOwner.ValueProperty);
        Check(assigned.Count == 1 && assigned.MoveNext() && Equals(assigned.Current.Value, AssignedValue), "The independently captured first local assignment must survive later clearing.");
        Check(owner.GetLocalValueEnumerator().Count == 0 && Equals(owner.GetValue(LayerOwner.ValueProperty), 0), "Clearing the actual first write must restore default and remove local membership.");
        return Task.CompletedTask;
    }

    /// <summary>A coercion callback can make the first assignment to the same layer without outer admission losing it.</summary>
    /// <returns>The completed reentrant public-operation assertions.</returns>
    [Test]
    public Task FirstLayerWritePreservesReentrantOtherAssignment()
    {
        var owner = new LayerOwner();
        owner.Reenter = () => owner.Style(LayerOwner.OtherProperty, NestedValue);
        owner.Style(LayerOwner.ValueProperty, AssignedValue);
        Check(Equals(owner.GetValue(LayerOwner.ValueProperty), AssignedValue), "The outer genuine style assignment must commit.");
        Check(Equals(owner.GetValue(LayerOwner.OtherProperty), NestedValue), "Outer admission must preserve the other first-layer assignment made inside coercion.");
        owner.ClearStyle(LayerOwner.ValueProperty);
        Check(
            Equals(owner.GetValue(LayerOwner.ValueProperty), 0) && Equals(owner.GetValue(LayerOwner.OtherProperty), NestedValue),
            "Clearing one assignment must not erase the reentrant independent identity.");
        Check(owner.GetLocalValueEnumerator().Count == 0, "Style assignments must remain outside the real local enumeration.");
        return Task.CompletedTask;
    }

    /// <summary>Every precedence layer remains independent, including a locally assigned null.</summary>
    /// <returns>The completed fallback-order assertions.</returns>
    [Test]
    public Task IndependentLayersAndNullLocalRetainTheirPrecedence()
    {
        var owner = new LayerOwner();
        var property = LayerOwner.ValueProperty;
        owner.Inherited(property, 1);
        owner.Style(property, StyleValue);
        owner.TemplateTrigger(property, TemplateTriggerValue);
        owner.StyleTrigger(property, StyleTriggerValue);
        owner.SetTemplateValue(property, TemplateValue);
        owner.ParentTrigger(property, ParentValue);
        owner.SetValue(property, null);
        Check(owner.GetValue(property) is null && owner.HasLocalValue(property), "A real assigned null must shadow every lower layer.");
        var snapshot = owner.GetLocalValueEnumerator();
        Check(snapshot.Count == 1 && snapshot.MoveNext() && snapshot.Current.Value is null, "Local enumeration must preserve assigned null.");
        owner.ClearValue(property);
        Check(Equals(owner.GetValue(property), ParentValue), "Cleared local must expose parent-template trigger.");
        owner.ClearParentTrigger(property);
        Check(Equals(owner.GetValue(property), TemplateValue), "Cleared parent trigger must expose template.");
        owner.ClearTemplateValue(property);
        Check(Equals(owner.GetValue(property), StyleTriggerValue), "Cleared template must expose style trigger.");
        owner.ClearStyleTrigger(property);
        Check(Equals(owner.GetValue(property), TemplateTriggerValue), "Cleared style trigger must expose template trigger.");
        owner.ClearTemplateTrigger(property);
        Check(Equals(owner.GetValue(property), StyleValue), "Cleared template trigger must expose style.");
        owner.ClearStyle(property);
        Check(Equals(owner.GetValue(property), 1), "Cleared style must expose inheritance.");
        owner.ClearInherited(property);
        Check(Equals(owner.GetValue(property), 0), "Cleared inheritance must expose metadata fallback.");
        return Task.CompletedTask;
    }

    /// <summary>Custom outer hooks cannot transfer the first property store's authority to a foreign thread.</summary>
    /// <returns>The completed genuine owner-rejection assertions.</returns>
    [Test]
    public Task ForeignFirstUseCannotAdoptStorageEvenWithCustomHooks()
    {
        var owner = new PermissiveOuterHooks();
        Exception? read = null;
        Exception? write = null;
        var thread = new Thread(() =>
        {
            read = Capture(() => _ = owner.GetValue(LayerOwner.ValueProperty));
            write = Capture(() => owner.SetValue(LayerOwner.ValueProperty, AssignedValue));
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(WaitSeconds)), "The bounded foreign-owner attempt must finish.");
        Check(read is InvalidOperationException && write is InvalidOperationException, "The genuine creating-thread storage authority must reject both foreign first uses.");
        Check(Equals(owner.GetValue(LayerOwner.ValueProperty), 0) && owner.GetLocalValueEnumerator().Count == 0, "Rejected foreign admission must leave actual owner state unchanged.");
        owner.SetValue(LayerOwner.ValueProperty, AssignedValue);
        Check(Equals(owner.GetValue(LayerOwner.ValueProperty), AssignedValue), "The genuine owner must still admit its first real assignment.");
        return Task.CompletedTask;
    }

    /// <summary>Empty freezing and all four clone operations preserve public default values and immutable foreign reads.</summary>
    /// <returns>The completed genuine graph-operation assertions.</returns>
    [Test]
    public Task UnwrittenFreezableFreezeAndFourClonesPreserveDefaults()
    {
        var source = new EmptyNode();
        source.Freeze();
        EmptyNode[] copies =
        [
            (EmptyNode)source.Clone(),
            (EmptyNode)source.CloneCurrentValue(),
            (EmptyNode)source.GetAsFrozen(),
            (EmptyNode)source.GetCurrentValueAsFrozen(),
        ];
        foreach (var copy in copies)
        {
            Check(Equals(copy.GetValue(EmptyNode.ValueProperty), 0) && copy.GetLocalValueEnumerator().Count == 0, "Empty graph operations must preserve defaults without creating local assignments.");
        }

        Exception? foreignError = null;
        var thread = new Thread(() =>
        {
            foreignError = Capture(() =>
            {
                Check(Equals(source.GetValue(EmptyNode.ValueProperty), 0), "The genuine frozen source must permit default reading.");
                Check(copies[FrozenCopyIndex].IsFrozen && Equals(copies[FrozenCopyIndex].GetValue(EmptyNode.ValueProperty), 0), "The genuine frozen clone must permit foreign default reading.");
            });
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(WaitSeconds)) && foreignError is null, "Immutable empty storage must remain readable on a foreign thread.");
        Check(Capture(() => source.SetValue(EmptyNode.ValueProperty, AssignedValue)) is InvalidOperationException, "Empty frozen state must still veto mutation.");
        return Task.CompletedTask;
    }

    /// <summary>Observation initializes effective state without local promotion and preserves real first-write failure and freeze veto.</summary>
    /// <returns>The completed observer/publication assertions.</returns>
    [Test]
    public Task ObserveBeforeFirstWriteKeepsAssignmentsAndFreezeProtocol()
    {
        var source = new EmptyNode();
        var failure = new InvalidOperationException("actual first-write observer failure");
        var values = new List<object?>();
        var observable = source.ObserveValue(EmptyNode.ValueProperty);
        using var subscription = observable.Subscribe(new RecordingObserver(value =>
        {
            values.Add(value);
            if (!Equals(value, AssignedValue))
            {
                return;
            }

            throw failure;
        }));
        Check(values.Count == 1 && Equals(values[0], 0) && source.GetLocalValueEnumerator().Count == 0, "Initial observation must replay effective default without promoting a local.");
        var actual = Capture(() => source.SetValue(EmptyNode.ValueProperty, AssignedValue));
        Check(ReferenceEquals(actual, failure) && Equals(source.GetValue(EmptyNode.ValueProperty), AssignedValue), "Observer failure must preserve the exact error after real value commit.");
        Check(source.HasLocalValue(EmptyNode.ValueProperty), "The first write must remain an actual assignment after its observer fails.");
        source.Freeze();
        Check(Capture(() => observable.Subscribe(new RecordingObserver(values.Add)).Dispose()) is InvalidOperationException, "An earlier observable must reject subscription after actual freeze.");
        return Task.CompletedTask;
    }

    /// <summary>Captures a real public operation's exception without changing its identity.</summary>
    /// <param name="operation">The actual public operation.</param>
    /// <returns>The same thrown exception or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks independent observed state rather than storage representation.</summary>
    /// <param name="condition">The independently observed requirement.</param>
    /// <param name="message">The specific contract requirement.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes real protected precedence operations for an independent owned dependency object.</summary>
    private class LayerOwner : DependencyObject
    {
        /// <summary>The real property whose coercion may reenter another assignment.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(LayerOwner), new(0, null, static (owner, value) =>
        {
            var target = (LayerOwner)owner;
            var reentry = target.Reenter;
            target.Reenter = null;
            reentry?.Invoke();
            return value;
        }));

        /// <summary>A separate real property receiving the nested assignment.</summary>
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(object), typeof(LayerOwner), new(0));

        /// <summary>Gets or sets the independent one-shot coercion callback.</summary>
        internal Action? Reenter { get; set; }

        /// <summary>Applies a genuine style value.</summary>
        /// <param name="property">The actual property identity.</param>
        /// <param name="value">The requested layer assignment.</param>
        internal void Style(DependencyProperty property, object? value) => SetStyleValue(property, value);

        /// <summary>Applies a genuine inherited value.</summary>
        /// <param name="property">The actual property identity.</param>
        /// <param name="value">The requested layer assignment.</param>
        internal void Inherited(DependencyProperty property, object? value) => SetInheritedValue(property, value);

        /// <summary>Applies a genuine style trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        /// <param name="value">The requested layer assignment.</param>
        internal void StyleTrigger(DependencyProperty property, object? value) => SetStyleTriggerValue(property, value);

        /// <summary>Applies a genuine template trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        /// <param name="value">The requested layer assignment.</param>
        internal void TemplateTrigger(DependencyProperty property, object? value) => SetTemplateTriggerValue(property, value);

        /// <summary>Applies a genuine parent template trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        /// <param name="value">The requested layer assignment.</param>
        internal void ParentTrigger(DependencyProperty property, object? value) => SetParentTemplateTriggerValue(property, value);

        /// <summary>Removes the genuine style layer.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearStyle(DependencyProperty property) => ClearStyleValue(property);

        /// <summary>Removes the genuine inherited layer.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearInherited(DependencyProperty property) => ClearInheritedValue(property);

        /// <summary>Removes the genuine style trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearStyleTrigger(DependencyProperty property) => ClearStyleTriggerValue(property);

        /// <summary>Removes the genuine template trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearTemplateTrigger(DependencyProperty property) => ClearTemplateTriggerValue(property);

        /// <summary>Removes the genuine parent trigger.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearParentTrigger(DependencyProperty property) => ClearParentTemplateTriggerValue(property);

        /// <summary>Attempts missing clears on every actual layer.</summary>
        /// <param name="property">The actual property identity.</param>
        internal void ClearEveryLayer(DependencyProperty property)
        {
            ClearValue(property);
            ClearStyleValue(property);
            ClearInheritedValue(property);
            ClearStyleTriggerValue(property);
            ClearTemplateTriggerValue(property);
            ClearParentTemplateTriggerValue(property);
            ClearTemplateValue(property);
        }
    }

    /// <summary>Tests that user-overridable outer hooks do not replace the creating-thread storage authority.</summary>
    private sealed class PermissiveOuterHooks : LayerOwner
    {
        /// <inheritdoc/>
        protected override bool IsReadAccessThreadIndependent => true;

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
        }
    }

    /// <summary>Provides genuine empty Freezable graph operations without custom field-copy state.</summary>
    private sealed class EmptyNode : Freezable
    {
        /// <summary>The real metadata default exercised through freeze and observation.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(object), typeof(EmptyNode), new(0));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new EmptyNode();
    }

    /// <summary>Receives genuine synchronous effective-value observations.</summary>
    /// <param name="next">The actual user callback.</param>
    private sealed class RecordingObserver(Action<object?> next) : IObserver<object?>
    {
        /// <inheritdoc/>
        public void OnNext(object? value) => next(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }
}
