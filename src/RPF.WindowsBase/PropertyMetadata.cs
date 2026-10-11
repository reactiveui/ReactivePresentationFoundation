// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides defaults and callbacks that become immutable when applied to a property.</summary>
public class PropertyMetadata
{
    /// <summary>Stores the public default; a separate flag distinguishes unspecified and explicit null.</summary>
    private object? _defaultValue;

    /// <summary>Identifies an internal per-owner Freezable default.</summary>
    private bool _hasFreezableDefault;

    /// <summary>Distinguishes an explicit default from a value inherited during merge.</summary>
    private bool _isDefaultValueModified;

    /// <summary>Identifies trusted properties that retain a live reference across a frozen timeline snapshot.</summary>
    private bool _retainsLiveReference;

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    public PropertyMetadata()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit default, including null.</param>
#nullable disable annotations
    public PropertyMetadata(object defaultValue)
#nullable restore annotations
        => DefaultValue = defaultValue;

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
#nullable disable annotations
    public PropertyMetadata(PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        => PropertyChangedCallback = propertyChangedCallback;

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit default, including null.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
#nullable disable annotations
    public PropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : this(defaultValue, propertyChangedCallback, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The explicit default, including null.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The coercion callback.</param>
#nullable disable annotations
    public PropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
#nullable restore annotations
    {
        DefaultValue = defaultValue;
        PropertyChangedCallback = propertyChangedCallback;
        CoerceValueCallback = coerceValueCallback;
    }

    /// <summary>Gets or sets the default value, initially null until inherited or explicitly supplied.</summary>
#nullable disable annotations
    public object DefaultValue
#nullable restore annotations
    {
        get => _defaultValue;
        set
        {
            CheckSealed();
            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                throw new ArgumentException("Default value cannot be 'Unset'.");
            }

            _defaultValue = value;
            _hasFreezableDefault = false;
            _isDefaultValueModified = true;
        }
    }

    /// <summary>Gets or sets the effective-value change callbacks.</summary>
#nullable disable annotations
    public PropertyChangedCallback PropertyChangedCallback
#nullable restore annotations
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the callback that constrains an effective value.</summary>
#nullable disable annotations
    public CoerceValueCallback CoerceValueCallback
#nullable restore annotations
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets whether this metadata participates in the internal inherited-value pipeline.</summary>
    internal virtual bool IsInherited => false;

    /// <summary>Gets an optional reader for a read-only property whose value lives outside the property store.</summary>
    internal virtual Func<DependencyObject, (object Value, BaseValueSourceInternal Source)>? ReadOnlyValueGetter => null;

    /// <summary>Gets the immutable prototype only for an actual per-owner factory default.</summary>
    internal Freezable? FactoryDefaultPrototype => _hasFreezableDefault ? (Freezable)_defaultValue! : null;

    /// <summary>Gets whether this metadata has already been applied to a property.</summary>
    internal bool IsMetadataSealed => IsSealed;

    /// <summary>Gets whether a caller explicitly supplied the default value.</summary>
    internal bool IsDefaultValueModified => _isDefaultValueModified;

    /// <summary>Gets whether immutable publication preserves this reference without freezing its target.</summary>
    internal bool RetainsLiveReference => _retainsLiveReference;

    /// <summary>Gets whether this metadata has been applied and made immutable.</summary>
    protected bool IsSealed { get; private set; }

    /// <summary>Creates metadata for framework properties whose contract retains a live target.</summary>
    /// <returns>The unsealed live-reference metadata.</returns>
    internal static PropertyMetadata CreateLiveReference() => new() { _retainsLiveReference = true };

    /// <summary>Creates metadata whose public default remains a frozen prototype.</summary>
    /// <param name="frozenPrototype">The immutable prototype cloned for mutable owners.</param>
    /// <param name="callback">The effective-value callback.</param>
    /// <returns>The unsealed metadata.</returns>
    internal static PropertyMetadata CreateFreezableDefault(Freezable frozenPrototype, PropertyChangedCallback? callback = null)
    {
        ArgumentNullException.ThrowIfNull(frozenPrototype);
        if (!frozenPrototype.IsFrozen)
        {
            throw new ArgumentException("A default prototype must be frozen.", nameof(frozenPrototype));
        }

        return new(frozenPrototype, callback) { _hasFreezableDefault = true };
    }

    /// <summary>Resolves an internal factory without changing the public metadata default.</summary>
    /// <param name="owner">The value owner.</param>
    /// <param name="property">The defaulted property.</param>
    /// <returns>The per-owner value or ordinary metadata default.</returns>
    internal object? ResolveDefault(DependencyObject owner, DependencyProperty property) =>
        _hasFreezableDefault
            ? owner.GetFactoryDefault(property, (Freezable)_defaultValue!)
            : _defaultValue;

    /// <summary>Rejects modifications after application.</summary>
    internal void CheckSealed()
    {
        if (!IsSealed)
        {
            return;
        }

        throw new InvalidOperationException("Cannot change property metadata after it has been associated with a property.");
    }

    /// <summary>Resolves an unspecified default without treating explicit null as unspecified.</summary>
    /// <param name="value">The inherited or generated default.</param>
    internal void SetDefaultIfUnspecified(object? value)
    {
        if (_isDefaultValueModified)
        {
            return;
        }

        CheckSealed();

        _defaultValue = value;
        _isDefaultValueModified = true;
    }

    /// <summary>Copies only an unspecified default from another owner's metadata.</summary>
    /// <param name="source">The registration metadata supplying the shared default.</param>
    internal void SetDefaultFrom(PropertyMetadata source)
    {
        ArgumentNullException.ThrowIfNull(source);
        CheckSealed();
        if (_isDefaultValueModified)
        {
            return;
        }

        _hasFreezableDefault = source._hasFreezableDefault;
        _defaultValue = source.DefaultValue;
        _isDefaultValueModified = true;
    }

    /// <summary>Invokes the derived merge after the proposed metadata occupies its target slot.</summary>
    /// <param name="baseMetadata">The closest inherited metadata.</param>
    /// <param name="property">The property receiving this metadata.</param>
    internal void MergeWith(PropertyMetadata baseMetadata, DependencyProperty property)
    {
        Merge(baseMetadata, property);
    }

    /// <summary>Invokes application and seals metadata after default validation and merge.</summary>
    /// <param name="property">The property receiving this metadata.</param>
    /// <param name="targetType">The override owner, or null for default metadata.</param>
    internal void Apply(DependencyProperty property, Type? targetType)
    {
        OnApply(property, targetType);
        IsSealed = true;
    }

    /// <summary>Merges an unspecified default, inherited change callbacks and an absent coercion callback.</summary>
    /// <param name="baseMetadata">The closest inherited metadata.</param>
    /// <param name="dp">The property receiving this metadata.</param>
#nullable disable annotations
    protected virtual void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(baseMetadata);
        ArgumentNullException.ThrowIfNull(dp);
        CheckSealed();
        if (!_isDefaultValueModified)
        {
            _hasFreezableDefault = baseMetadata._hasFreezableDefault;
            _defaultValue = baseMetadata.DefaultValue;
        }

        PropertyChangedCallback = baseMetadata.PropertyChangedCallback + PropertyChangedCallback;
        CoerceValueCallback ??= baseMetadata.CoerceValueCallback;
        _retainsLiveReference |= baseMetadata._retainsLiveReference;
    }

    /// <summary>Runs before sealing, after an override occupies its metadata slot.</summary>
    /// <param name="dp">The property receiving this metadata.</param>
    /// <param name="targetType">The override owner, or null for default metadata.</param>
#nullable disable annotations
    protected virtual void OnApply(DependencyProperty dp, Type targetType)
#nullable restore annotations
    {
    }
}
