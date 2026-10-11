// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains effective-entry membership at dependency-property acceptance boundaries.</summary>
public partial class DependencyObject
{
    /// <summary>Retains the exact clone slot read across the virtual effective-value hook.</summary>
    [ThreadStatic]
    private static CloneDeferredRead? _activeCloneDeferredRead;

    /// <summary>Captures observed defaults separately from native effective entries for RPF extension modifiers.</summary>
    /// <param name="captured">The native cursor already captured for this copy.</param>
    /// <returns>The potentially modified defaults, without evaluating values or modifier callbacks.</returns>
    internal DependencyProperty[] CaptureCloneExtensionProperties(CloneEntryCursor captured)
    {
        if (_storedProperties is not { } stored)
        {
            return [];
        }

        List<DependencyProperty>? properties = null;
        foreach (var property in stored)
        {
            var index = captured.FindProperty(property.GlobalIndex);
            if (index == captured.Count || !ReferenceEquals(captured.Entries![index].Property, property))
            {
                (properties ??= []).Add(property);
            }
        }

        if (properties is null)
        {
            return [];
        }

        var result = properties.ToArray();
        Array.Sort(result, static (left, right) => left.GlobalIndex.CompareTo(right.GlobalIndex));
        return result;
    }

    /// <summary>Reads an RPF extension origin at its established current-copy callback boundary.</summary>
    /// <param name="property">The potentially modified default.</param>
    /// <returns>The actual current assignment or UnsetValue for an unmodified default.</returns>
    internal object? ReadCurrentCloneValue(DependencyProperty property)
    {
        var value = GetValue(property);
        var assigned = HasValueAboveInheritance(property) || _inheritedValues?.ContainsKey(property) == true;
        return assigned || HasCurrentAssignmentModifier(property, value) ? value : DependencyProperty.UnsetValue;
    }

    /// <summary>Resolves a native clone slot using the property identity retained by the clone cursor.</summary>
    /// <param name="property">The property currently occupying the numeric slot.</param>
    /// <param name="capturedProperty">The property retained before resolving that slot.</param>
    /// <returns>The slot's effective value, validated against the retained identity when deferred.</returns>
    internal object? ReadCurrentCloneSlotValue(DependencyProperty property, DependencyProperty capturedProperty)
    {
        if (IsSealed)
        {
            return GetValue(property);
        }

        VerifyAccess();
        if (ReadCurrentValueModifier(property) is not { Deferred: { } deferred } request ||
            (deferred.Factory is null && !deferred.IsResolvedUnset))
        {
            return GetValue(property);
        }

        var previous = _activeCloneDeferredRead;
        _activeCloneDeferredRead = new(this, property, capturedProperty, request, deferred);
        try
        {
            return GetValueCore(property);
        }
        finally
        {
            _activeCloneDeferredRead = previous;
        }
    }

    /// <summary>Reconciles an accepted raw or effective mutation without evaluating application code.</summary>
    /// <param name="property">The accepted property.</param>
    private void UpdateCloneEntry(DependencyProperty property)
    {
        if (this is not Freezable freezable)
        {
            return;
        }

        var present = HasCloneLocalOrTemplateSource(property) || HasCloneLowerSource(property) || HasCloneModifiedSource(property);
        freezable.AcceptCloneCursorEntry(property, present, ReadLocalExpression(property) is not null);
    }

    /// <summary>Publishes the initial cursor before immutable reads become available.</summary>
    private void PublishFrozenCloneEntries()
    {
        if (this is not Freezable freezable)
        {
            return;
        }

        freezable.PublishCloneCursor();
    }

    /// <summary>Checks locally retained raw sources without invoking source evaluation.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <returns>Whether a local or template source remains.</returns>
    private bool HasCloneLocalOrTemplateSource(DependencyProperty property) =>
        _localValues?.ContainsKey(property) == true || _parentTemplateTriggerValues?.ContainsKey(property) == true ||
        _templateValues?.ContainsKey(property) == true || _styleTriggerValues?.ContainsKey(property) == true ||
        _templateTriggerValues?.ContainsKey(property) == true;

