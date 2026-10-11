// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using InheritedValueContext = (ulong ParentVersion, ulong RequestVersion, ulong SourceVersion);

namespace System.Windows;

/// <summary>Stores dependency-property values on its creating thread through RPF.Core.</summary>
[System.ComponentModel.TypeDescriptionProvider(typeof(MS.Internal.ComponentModel.DependencyObjectProvider))]
public partial class DependencyObject : DispatcherObject
{
    /// <summary>The invalid property value message.</summary>
    private const string InvalidValueMessage = "The value does not match the property type.";

    /// <summary>Retains storage authority from construction even before a property store is needed.</summary>
    private readonly Thread _propertyOwner = Thread.CurrentThread;

    /// <summary>Stores effective values only after an actual write or observation requires them.</summary>
    private ReactivePropertyStore? _properties;

    /// <summary>Stores explicit assignments independently of effective values.</summary>
    private Dictionary<DependencyProperty, object?>? _localValues;

    /// <summary>Stores style values below explicit assignments.</summary>
    private Dictionary<DependencyProperty, object?>? _styleValues;

    /// <summary>Stores ancestor values below style and local assignments.</summary>
    private Dictionary<DependencyProperty, object?>? _inheritedValues;

    /// <summary>Stores parent template trigger values.</summary>
    private Dictionary<DependencyProperty, object?>? _parentTemplateTriggerValues;

    /// <summary>Stores parent template attribute values.</summary>
    private Dictionary<DependencyProperty, object?>? _templateValues;

    /// <summary>Stores style trigger values.</summary>
    private Dictionary<DependencyProperty, object?>? _styleTriggerValues;

    /// <summary>Stores control template trigger values.</summary>
    private Dictionary<DependencyProperty, object?>? _templateTriggerValues;

    /// <summary>Tracks initialized effective property identities.</summary>
    private HashSet<DependencyProperty>? _storedProperties;

    /// <summary>Stores immutable effective values for frozen readers.</summary>
    private Dictionary<DependencyProperty, object?>? _frozenValues;

    /// <summary>Tracks effective child ownership.</summary>
    private Dictionary<DependencyProperty, Freezable>? _freezableChildren;

    /// <summary>Tracks non-Freezable values offered inheritance context before property notifications.</summary>
    private Dictionary<DependencyProperty, DependencyObject>? _ordinaryInheritanceChildren;

    /// <summary>Gets whether this instance has published an immutable, read-only state.</summary>
    public bool IsSealed => IsSealedCore;

    /// <summary>Gets the interned descriptor for this instance's CLR type.</summary>
#nullable disable annotations
    public DependencyObjectType DependencyObjectType
#nullable restore annotations
        => DependencyObjectType.FromSystemType(GetType());

    /// <summary>Gets whether immutable dependency-property snapshots permit reads without dispatcher affinity.</summary>
    internal override bool IsDispatcherAccessThreadIndependent => IsReadAccessThreadIndependent;

    /// <summary>Gets whether this instance has completed immutable publication.</summary>
    internal virtual bool IsSealedCore => false;

    /// <summary>Gets whether immutable state permits reads on any thread.</summary>
    protected virtual bool IsReadAccessThreadIndependent => false;

    /// <summary>Compares dependency objects by reference identity.</summary>
    /// <param name="obj">The object to compare with this instance.</param>
    /// <returns>Whether the object is this exact instance.</returns>
#nullable disable annotations
    public sealed override bool Equals(object obj)
#nullable restore annotations
        => ReferenceEquals(this, obj);

    /// <summary>Returns the ordinary stable identity hash for this instance.</summary>
    /// <returns>The identity hash without invoking application value equality.</returns>
    public sealed override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

    /// <summary>Performs the get value operation.</summary>
    /// <param name = "dp">The property value.</param>
    /// <returns>The operation result.</returns>
#nullable disable annotations
    public object GetValue(DependencyProperty dp)
#nullable restore annotations
    {
        if (_activeCloneDeferredRead is not { } previous)
        {
            return GetValueCore(dp);
        }

        _activeCloneDeferredRead = null;
        try
        {
            return GetValueCore(dp);
        }
        finally
        {
            _activeCloneDeferredRead = previous;
        }
    }

    /// <summary>Performs the has local value operation.</summary>
    /// <param name = "property">The property value.</param>
    /// <returns>The operation result.</returns>
    public bool HasLocalValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _localValues?.ContainsKey(property) == true;
    }

    /// <summary>Reads an explicit local assignment without resolving coercion or lower value layers.</summary>
    /// <param name="dp">The property identity.</param>
    /// <returns>The local value, including null, or <see cref="DependencyProperty.UnsetValue"/>.</returns>
#nullable disable annotations
    public object ReadLocalValue(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        ValidateLocalValueRead(dp);
        if (IsSealed)
        {
            return ReadFrozenLocalValue(dp, Volatile.Read(ref _localValues));
        }

        var raw = TryGetLayerValue(_localValues, dp, out var value) ? value : DependencyProperty.UnsetValue;
        return ProjectDeferredLocalValue(dp, ReadProjectedLocalExpression(dp) ?? raw);
    }

    /// <summary>Captures the locally assigned property identifiers and values without evaluating effective values.</summary>
    /// <returns>An independent enumerator over the local assignments at the time of this call.</returns>
    public LocalValueEnumerator GetLocalValueEnumerator()
    {
        VerifyAccess();
        ValidateLocalValueRead(null);
        if (IsSealed)
        {
            return CaptureFrozenLocalValues(Volatile.Read(ref _localValues));
        }

        return HasDeferredCurrentLocalProjection() ? CaptureDeferredCurrentLocalValues() : CaptureOrdinaryLocalValues();
    }

    /// <summary>Performs the set value operation.</summary>
    /// <param name = "dp">The property value.</param>
    /// <param name = "value">The value.</param>
#nullable disable annotations
    public void SetValue(DependencyProperty dp, object value)
#nullable restore annotations
    {
        SetValueCore(dp, value);
    }

    /// <summary>Assigns a read-only property using its authorization key.</summary>
    /// <param name="key">The property's authorization key.</param>
    /// <param name="value">The local value.</param>
#nullable disable annotations
    public void SetValue(DependencyPropertyKey key, object value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(key);
        key.DependencyProperty.ValidateKey(key);
        SetLocalValue(key.DependencyProperty, value);
    }

    /// <summary>Changes the current value while preserving its expression.</summary>
    /// <param name="dp">The property identity.</param>
    /// <param name="value">The current value.</param>
#nullable disable annotations
    public void SetCurrentValue(DependencyProperty dp, object value)
#nullable restore annotations
    {
        var previous = _activeTrackedCurrentWrite;
        var previousWrite = _currentValueWrite;
        _activeTrackedCurrentWrite = _pendingTrackedCurrentWrite;
        _pendingTrackedCurrentWrite = null;
        _currentValueWrite = (this, dp);
        try
        {
            SetCurrentValueCore(dp, value);
        }
        finally
        {
            _activeTrackedCurrentWrite = previous;
            _currentValueWrite = previousWrite;
        }
    }

    /// <summary>Performs the clear value operation.</summary>
    /// <param name = "dp">The property identity.</param>
#nullable disable annotations
    public void ClearValue(DependencyProperty dp)
#nullable restore annotations
    {
        ClearValueCore(dp);
    }

    /// <summary>Clears a read-only property's local value using its authorization key.</summary>
    /// <param name="key">The property's authorization key.</param>