    /// <summary>Checks lower sources without resolving metadata defaults.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <returns>Whether an accepted lower source remains.</returns>
    private bool HasCloneLowerSource(DependencyProperty property) =>
        _styleValues?.ContainsKey(property) == true || _inheritedValues?.ContainsKey(property) == true ||
        (_localValues is CurrentValueStorage storage && storage.TryReadAcceptedSource(property, out var source) &&
            source.Source != BaseValueSourceInternal.Default);

    /// <summary>Checks genuine accepted modifiers independently of raw local membership.</summary>
    /// <param name="property">The accepted identity.</param>
    /// <returns>Whether an accepted modifier requires an effective entry.</returns>
    private bool HasCloneModifiedSource(DependencyProperty property) =>
        ReadCurrentValueModifier(property) is not null ||
        (_localValues is CurrentValueStorage storage && storage.HasMetadataCoercion(property)) || TryReadAnimationOutput(property, out _);

    /// <summary>Retains only the property identity and native expression flag needed by copying.</summary>
    /// <param name="Property">The effective property identity.</param>
    /// <param name="IsExpression">Whether the raw slot contains an expression.</param>
    internal readonly record struct CloneEntry(DependencyProperty Property, bool IsExpression)
    {
        /// <summary>Gets the native invalid index for a cleared entry.</summary>
        private int PropertyIndex => Property?.GlobalIndex ?? -1;

        /// <summary>Resolves a native cleared index through the registration array, preserving its runtime bounds failure.</summary>
        /// <returns>The property identity.</returns>
        internal DependencyProperty ResolveProperty() => Property ?? DependencyProperty.CaptureRegisteredProperties()[PropertyIndex];
    }

    /// <summary>Retains a particular array independently of subsequent owner growth.</summary>
    /// <param name="Entries">The captured effective-entry array.</param>
    /// <param name="Count">The captured occupied count.</param>
    /// <param name="IsFrozen">Whether immutable storage had already been published when this cursor was captured.</param>
    internal readonly record struct CloneEntryCursor(CloneEntry[]? Entries, int Count, bool IsFrozen = false)
    {
        /// <summary>Reads an entry from the captured array after preceding callbacks.</summary>
        /// <param name="index">The captured numeric position.</param>
        /// <returns>The identity and flags currently in the captured array.</returns>
        internal CloneEntry GetEntry(int index)
        {
            var entry = Entries![index];
            return entry with { Property = entry.ResolveProperty() };
        }

        /// <summary>Finds the sorted insertion position without comparing application values.</summary>
        /// <param name="globalIndex">The registered property index.</param>
        /// <returns>The matching entry or insertion position.</returns>
        internal int FindProperty(int globalIndex)
        {
            var lower = 0;
            var upper = Count;
            while (lower < upper)
            {
                var middle = lower + ((upper - lower) >> 1);
                if (Entries![middle].Property.GlobalIndex < globalIndex)
                {
                    lower = middle + 1;
                }
                else
                {
                    upper = middle;
                }
            }

            return lower;
        }
    }

    /// <summary>Certifies only the exact deferred request selected for one clone slot.</summary>
    /// <param name="Owner">The source instance.</param>
    /// <param name="Property">The live numeric slot's property identity.</param>
    /// <param name="CapturedProperty">The property retained by the captured cursor.</param>
    /// <param name="Request">The selected accepted modifier.</param>
    /// <param name="Deferred">The selected deferred state, including a resolved UnsetValue.</param>
    private readonly record struct CloneDeferredRead(
        DependencyObject Owner,
        DependencyProperty Property,
        DependencyProperty CapturedProperty,
        CurrentValueRequest Request,
        DeferredCurrentValue Deferred);
}