#nullable disable annotations
    public void ClearValue(DependencyPropertyKey key)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(key);
        key.DependencyProperty.ValidateKey(key);
        ClearLocalValue(key.DependencyProperty);
    }

    /// <summary>Recomputes an effective value from its preserved precedence-layer value.</summary>
    /// <param name="dp">The property identity.</param>
#nullable disable annotations
    public void CoerceValue(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyMutationAccess();
        SetAdmittedValue(dp, null, true, true);
    }

    /// <summary>Re-evaluates the effective value for the specified dependency property.</summary>
    /// <param name="dp">The property identity to invalidate.</param>
#nullable disable annotations
    public void InvalidateProperty(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyMutationAccess();
        SetAdmittedValue(dp, null, true, true, invalidate: true);
    }

    /// <summary>Assigns a value in the Template layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    public void SetTemplateValue(DependencyProperty property, object? value) => SetLayerValue(ref _templateValues, property, value, ExpressionValuePriority.Template);

    /// <summary>Removes a value from the Template layer.</summary>
    /// <param name="property">The property identity.</param>
    public void ClearTemplateValue(DependencyProperty property) => ClearLayerValue(ref _templateValues, property, ExpressionValuePriority.Template);

    /// <summary>Determines whether the parent template supplies a value.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>Whether a parent template attribute is present.</returns>
    public bool HasTemplateValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return _templateValues?.ContainsKey(property) == true;
    }

    /// <summary>Reads local/current ownership for component discovery without projecting a value or invoking serialization overrides.</summary>
    /// <param name="property">The registered identity.</param>
    /// <returns>Whether an explicit local or accepted current assignment is present.</returns>
    internal bool ContainsDescriptorValue(DependencyProperty property) =>
        ReadCurrentValueModifier(property) is { Coerced: null } ||
        (TryGetLayerValue(_localValues, property, out var value) && !ReferenceEquals(value, DependencyProperty.UnsetValue)) || HasLocalExpression(property);

    /// <summary>Publishes an expression's pending base only while its owner request remains authoritative.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The pending expression base value.</param>
    /// <param name="expression">The real expression owner.</param>
    /// <param name="request">The captured owner request.</param>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    internal void SetExpressionValue(DependencyProperty property, object? value, Expression expression, ulong request, bool template)
    {
        if (!ValidateExpressionValue(property, value, expression, request))
        {
            return;
        }

        var source = CaptureCurrentValueSource() with { CanReplace = expression.IsValuePublicationCurrent(request) };
        InitializeStorage(property, expression, request);
        var reevaluated = false;
        while (expression.IsValueRequestCurrent(request))
        {
            var previous = ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
            if (IsSealed || !expression.IsValueRequestCurrent(request))
            {
                return;
            }

            var candidate = ResolveExpressionCandidate(property, value, template, expression, out var selectedSource);
            using var phase = BeginValuePublication(property, template ? TemplateExpressionPublication : LocalExpressionPublication);
            phase.ResolvedSource = selectedSource;
            var publication = new ValuePublication(expression, request, Source: source, Phase: phase);
            UpdateEffectiveValue(property, candidate, previous, publication, value, template);
            if (!FinishExpressionPublication(property, value, expression, template, publication))
            {
                return;
            }

            if ((template && TryGetTemplateHigherValue(property, out _)) || reevaluated)
            {
                return;
            }

            reevaluated = true;
            expression.RestartEffectiveValueRequest();
        }
    }

    /// <summary>Initializes target observations without allowing retired requests to overwrite a newer value.</summary>
    /// <param name="property">The observed target property.</param>
    /// <param name="expression">The observation owner.</param>
    /// <param name="request">The captured owner request.</param>
    /// <returns>The real observation, or null after owner retirement.</returns>
    internal IObservable<ReactivePropertyChange<object?>>? ObserveExpressionChanges(DependencyProperty property, Expression expression, ulong request)
    {
        InitializeStorage(property, expression, request);
        return !expression.IsDetached
            ? new MutationGuardedObservable<ReactivePropertyChange<object?>>(this, GetPropertyStore().ObserveChanges(property.Storage))
            : null;
    }

    /// <summary>Reads the stored local or current value for internal cache identity checks.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The storage value before projecting a separately installed binding expression.</returns>
    internal object? ReadLocalStorageValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (IsSealed)
        {
            return ReadFrozenLocalValue(property, Volatile.Read(ref _localValues));
        }

        var raw = TryGetLayerValue(_localValues, property, out var value) ? value : DependencyProperty.UnsetValue;
        return ProjectDeferredLocalValue(property, raw);
    }

    /// <summary>Gets the local assignments without capturing them, when each one is read as it is stored, as <see cref="GetLocalValueEnumerator"/> reads it.</summary>
    /// <param name="values">
    /// Receives the stored local assignments, or null when none were made; an entry that holds <see cref="DependencyProperty.UnsetValue"/> is not a local value.
    /// The caller must not change them.
    /// </param>
    /// <param name="excluded">A property whose local value the caller reads on its own and ignores in the stored assignments, or null.</param>
    /// <returns>Whether the stored assignments are the local values of the other properties; false when current values, expressions or a sealed state project them.</returns>
    internal bool TryGetStoredLocalValues(out Dictionary<DependencyProperty, object?>? values, DependencyProperty? excluded)
    {
        VerifyAccess();
        ValidateLocalValueRead(null);
        values = _localValues;
        return !IsSealed && (values is not CurrentValueStorage current || !HasCurrentValueModifiers(current, excluded)) && CaptureProjectedLocalExpressions() is not { Count: > 0 };
    }

    /// <summary>Validates a local-value read without resolving a value.</summary>
    /// <param name="property">The requested property, or null for an enumeration snapshot.</param>
    internal virtual void ValidateLocalValueRead(DependencyProperty? property)
    {
    }

    /// <summary>Checks whether a physical projection remains selected without an independent current input or expression.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether the selected source retains a physical projection.</returns>
    internal bool HasUnmaskedPhysicalValueProjection(DependencyProperty property)
    {
        VerifyAccess();
        var modifier = ReadCurrentValueModifier(property);
        if (modifier?.Deferred?.Factory is null)
        {
            return false;
        }

        return ReadProjectedLocalExpression(property) is null &&
            (_localValues is not CurrentValueStorage storage ||
             !storage.AcceptedEntries.TryGetValue(property, out var entry) || !entry.HasCurrent);
    }

    /// <summary>Reads an owned expression identity without evaluating its producer.</summary>
    /// <param name="property">The inspected local property.</param>
    /// <returns>The expression represented by the local slot.</returns>
    internal virtual Expression? ReadProjectedLocalExpression(DependencyProperty property) => ReadLocalExpression(property);

    /// <summary>Accepts a prepared projected expression identity at the raw commit boundary.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="expression">The expression whose invalidation was prepared.</param>
    internal virtual void AcceptPreparedExpressionIdentity(DependencyProperty property, Expression expression) { }

    /// <summary>Captures expression identities maintained outside the raw local dictionary.</summary>
    /// <returns>A callback-free snapshot, or null when raw local slots already contain every expression.</returns>
    internal virtual Dictionary<DependencyProperty, Expression>? CaptureProjectedLocalExpressions() => null;

    /// <summary>Reports an expression that owns a local origin even when it has no current value.</summary>
    /// <param name="property">The dependency property identity.</param>
    /// <returns>Whether a current local expression owns the property.</returns>
    internal virtual bool HasLocalExpression(DependencyProperty property) => ReadLocalExpression(property) is not null;

    /// <summary>Supplies the base value a metadata coerce callback receives, which an owner whose own selection produced the stored value replaces.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The value the engine would pass to the callback.</param>
    /// <returns>The value to pass to the callback.</returns>
    internal virtual object? ReadCoercionBase(DependencyProperty property, object? value) => value;

    /// <summary>Invalidates an expression request only when an accepted target mutation affects its origin.</summary>
    /// <param name="property">The changed property.</param>
    /// <param name="priority">The changed value layer.</param>
    /// <param name="changesBaseValue">Whether the request changes a precedence layer.</param>
    internal virtual void InvalidateExpressionValueRequest(DependencyProperty property, ExpressionValuePriority priority, bool changesBaseValue = true)
    {
        // Raw replacement retires its captured owner only at the accepted write.
        if (changesBaseValue || ReadLocalExpression(property) is not { } expression)
        {
            return;
        }

        expression.InvalidateEffectiveValueRequest();
    }

    /// <summary>Copies explicit assignments independently of coercion and lower layers.</summary>
    /// <param name="target">The private snapshot receiving local assignments.</param>
    internal void CopyLocalValuesTo(Dictionary<DependencyProperty, object?> target)
    {
        VerifyAccess();
        if (_localValues is not { } localValues)
        {
            return;
        }

        foreach (var pair in localValues)
        {
            target.Add(pair.Key, pair.Value);
        }
    }

    /// <summary>Captures effective values across stored precedence layers.</summary>
    /// <returns>A private effective-value snapshot.</returns>
    internal Dictionary<DependencyProperty, object?> CaptureEffectiveValues()
    {
        VerifyAccess();
        if (_frozenValues is { } frozen)
        {
            return new(frozen);
        }

        var identities = _storedProperties is { } stored ? new HashSet<DependencyProperty>(stored) : new HashSet<DependencyProperty>();
        AddLayerIdentities(identities, _localValues);
        AddLayerIdentities(identities, _styleValues);
        AddLayerIdentities(identities, _inheritedValues);
        AddLayerIdentities(identities, _parentTemplateTriggerValues);
        AddLayerIdentities(identities, _templateValues);
        AddLayerIdentities(identities, _styleTriggerValues);
        AddLayerIdentities(identities, _templateTriggerValues);
        var values = new Dictionary<DependencyProperty, object?>();
        foreach (var property in identities)
        {
            values.Add(property, GetValue(property));
        }

        return values;
    }

    /// <summary>Captures current assignments without promoting unmodified metadata defaults.</summary>
    /// <param name="target">The private snapshot receiving values with an actual layer or modifier origin.</param>
    internal void CopyCurrentAssignmentsTo(Dictionary<DependencyProperty, object?> target)
    {
        foreach (var pair in CaptureEffectiveValues())
        {
            var property = pair.Key;
            var assigned = HasValueAboveInheritance(property) || _inheritedValues?.ContainsKey(property) == true;
            var modified = !assigned && HasCurrentAssignmentModifier(property, pair.Value);
            if (assigned || modified)
            {
                target.Add(property, pair.Value);
            }
        }
    }

    /// <summary>Snapshots values retained by any layer, including hidden assignments.</summary>
    /// <returns>The descendants whose immutability must be checked.</returns>
    internal List<object?> CaptureRawSourceValues()
    {
        VerifyAccess();
        var values = new List<object?>();
        AddLayerValues(values, _localValues);
        AddLayerValues(values, _styleValues);
        AddLayerValues(values, _inheritedValues);
        AddLayerValues(values, _parentTemplateTriggerValues);
        AddLayerValues(values, _templateValues);
        AddLayerValues(values, _styleTriggerValues);
        AddLayerValues(values, _templateTriggerValues);
        CaptureCurrentValueDescendants(values);
        return values;
    }

    /// <summary>Resolves a mutable factory default for an ordinary owner.</summary>
    /// <param name="property">The defaulted property.</param>
    /// <param name="prototype">The immutable default.</param>
    /// <returns>The ordinary owner’s cached mutable default.</returns>
    internal virtual Freezable GetFactoryDefault(DependencyProperty property, Freezable prototype) => GetOrdinaryFactoryDefault(property, prototype);

    /// <summary>Releases an internal factory cache when an assigned value takes ownership.</summary>
    /// <param name="property">The assigned property.</param>
    /// <param name="value">The synchronized effective value.</param>
    internal virtual void RetireAssignedFactoryDefault(DependencyProperty property, object? value) => RetireOrdinaryAssignedFactoryDefault(property, value);

    /// <summary>Notifies an ordinary owner's metadata when its current Freezable value changes internally.</summary>
    /// <param name="property">The owning property.</param>
    /// <param name="child">The changed child.</param>
    /// <param name="isFreezeNotification">Whether the owner walk is already in progress.</param>
    internal void NotifyFreezableSubProperty(DependencyProperty property, Freezable child, bool isFreezeNotification = false)
    {
        var notifySealedOwner = isFreezeNotification && IsSealed;
        if (!notifySealedOwner)
        {
            VerifyMutationAccess();
        }

        var value = GetValue(property);
        if (!isFreezeNotification && !ReferenceEquals(value, child))
        {
            return;
        }

        var change = new DependencyPropertyChangedEventArgs(property, value!, value!);
        if (notifySealedOwner)
        {
            property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
            OnPropertyChanged(change);
            return;
        }

        PublishFreezableSubPropertyChange(change, isFreezeNotification);
    }

    /// <summary>Marks a subproperty notification as part of the active freeze wave.</summary>
    internal virtual void SuppressGraphNotificationForFreeze()
    {
    }

    /// <summary>Publishes values before the frozen flag becomes visible.</summary>
    /// <param name="values">An exclusively owned immutable snapshot.</param>
    /// <param name="defaultSources">Defaults certified at their actual snapshot producer.</param>
    internal void PublishFrozenValues(Dictionary<DependencyProperty, object?> values, HashSet<DependencyProperty> defaultSources)
    {
        PrepareFrozenCurrentValues();
        _properties?.ReleaseSubscriptions();
        _frozenDefaultSources = defaultSources;
        PublishFrozenCloneEntries();
        _frozenValues = values;
    }

    /// <summary>Releases the forward link table after immutable publication.</summary>
    internal void ReleaseFreezableChildren() => _freezableChildren = null;

    /// <summary>Reserves a parent-dependent request without allocating state for ordinary dependency objects.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The owning context and per-property request revisions.</returns>
    internal virtual InheritedValueContext BeginInheritedValueUpdate(DependencyProperty property) => default;

    /// <summary>Reads the current revisions after a supported callback.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <returns>The current owning context and per-property request revisions.</returns>
    internal virtual InheritedValueContext ReadInheritedValueContext(DependencyProperty property) => default;

    /// <summary>Checks hidden ancestor-layer authority independently of a newer higher-precedence source.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="context">The reserved ancestor request.</param>
    /// <returns>Whether the ancestor layer still belongs to this request.</returns>
    internal bool IsInheritedValueSourceCurrent(DependencyProperty property, InheritedValueContext context)
    {
        var current = ReadInheritedValueContext(property);
        return context.ParentVersion == current.ParentVersion && context.RequestVersion == current.RequestVersion;
    }

    /// <summary>Cancels only a pending inherited publication when another source changes the same identity.</summary>
    /// <param name="property">The changed property identity.</param>
    internal virtual void InvalidateInheritedValueRequest(DependencyProperty property)
    {
    }

    /// <summary>Commits only the inherited request reserved before its source was evaluated.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="value">The evaluated parent value.</param>
    /// <param name="context">The exact owning context and request revisions.</param>
    internal void SetInheritedValue(DependencyProperty property, object? value, InheritedValueContext context) =>
        SetLayerValue(ref _inheritedValues, property, value, ExpressionValuePriority.Inherited, guardParentContext: true, context);

    /// <summary>Clears only the inherited request reserved before its ancestry was evaluated.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="context">The exact owning context and request revisions.</param>
    internal void ClearInheritedValue(DependencyProperty property, InheritedValueContext context) =>
        ClearLayerValue(ref _inheritedValues, property, ExpressionValuePriority.Inherited, guardParentContext: true, context);

    /// <summary>Refreshes existing document formatting through the same parent-dependent commit fence.</summary>
    /// <param name="property">The inherited identity.</param>
    internal void RefreshInheritedEffectiveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyMutationAccess();
        using var phase = BeginValuePublication(property);
        var context = BeginInheritedValueUpdate(property);
        var value = ResolveValue(property, phase);
        var publication = new ValuePublication(GuardParentContext: true, Context: context, Phase: phase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        UpdateEffectiveValue(property, value, guardParentContext: true, context, phase);
    }

    /// <summary>Prepares internal publication ownership before application begin callbacks run.</summary>
    /// <param name="args">The pending effective-value transition.</param>
    /// <returns>An owned cleanup token, or null when no internal scope is needed.</returns>
    /// <remarks>An implementation that throws must release its own partially prepared resources.</remarks>
    internal virtual object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args) => null;

    /// <summary>Enters a prepared attempt immediately before the callback-free dependency-property storage write.</summary>
    /// <param name="args">The pending effective-value transition.</param>
    /// <param name="token">The nonnull prepared scope.</param>
    internal virtual void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token)
    {
    }

    /// <summary>Reads already initialized effective storage without resolving resources or invoking virtual getters.</summary>
    /// <param name="property">The initialized property identity.</param>
    /// <param name="fallback">The prepared prior value when no effective store exists.</param>
    /// <returns>The current raw effective identity, or the prepared fallback.</returns>
    internal object? ReadStoredEffectiveValue(DependencyProperty property, object? fallback) =>
        HasStoredValue(property) ? _properties!.GetValue(property.Storage) : fallback;

    /// <summary>Captures an inherited identity before its first observer can outlive the current parent context.</summary>
    /// <param name="property">The inherited identity being observed.</param>
    internal void InitializeInheritedObservationStorage(DependencyProperty property)
    {
        VerifyMutationAccess();
        if (HasStoredValue(property))
        {
            return;
        }

        var context = BeginInheritedValueUpdate(property);
        InitializeStorage(property, guardParentContext: true, context: context);
    }

    /// <summary>Releases a prepared scope even when application begin, publication or end callbacks fail.</summary>
    /// <param name="args">The attempted effective-value transition.</param>
    /// <param name="token">The nonnull token returned by preparation.</param>
    /// <param name="committed">Whether this invocation reached the actual effective storage write.</param>
    internal virtual void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
    {
    }

    /// <summary>Reports whether a property has a local value or expression eligible for serialization.</summary>
    /// <param name="dp">The dependency property identity.</param>
    /// <returns>Whether a local origin exists, including an explicitly assigned default or null.</returns>
#nullable disable annotations
    protected internal virtual bool ShouldSerializeProperty(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        return ReadCurrentValueModifier(dp) is { Coerced: null } ||
            (TryGetLayerValue(_localValues, dp, out var value) && !ReferenceEquals(value, DependencyProperty.UnsetValue)) || HasLocalExpression(dp);
    }

    /// <summary>Reads an effective value through the optional RPF extension hook.</summary>
    /// <param name="dp">The property identity.</param>
    /// <returns>The effective value.</returns>
    /// <remarks>This protected hook extends RPF; the public WPF-compatible method is nonvirtual.</remarks>
#nullable disable annotations
    protected virtual object GetValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        if (Volatile.Read(ref _frozenValues) is { } frozen)
        {
            return frozen.TryGetValue(dp, out var captured) ? captured : GetFrozenDefault(dp);
        }

        return GetReadOnlyValueGetter(dp) is { } read ? read(this).Value : ReadMutableEffectiveValue(dp);
    }

    /// <summary>Assigns an ordinary local value through the optional RPF extension hook.</summary>
    /// <param name="dp">The property identity.</param>
    /// <param name="value">The requested value.</param>
    /// <remarks>This protected hook extends RPF; the public WPF-compatible method is nonvirtual.</remarks>
#nullable disable annotations
    protected virtual void SetValueCore(DependencyProperty dp, object value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        dp.EnsureWritable();
        SetLocalValue(dp, value);
    }

    /// <summary>Changes the current value through the optional RPF extension hook.</summary>
    /// <param name="dp">The property identity.</param>
    /// <param name="value">The requested value.</param>
    /// <remarks>This protected hook extends RPF; the public WPF-compatible method is nonvirtual.</remarks>
#nullable disable annotations
    protected virtual void SetCurrentValueCore(DependencyProperty dp, object value)
#nullable restore annotations
    {
        var tracked = ClaimTrackedCurrentWrite(dp);
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(dp);
            dp.EnsureWritable();
            VerifyMutationAccess();

            // The RPF clear hook also retires framework-owned binding storage.
            ClearValueCore(dp);
            return;
        }

        ArgumentNullException.ThrowIfNull(dp);
        dp.EnsureWritable();
        VerifyMutationAccess();
        if (!dp.IsValidType(value))
        {
            throw new ArgumentException(InvalidValueMessage);
        }

        SetAdmittedValue(dp, value, true, validate: true, admission: (null, tracked));
    }

    /// <summary>Clears an ordinary local value through the optional RPF extension hook.</summary>
    /// <param name="dp">The property identity.</param>
    /// <remarks>This protected hook extends RPF; the public WPF-compatible method is nonvirtual.</remarks>
#nullable disable annotations
    protected virtual void ClearValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        dp.EnsureWritable();
        ClearLocalValue(dp);
    }

    /// <summary>Assigns a value in the Style layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetStyleValue(DependencyProperty property, object? value) => SetLayerValue(ref _styleValues, property, value, ExpressionValuePriority.Style);

    /// <summary>Removes a value from the Style layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearStyleValue(DependencyProperty property) => ClearLayerValue(ref _styleValues, property, ExpressionValuePriority.Style);

    /// <summary>Assigns the ancestor value below every explicit value layer.</summary>
    /// <param name="property">The inherited property.</param>
    /// <param name="value">The ancestor value.</param>
    protected void SetInheritedValue(DependencyProperty property, object? value) =>
        SetLayerValue(ref _inheritedValues, property, value, ExpressionValuePriority.Inherited, guardParentContext: true, BeginInheritedValueUpdate(property));

    /// <summary>Removes an ancestor assignment after detachment.</summary>
    /// <param name="property">The inherited property.</param>
    protected void ClearInheritedValue(DependencyProperty property) =>
        ClearLayerValue(ref _inheritedValues, property, ExpressionValuePriority.Inherited, guardParentContext: true, BeginInheritedValueUpdate(property));

    /// <summary>Assigns a value in the StyleTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetStyleTriggerValue(DependencyProperty property, object? value) => SetLayerValue(ref _styleTriggerValues, property, value, ExpressionValuePriority.StyleTrigger);

    /// <summary>Removes a value from the StyleTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearStyleTriggerValue(DependencyProperty property) => ClearLayerValue(ref _styleTriggerValues, property, ExpressionValuePriority.StyleTrigger);

    /// <summary>Assigns a value in the TemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetTemplateTriggerValue(DependencyProperty property, object? value) => SetLayerValue(ref _templateTriggerValues, property, value, ExpressionValuePriority.TemplateTrigger);

    /// <summary>Removes a value from the TemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearTemplateTriggerValue(DependencyProperty property) => ClearLayerValue(ref _templateTriggerValues, property, ExpressionValuePriority.TemplateTrigger);

    /// <summary>Assigns a value in the ParentTemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    protected void SetParentTemplateTriggerValue(DependencyProperty property, object? value) =>
        SetLayerValue(ref _parentTemplateTriggerValues, property, value, ExpressionValuePriority.ParentTemplateTrigger);

    /// <summary>Removes a value from the ParentTemplateTrigger layer.</summary>
    /// <param name="property">The property identity.</param>
    protected void ClearParentTemplateTriggerValue(DependencyProperty property) => ClearLayerValue(ref _parentTemplateTriggerValues, property, ExpressionValuePriority.ParentTemplateTrigger);

    /// <summary>Determines whether an explicit precedence layer supplies the property.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether a layer above default styles and inheritance supplies the value.</returns>
    protected bool HasValueAboveInheritance(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property, "key");
        return TryGetLocalBaseValue(property, out _) || HasLayerValue(_parentTemplateTriggerValues, property) ||
            HasLayerValue(_templateValues, property) || HasLayerValue(_styleTriggerValues, property) ||
            HasLayerValue(_templateTriggerValues, property) || HasLayerValue(_styleValues, property);
    }

    /// <summary>Determines whether reactive storage already tracks the property.</summary>
    /// <param name="property">The dependency property.</param>
    /// <returns>Whether an effective value has been initialized.</returns>
    protected bool HasEffectiveValueStorage(DependencyProperty property) =>
        _frozenValues?.ContainsKey(property) ?? HasStoredValue(property);

    /// <summary>Resolves a default style setter below explicit styles and above inherited values.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The default style value, including an explicit null.</param>
    /// <returns>Whether a default style setter supplies the property.</returns>
    protected virtual bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
    {
        value = null;
        return false;
    }

    /// <summary>Resolves inherited values or the owner's metadata default.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <returns>The fallback value below default styles.</returns>
    protected virtual object? ResolveFallbackValue(DependencyProperty dependencyProperty)
    {
        var value = dependencyProperty.GetMetadata(GetType()).ResolveDefault(this, dependencyProperty);
        StageResolvedValueSource(dependencyProperty, BaseValueSourceInternal.Default);
        return value;
    }

    /// <summary>Performs the on property changed operation.</summary>
    /// <param name = "e">The args value.</param>
    protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
    }

    /// <summary>Begins a scope before committing and publishing an effective property change.</summary>
    /// <param name="args">The pending effective property change.</param>
    /// <returns>The state passed to the matching end hook.</returns>
    protected virtual object? BeginPropertyChange(DependencyPropertyChangedEventArgs args) => null;

    /// <summary>Ends the property change scope after publication, including failed callbacks.</summary>
    /// <param name="state">The state returned by the begin hook.</param>
    protected virtual void EndPropertyChange(object? state)
    {
    }

    /// <summary>Completes a committed property change even when publication fails.</summary>
    /// <param name="args">The committed effective property change.</param>
    /// <param name="state">The state returned by the begin hook.</param>
    protected virtual void EndPropertyChange(DependencyPropertyChangedEventArgs args, object? state) => EndPropertyChange(state);

    /// <summary>Reads the preserved precedence-layer value before animation and coercion.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The current base value.</returns>
    protected object? GetBaseValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return ApplyCurrentValue(property, ResolveValue(property));
    }

    /// <summary>Initializes and reads an effective origin before animation changes its value.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>The coerced effective value.</returns>
    protected object? GetInitializedEffectiveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyMutationAccess();
        InitializeStorage(property);
        return GetValue(property);
    }

    /// <summary>Applies an optional effective-value modifier before coercion.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="baseValue">The preserved precedence-layer value.</param>
    /// <returns>The value to pass to coercion.</returns>
    protected virtual object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) => baseValue;

    /// <summary>Identifies an active value modifier even when its result equals a metadata default.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <returns>Whether a value modifier contributes an actual current-value origin.</returns>
    protected virtual bool HasEffectiveValueModifier(DependencyProperty dependencyProperty) => false;

    /// <summary>Recomputes an effective value without changing its base assignment.</summary>
    /// <param name="property">The property identity.</param>
    protected void InvalidateEffectiveValue(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyMutationAccess();
        InvalidateExpressionValueRequest(property, ExpressionValuePriority.Local, false);
        InvalidateInheritedValueRequest(property);
        using var phase = BeginValuePublication(property);
        phase.ConsumesAnimationCurrent = TryReadAnimationOutput(property, out _);
        RefreshEffectiveValue(property, phase);
    }

    /// <summary>Validates writes separately from potentially free-threaded reads.</summary>
    protected virtual void VerifyMutationAccess() => VerifyPropertyStoreAccess();

    /// <summary>Completes an effective change even when an earlier observer failed.</summary>
    /// <param name="args">The committed property change.</param>
    protected virtual void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
    {
        if (!args.Property.GetMetadata(GetType()).IsInherited)
        {
            return;
        }

        NotifyInheritanceChildren(EventArgs.Empty);
    }

    /// <summary>Plans precommit bookkeeping only when comparison cannot invoke application equality.</summary>
    /// <param name="change">The captured pair of accepted value identities.</param>
    /// <returns>The intrinsic equality result, or null when application comparison must wait for storage.</returns>
    private static bool? GetIntrinsicChangeEquality(DependencyPropertyChangedEventArgs change)
    {
        var previous = change.OldValueIdentity;
        var current = change.NewValue;
        if (ReferenceEquals(previous, current))
        {
            return true;
        }

        if (previous is DeferredPropertyValue)
        {
            return false;
        }

        var type = change.Property.PropertyType;
        if (!type.IsValueType && type != typeof(string))
        {
            return false;
        }

        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal)
            ? Equals(previous, current)
            : null;
    }

    /// <summary>Checks an optional owner at each application callback boundary.</summary>
    /// <param name="expression">The optional expression owner.</param>
    /// <param name="request">The captured request.</param>
    /// <returns>Whether the effective value may publish.</returns>
    private static bool CanPublishExpression(Expression? expression, ulong request) => expression?.IsValuePublicationCurrent(request) != false;

    /// <summary>Checks a requested value before changing any layer.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The requested value.</param>
    private static void ValidateRequestedValue(DependencyProperty property, object? value)
    {
        if (property.ValidateValueCallback is not { } validate || validate(value))
        {
            return;
        }

        // The message of WPF (InvalidPropertyValue) names the value and the property.
        var text = Convert.ToString(value, Globalization.CultureInfo.CurrentCulture);
        throw new ArgumentException(string.Concat("'", text, "' is not a valid value for property '", property.Name, "'."));
    }

    /// <summary>Rejects mutable foreign-thread children before changing any layer.</summary>
    /// <param name="value">The requested value.</param>
    private static void ValidateChildAccess(object? value) => (value as DependencyObject)?.VerifyAccess();

    /// <summary>Adds identities represented by one value layer.</summary>
    /// <param name="identities">The snapshot identity set.</param>
    /// <param name="layer">The value layer.</param>
    private static void AddLayerIdentities(HashSet<DependencyProperty> identities, Dictionary<DependencyProperty, object?>? layer)
    {
        if (layer is null)
        {
            return;
        }

        foreach (var property in layer.Keys)
        {
            _ = identities.Add(property);
        }
    }

    /// <summary>Adds objects retained by one value layer.</summary>
    /// <param name="values">The retained values.</param>
    /// <param name="layer">The value layer.</param>
    private static void AddLayerValues(List<object?> values, Dictionary<DependencyProperty, object?>? layer)
    {
        if (layer is null)
        {
            return;
        }

        values.AddRange(layer.Values);
    }

    /// <summary>Checks assignment membership without creating an absent owned layer.</summary>
    /// <param name="layer">The optional owned layer.</param>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether the existing layer contains the property.</returns>
    private static bool HasLayerValue(Dictionary<DependencyProperty, object?>? layer, DependencyProperty property) =>
        layer?.ContainsKey(property) == true;

    /// <summary>Reads one existing layer without creating empty storage.</summary>
    /// <param name="layer">The optional owned layer.</param>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The stored value, including null.</param>
    /// <returns>Whether the layer contains an assignment.</returns>
    private static bool TryGetLayerValue(Dictionary<DependencyProperty, object?>? layer, DependencyProperty property, out object? value)
    {
        if (layer is not null)
        {
            return layer.TryGetValue(property, out value);
        }

        value = null;
        return false;
    }

    /// <summary>Completes mutable-owner publication for a subproperty change.</summary>
    /// <param name="change">The effective property and value being invalidated.</param>
    /// <param name="isFreezeNotification">Whether a freeze wave already walks the graph.</param>
    private void PublishFreezableSubPropertyChange(DependencyPropertyChangedEventArgs change, bool isFreezeNotification)
    {
        var publicationScope = PreparePropertyPublication(change);
        object? state = null;
        var began = false;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            try
            {
                state = BeginPropertyChange(change);
                began = true;
                if (isFreezeNotification)
                {
                    SuppressGraphNotificationForFreeze();
                }

                change.Property.GetMetadata(GetType()).PropertyChangedCallback?.Invoke(this, change);
                OnPropertyChanged(change);
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (began)
            {
                CompletePropertyPublication(change, state, ref failure);
            }
        }
        finally
        {
            ReleasePublicationScope(change, publicationScope, false, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Combines expression ownership with optional inherited effective-publication authority.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <returns>Whether every applicable publication authority remains current.</returns>
    private bool CanPublishValue(DependencyProperty property, in ValuePublication publication) =>
        CanPublishExpression(publication.Expression, publication.Request) &&
        (publication.Expression is not { UsesRawLocalStorage: true } local || IsLocalExpression(property, local)) &&
        (publication.CurrentValue is null || IsCurrentValueRequest(property, publication.CurrentValue)) &&
        (!publication.GuardParentContext || publication.Context == ReadInheritedValueContext(property)) &&
        CanContinuePublication(property, publication.Phase);

    /// <summary>Checks a pending expression request before initializing or assigning any property layer.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The requested raw value.</param>
    /// <param name="expression">The expression owner.</param>
    /// <param name="request">The captured source request.</param>
    /// <returns>Whether this request still owns its validated raw value.</returns>
    private bool ValidateExpressionValue(DependencyProperty property, object? value, Expression expression, ulong request)
    {
        ArgumentNullException.ThrowIfNull(property);
        property.EnsureWritable();
        VerifyMutationAccess();
        if (!ReferenceEquals(expression.ExpressionTarget, this))
        {
            throw new ArgumentException("The expression belongs to another target.", nameof(expression));
        }

        if (!expression.IsValueRequestCurrent(request) || (expression.UsesRawLocalStorage && !IsLocalExpression(property, expression)))
        {
            return false;
        }

        if (expression.AllowsUnsetBase && ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return true;
        }

        if (value is not null && !property.PropertyType.IsInstanceOfType(value))
        {
            throw new InvalidOperationException(InvalidValueMessage);
        }

        ValidateChildAccess(value);
        if (!expression.IsValueRequestCurrent(request))
        {
            return false;
        }

        ValidateRequestedValue(property, value);
        return expression.IsValueRequestCurrent(request);
    }

    /// <summary>Retains the creating thread's storage authority before allocating a lazy store.</summary>
    private void VerifyPropertyStoreAccess()
    {
        if (ReferenceEquals(_propertyOwner, Thread.CurrentThread))
        {
            return;
        }

        throw new InvalidOperationException("Reactive property access requires the creating thread.");
    }

    /// <summary>Checks effective storage while preserving access validation for the absent-store path.</summary>
    /// <param name="property">The property identity.</param>
    /// <returns>Whether an effective value has been initialized.</returns>
    private bool HasStoredValue(DependencyProperty property)
    {
        var storage = property.Storage;
        if (_properties is { } properties)
        {
            return properties.HasLocalValue(storage);
        }

        VerifyPropertyStoreAccess();
        return false;
    }

    /// <summary>Creates the actual store on its original owner only when a committed value or observer needs it.</summary>
    /// <returns>The exclusively owned mutable store.</returns>
    private ReactivePropertyStore GetPropertyStore()
    {
        VerifyPropertyStoreAccess();
        return _properties ??= new(AcceptPropertyStorage);
    }

    /// <summary>
    /// Stores a layer value unless it would change nothing under a current value. As in WPF, a value given with SetCurrentValue lasts
    /// until its base value changes: evaluating a style or a trigger again to the value it already gave leaves it in place.
    /// </summary>
    /// <param name="layer">The value layer.</param>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    /// <param name="priority">The assigned layer's priority.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent assignment.</param>
    /// <param name="context">The reserved ancestor request.</param>
    /// <param name="styleSource">The certified producer when writing the style layer.</param>
    private void SetLayerValue(
        ref Dictionary<DependencyProperty, object?>? layer,
        DependencyProperty property,
        object? value,
        ExpressionValuePriority priority,
        bool guardParentContext = false,
        InheritedValueContext context = default,
        StyleValueProducer styleSource = default)
    {
        if (!guardParentContext && layer?.TryGetValue(property, out var unchanged) == true && Equals(unchanged, value) && HasCurrentValueRequest(property))
        {
            return;
        }

        SetLayerValueCore(ref layer, property, value, priority, guardParentContext, context, styleSource);
    }

    /// <summary>Validates and assigns one precedence layer.</summary>
    /// <param name="layer">The value layer.</param>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The layer value.</param>
    /// <param name="priority">The assigned layer's priority.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent assignment.</param>
    /// <param name="context">The reserved ancestor request.</param>
    /// <param name="styleSource">The certified producer when writing the style layer.</param>
    private void SetLayerValueCore(
        ref Dictionary<DependencyProperty, object?>? layer,
        DependencyProperty property,
        object? value,
        ExpressionValuePriority priority,
        bool guardParentContext = false,
        InheritedValueContext context = default,
        StyleValueProducer styleSource = default)
    {
        if (!ValidateLayerValue(property, value, guardParentContext, context, out var source))
        {
            return;
        }

        InvalidateExpressionValueRequest(property, priority);
        if (!guardParentContext)
        {
            InvalidateInheritedValueRequest(property);
        }

        InitializeLayerStorage(property, priority, styleSource, guardParentContext, context);
        if (!CanCommitLayerValue(property, guardParentContext, context))
        {
            return;
        }

        var previous = ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
        if (guardParentContext)
        {
            previous = ReadInheritedRefreshPreviousValue(property, previous);
        }

        if (!CanCommitLayerValue(property, guardParentContext, context))
        {
            return;
        }

        var selectedOrigin = ReadCurrentValueOrigin(property);
        var selectedModifier = ReadCurrentValueModifier(property);
        StoreLayerValue(ref layer, property, value, priority, styleSource.RetainsBase ? styleSource.Source : BaseValueSourceInternal.Style);
        RecordInheritedLayerSource(property, priority);
        RetireCurrentValueSource(property, priority, source);
        RebaseCurrentValueSource(property, priority, source);
        var preservesHigher = PreservesSelectedHigherSource(property, priority, selectedOrigin, selectedModifier);
        InvalidateOlderValuePublications(property, priority: priority, preservesHigherExpression: preservesHigher);
        if (!ShouldRefreshLayerValue(property, priority, preservesHigher, selectedModifier))
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        phase.AcceptRawSource(priority, preservesHigher);
        var resolved = ResolveValue(property, phase);
        if (!guardParentContext || context == ReadInheritedValueContext(property))
        {
            UpdateEffectiveValue(property, resolved, previous, new(GuardParentContext: guardParentContext, Context: context, Phase: phase));
        }
        else
        {
            ReconcileUnmaskedInheritedValue(property, context);
        }
    }

    /// <summary>Validates a layer request before initializing or changing its storage.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The candidate layer value.</param>
    /// <param name="guardParentContext">Whether ancestor-layer authority is required.</param>
    /// <param name="context">The captured ancestor request.</param>
    /// <param name="source">The exact current-modifier reservations present before source callbacks.</param>
    /// <returns>Whether the validated raw layer still belongs to the request.</returns>
    private bool ValidateLayerValue(DependencyProperty property, object? value, bool guardParentContext, InheritedValueContext context, out CurrentValueSourceStamp source)
    {
        ArgumentNullException.ThrowIfNull(property);

        // A read-only property is written through its key by its owner alone, but the value still reaches the descendants of the element
        // when the property is inherited: the inherited layer is filled by the framework, not by a caller without the key.
        if (!guardParentContext)
        {
            property.EnsureWritable();
        }

        VerifyMutationAccess();
        source = CaptureCurrentValueSource();
        if (value is not null && !property.PropertyType.IsInstanceOfType(value))
        {
            throw new ArgumentException(InvalidValueMessage, nameof(value));
        }

        ValidateChildAccess(value);
        ValidateRequestedValue(property, value);
        return !guardParentContext || IsInheritedValueSourceCurrent(property, context);
    }

    /// <summary>Preserves raw layer authority independently of an obsolete effective attempt.</summary>
    /// <param name="property">The accepted source identity.</param>
    /// <param name="guardParentContext">Whether ancestor ownership must still match.</param>
    /// <param name="context">The captured ancestor source.</param>
    /// <returns>Whether the raw source may still be recorded.</returns>
    private bool CanCommitLayerValue(DependencyProperty property, bool guardParentContext, InheritedValueContext context) =>
        !IsSealed && (!guardParentContext || IsInheritedValueSourceCurrent(property, context));

    /// <summary>Reconciles a newly recorded ancestor layer after a callback removed its last higher source.</summary>
    /// <param name="property">The inherited identity.</param>
    /// <param name="context">The ancestor request which recorded the layer.</param>
    private void ReconcileUnmaskedInheritedValue(DependencyProperty property, InheritedValueContext context)
    {
        if (IsSealed || !IsInheritedValueSourceCurrent(property, context) || HasValueAboveInheritance(property))
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        var current = ReadInheritedValueContext(property);
        var publication = new ValuePublication(GuardParentContext: true, Context: current, Phase: phase);
        if (TryGetDefaultStyleValue(property, out _) || !CanPublishValue(property, publication) || HasValueAboveInheritance(property))
        {
            return;
        }

        var value = ResolveUnmaskedInheritedSource(property, phase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        UpdateEffectiveValue(property, value, guardParentContext: true, current, phase);
    }

    /// <summary>Removes an assignment from one layer.</summary>
    /// <param name="layer">The value layer.</param>
    /// <param name="property">The property identity.</param>
    /// <param name="priority">The removed layer's priority.</param>
    /// <param name="guardParentContext">Whether this is a parent-dependent removal.</param>
    /// <param name="context">The reserved ancestor request.</param>
    private void ClearLayerValue(
        ref Dictionary<DependencyProperty, object?>? layer,
        DependencyProperty property,
        ExpressionValuePriority priority,
        bool guardParentContext = false,
        InheritedValueContext context = default)
    {
        ArgumentNullException.ThrowIfNull(property);

        // The inherited layer of a read-only property is emptied by the framework the way it is filled.
        if (!guardParentContext)
        {
            property.EnsureWritable();
        }

        VerifyMutationAccess();
        var source = CaptureCurrentValueSource();
        if (guardParentContext && !IsInheritedValueSourceCurrent(property, context))
        {
            return;
        }

        var selectedOrigin = ReadCurrentValueOrigin(property);
        var selectedModifier = ReadCurrentValueModifier(property);
        if (!RemoveStoredLayerValue(layer, property))
        {
            RefreshMissingInheritedLayer(property, guardParentContext, context);
            return;
        }

        RetireCurrentValueSource(property, priority, source);
        var preservesHigher = PreservesSelectedHigherSource(property, priority, selectedOrigin, selectedModifier);
        InvalidateOlderValuePublications(property, priority: priority, preservesHigherExpression: preservesHigher);
        InvalidateExpressionValueRequest(property, priority);
        if (!guardParentContext)
        {
            InvalidateInheritedValueRequest(property);
        }

        if (!ShouldRefreshLayerValue(property, priority, preservesHigher, selectedModifier))
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        phase.AcceptRawSource(priority, preservesHigher);
        var value = ResolveValue(property, phase);
        var publication = new ValuePublication(GuardParentContext: guardParentContext, Context: context, Phase: phase);
        if (!CanPublishValue(property, publication))
        {
            return;
        }

        UpdateEffectiveValue(property, value, guardParentContext: guardParentContext, context: context, phase: phase);
    }

    /// <summary>Balances an entered scope even when a callback supersedes its pending commit.</summary>
    /// <param name="change">The prepared effective change.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <param name="expressionBase">The pending raw expression value.</param>
    /// <param name="template">Whether the pending value occupies the template layer.</param>
    private void PublishEffectiveValue(DependencyPropertyChangedEventArgs change, in ValuePublication publication, object? expressionBase, bool template)
    {
        var publicationScope = PreparePropertyPublication(change);
        var intrinsicEqual = GetIntrinsicChangeEquality(change);
        var progress = new ChangeProgress { IntrinsicEqual = intrinsicEqual };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var committed = false;
        try
        {
            try
            {
                if (CanPublishValue(change.Property, publication))
                {
                    if (intrinsicEqual == false)
                    {
                        progress.State = BeginPropertyChange(change);
                        progress.Began = true;
                    }

                    CommitAndNotifyEffectiveValue(change, publication, expressionBase, template, publicationScope, ref progress, ref committed);
                }
            }
            catch (Exception exception)
            {
                failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (progress.Began)
            {
                CompletePropertyPublication(change, progress.State, ref failure, publication, committed && progress.Changed);
            }
        }
        finally
        {
            ReleasePublicationScope(change, publicationScope, committed, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Releases interested scopes without replacing an earlier original callback failure.</summary>
    /// <param name="change">The attempted transition.</param>
    /// <param name="token">The optional prepared cleanup token.</param>
    /// <param name="committed">Whether this invocation wrote storage.</param>
    /// <param name="failure">The earliest failure.</param>
    private void ReleasePublicationScope(DependencyPropertyChangedEventArgs change, object? token, bool committed, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (token is null)
        {
            return;
        }

        try
        {
            ReleasePropertyPublication(change, token, committed);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Commits without an application callback between the staged base and effective writes.</summary>
    /// <param name="change">The prepared effective change.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <param name="expressionBase">The pending raw expression value.</param>
    /// <param name="template">Whether the pending value occupies the template layer.</param>
    /// <param name="publicationScope">The optional prepared internal scope.</param>
    /// <param name="progress">The equality decision, scope and change record updated when a real change is accepted.</param>
    /// <param name="committed">Whether this publication reached actual effective storage.</param>
    private void CommitAndNotifyEffectiveValue(
        DependencyPropertyChangedEventArgs change,
        in ValuePublication publication,
        object? expressionBase,
        bool template,
        object? publicationScope,
        ref ChangeProgress progress,
        ref bool committed)
    {
        if (!CanPublishValue(change.Property, publication))
        {
            return;
        }

        if (publication.Expression is not null)
        {
            CommitExpressionBase(change.Property, expressionBase, publication.Expression, template, publication.Source, publication.Phase);
        }

        if (publicationScope is not null)
        {
            EnterPropertyCommit(change, publicationScope);
        }

        var changed = CommitEffectiveStorage(change, publication, ref progress, ref committed);
        NotifyCommittedEffectiveValue(change, publication, changed);
    }

    /// <summary>Completes child ownership and scope cleanup while preserving the first failure.</summary>
    /// <param name="change">The committed change.</param>
    /// <param name="state">The change scope.</param>
    /// <param name="failure">The first publication failure.</param>
    /// <param name="publication">The captured expression and inherited authorities.</param>
    /// <param name="committed">Whether actual storage was reached before a callback failed.</param>
    private void CompletePropertyPublication(
        DependencyPropertyChangedEventArgs change,
        object? state,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure,
        in ValuePublication publication = default,
        bool committed = true)
    {
        try
        {
            if (CanPublishValue(change.Property, publication))
            {
                SynchronizeFreezableChild(change.Property, publication);
            }

            if (committed && CanPublishValue(change.Property, publication))
            {
                OnEffectiveValueCommitted(change);
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            try
            {
                EndPropertyChange(change, state);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Commits a still-authoritative raw expression value immediately before its effective write.</summary>
    /// <param name="property">The target identity.</param>
    /// <param name="value">The validated expression value.</param>
    /// <param name="expression">The original owner of this publication.</param>
    /// <param name="template">Whether the expression occupies the template layer.</param>
    /// <param name="source">The authority captured before source initialization and publication.</param>
    /// <param name="phase">The owning effective attempt when raw acceptance is staged with that attempt.</param>
    private void CommitExpressionBase(DependencyProperty property, object? value, Expression expression, bool template, in CurrentValueSourceStamp source, ValuePublicationPhase? phase = null)
    {
        if (IsSealed)
        {
            return;
        }

        VerifyPropertyStoreAccess();
        if (expression.UsesRawLocalStorage && !IsLocalExpression(property, expression))
        {
            return;
        }

        InvalidateInheritedValueRequest(property);
        var selectedOrigin = ReadCurrentValueOrigin(property);
        var selectedModifier = ReadCurrentValueModifier(property);
        if (template)
        {
            StoreTemplateExpressionValue(property, value);
        }
        else if (expression.UsesRawLocalStorage)
        {
            expression.AcceptLocalBase(value);
        }
        else
        {
            (_localValues ??= [])[property] = value;
        }

        var priority = template ? ExpressionValuePriority.Template : ExpressionValuePriority.Local;
        RetireCurrentValueSource(property, priority, source);
        RebaseCurrentValueSource(property, priority, source);
        var preservesHigher = PreservesSelectedHigherSource(property, priority, selectedOrigin, selectedModifier);
        phase?.AcceptRawSource(priority, preservesHigher);
        InvalidateOlderValuePublications(property, phase, priority, preservesHigher);
    }

    /// <summary>Fails closed for an unseen mutable dependency-object metadata default.</summary>
    /// <param name="property">The requested property.</param>
    /// <returns>The thread-safe default.</returns>
    private object? GetFrozenDefault(DependencyProperty property)
    {
        var value = property.GetMetadata(GetType()).DefaultValue;
        if (value is DependencyObject && value is not Freezable { IsFrozen: true })
        {
            throw new NotSupportedException("An unseen mutable dependency-object default cannot be read from a frozen object.");
        }

        return value;
    }

    /// <summary>Applies the owner's effective-value constraint.</summary>
    /// <param name="property">The property identity.</param>
    /// <param name="value">The requested value.</param>
    /// <param name="coerced">Whether metadata supplied a distinct effective value.</param>
    /// <returns>The constrained value.</returns>
    private object? CoerceEffectiveValue(DependencyProperty property, object? value, out bool coerced)
    {
        var coerce = property.GetMetadata(GetType()).CoerceValueCallback;
        coerced = false;
        if (coerce is not null)
        {
            var result = coerce(this, ReadCoercionBase(property, value));
            coerced = !ReferenceEquals(value, result) && !property.Storage.Comparer.Equals(result, value);
            if (coerced)
            {
                value = result;
            }
        }

        if (property.DesignerCoerceValueCallback is not { } designer || ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return value;
        }

        var designed = designer(this, value);
        var designerCoerced = !ReferenceEquals(value, designed) && !property.Storage.Comparer.Equals(designed, value);
        coerced |= designerCoerced;
        return designerCoerced ? designed : value;
    }

    /// <summary>Groups publication authorities without per-object state or transfer allocations.</summary>
    /// <param name="Expression">The optional expression owner.</param>
    /// <param name="Request">The captured expression request.</param>
    /// <param name="GuardParentContext">Whether inherited effective authority is required.</param>
    /// <param name="Context">The captured inherited context.</param>
    /// <param name="CurrentValue">The optional exact current-modifier request.</param>
    /// <param name="Source">The source stamp used only when an expression records its raw base.</param>
    /// <param name="Phase">The optional lexical effective-publication authority.</param>
    private readonly record struct ValuePublication(
        Expression? Expression = null,
        ulong Request = 0,
        bool GuardParentContext = false,
        InheritedValueContext Context = default,
        CurrentValueRequest? CurrentValue = null,
        CurrentValueSourceStamp Source = default,
        ValuePublicationPhase? Phase = null);

    /// <summary>Rechecks owner mutation access when an earlier observable is subscribed.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    /// <param name="owner">The dependency object whose mutable subscription state is guarded.</param>
    /// <param name="source">The underlying owner-thread observable.</param>
    /// <param name="property">The optional replayed identity to materialize at subscription time.</param>
    private sealed class MutationGuardedObservable<T>(DependencyObject owner, IObservable<T> source, DependencyProperty? property = null) : IObservable<T>
    {
        /// <summary>Attaches an observer only while the owner remains mutable and accessible.</summary>
        /// <param name="observer">The observer to attach.</param>
        /// <returns>The underlying subscription.</returns>
        public IDisposable Subscribe(IObserver<T> observer)
        {
            owner.VerifyMutationAccess();
            if (property is not null)
            {
                _ = owner.GetValue(property);
            }

            return source.Subscribe(observer);
        }
    }
}
