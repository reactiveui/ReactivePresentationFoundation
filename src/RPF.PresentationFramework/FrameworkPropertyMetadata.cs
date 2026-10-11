// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes framework property defaults, inheritance, layout and binding behavior.</summary>
public class FrameworkPropertyMetadata : UIPropertyMetadata
{
    /// <summary>Identifies flags whose explicit false value can replace inherited metadata.</summary>
    private const FrameworkPropertyMetadataOptions ReplaceableFlags = FrameworkPropertyMetadataOptions.Inherits |
        FrameworkPropertyMetadataOptions.Journal | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior |
        FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender;

    /// <summary>Identifies the framework flags combined with inherited metadata.</summary>
    private const FrameworkPropertyMetadataOptions CombinedFlags = FrameworkPropertyMetadataOptions.AffectsMeasure |
        FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsParentMeasure |
        FrameworkPropertyMetadataOptions.AffectsParentArrange | FrameworkPropertyMetadataOptions.AffectsRender |
        FrameworkPropertyMetadataOptions.NotDataBindable | FrameworkPropertyMetadataOptions.BindsTwoWayByDefault;

    /// <summary>Retains the existing explicit-layout constructor distinction.</summary>
    private const uint ExplicitLayoutFlags = 1U << 12;

    /// <summary>Records the read-only status established when metadata is applied.</summary>
    private const uint ReadOnlyProperty = 1U << 13;

    /// <summary>Distinguishes an explicit source-update trigger from its initial default.</summary>
    private const uint ExplicitUpdateSourceTrigger = 1U << 14;

    /// <summary>Locates the compact source-update trigger value.</summary>
    private const int UpdateSourceTriggerShift = 16;

    /// <summary>Selects the compact source-update trigger value.</summary>
    private const uint UpdateSourceTriggerMask = 3U << UpdateSourceTriggerShift;

    /// <summary>Stores current effective framework flags without individual Boolean fields.</summary>
    private FrameworkPropertyMetadataOptions _flags;

    /// <summary>Stores explicit assignments, application state and the source-update trigger.</summary>
    private uint _settings = (uint)Data.UpdateSourceTrigger.PropertyChanged << UpdateSourceTriggerShift;

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    public FrameworkPropertyMetadata()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default, including null.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue)
#nullable restore annotations
        : base(defaultValue)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : base(propertyChangedCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="flags">The enabled framework behaviors.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue, FrameworkPropertyMetadataOptions flags)
#nullable restore annotations
        : base(defaultValue) => InitializeOptions(flags);

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The effective-value coercion callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
#nullable restore annotations
        : base(propertyChangedCallback) => CoerceValueCallback = coerceValueCallback;

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="flags">The enabled framework behaviors.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue, FrameworkPropertyMetadataOptions flags, PropertyChangedCallback propertyChangedCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback) => InitializeOptions(flags);

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The effective-value coercion callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback, coerceValueCallback)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="flags">The enabled framework behaviors.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The effective-value coercion callback.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(object defaultValue, FrameworkPropertyMetadataOptions flags, PropertyChangedCallback propertyChangedCallback, CoerceValueCallback coerceValueCallback)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback, coerceValueCallback) => InitializeOptions(flags);

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="flags">The enabled framework behaviors.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The effective-value coercion callback.</param>
    /// <param name="isAnimationProhibited">Whether animation is prohibited.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(
        object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback,
        bool isAnimationProhibited)
#nullable restore annotations
        : base(defaultValue, propertyChangedCallback, coerceValueCallback, isAnimationProhibited) => InitializeOptions(flags);

    /// <summary>Initializes a new instance of the <see cref="FrameworkPropertyMetadata"/> class.</summary>
    /// <param name="defaultValue">The property's explicit default.</param>
    /// <param name="flags">The enabled framework behaviors.</param>
    /// <param name="propertyChangedCallback">The effective-value change callback.</param>
    /// <param name="coerceValueCallback">The effective-value coercion callback.</param>
    /// <param name="isAnimationProhibited">Whether animation is prohibited.</param>
    /// <param name="defaultUpdateSourceTrigger">The default source-update trigger.</param>
#nullable disable annotations
    public FrameworkPropertyMetadata(
        object defaultValue,
        FrameworkPropertyMetadataOptions flags,
        PropertyChangedCallback propertyChangedCallback,
        CoerceValueCallback coerceValueCallback,
        bool isAnimationProhibited,
        Data.UpdateSourceTrigger defaultUpdateSourceTrigger)
#nullable restore annotations
        : this(defaultValue, flags, propertyChangedCallback, coerceValueCallback, isAnimationProhibited) => DefaultUpdateSourceTrigger = defaultUpdateSourceTrigger;

    /// <summary>Gets or sets whether changes invalidate desired size.</summary>
    public bool AffectsMeasure
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.AffectsMeasure);
        set => SetFlag(FrameworkPropertyMetadataOptions.AffectsMeasure, value);
    }

    /// <summary>Gets or sets whether changes invalidate arrangement.</summary>
    public bool AffectsArrange
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.AffectsArrange);
        set => SetFlag(FrameworkPropertyMetadataOptions.AffectsArrange, value);
    }

    /// <summary>Gets or sets whether changes invalidate the parent's desired size.</summary>
    public bool AffectsParentMeasure
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.AffectsParentMeasure);
        set => SetFlag(FrameworkPropertyMetadataOptions.AffectsParentMeasure, value);
    }

    /// <summary>Gets or sets whether changes invalidate the parent's arrangement.</summary>
    public bool AffectsParentArrange
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.AffectsParentArrange);
        set => SetFlag(FrameworkPropertyMetadataOptions.AffectsParentArrange, value);
    }

    /// <summary>Gets or sets whether changes invalidate rendering.</summary>
    public bool AffectsRender
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.AffectsRender);
        set => SetFlag(FrameworkPropertyMetadataOptions.AffectsRender, value);
    }

    /// <summary>Gets or sets whether bindings update the source by default.</summary>
    public bool BindsTwoWayByDefault
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.BindsTwoWayByDefault);
        set => SetFlag(FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, value);
    }

    /// <summary>Gets or sets whether effective values pass to descendant elements.</summary>
    public bool Inherits
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.Inherits);
        set => SetFlag(FrameworkPropertyMetadataOptions.Inherits, value);
    }

    /// <summary>Gets whether the applied property is writable and permits data binding.</summary>
    public bool IsDataBindingAllowed => (_settings & ReadOnlyProperty) == 0 && !IsNotDataBindable;

    /// <summary>Gets or sets whether data binding is prohibited for this property.</summary>
    public bool IsNotDataBindable
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.NotDataBindable);
        set => SetFlag(FrameworkPropertyMetadataOptions.NotDataBindable, value);
    }

    /// <summary>Gets or sets whether a navigation journal retains this value.</summary>
    public bool Journal
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.Journal);
        set => SetFlag(FrameworkPropertyMetadataOptions.Journal, value);
    }

    /// <summary>Gets or sets whether inherited values cross an inheritance-behavior boundary.</summary>
    public bool OverridesInheritanceBehavior
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior);
        set => SetFlag(FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior, value);
    }

    /// <summary>Gets or sets whether subproperty changes avoid render invalidation.</summary>
    public bool SubPropertiesDoNotAffectRender
    {
        get => HasFlag(FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender);
        set => SetFlag(FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender, value);
    }

    /// <summary>Gets or sets the default source-update timing, excluding Default.</summary>
    public Data.UpdateSourceTrigger DefaultUpdateSourceTrigger
    {
        get => (Data.UpdateSourceTrigger)((_settings & UpdateSourceTriggerMask) >> UpdateSourceTriggerShift);
        set
        {
            VerifyMutable();
            if (value is < Data.UpdateSourceTrigger.PropertyChanged or > Data.UpdateSourceTrigger.Explicit)
            {
                throw new ArgumentException("A metadata source-update trigger must specify a supported non-default trigger.", nameof(value));
            }

            _settings = (_settings & ~UpdateSourceTriggerMask) | ((uint)value << UpdateSourceTriggerShift) | ExplicitUpdateSourceTrigger;
        }
    }

    /// <summary>Gets whether layout effects were explicitly supplied.</summary>
    internal bool HasExplicitLayoutFlags => (_settings & ExplicitLayoutFlags) != 0;

    /// <inheritdoc/>
    internal override bool IsInherited => Inherits;

    /// <summary>Merges inherited framework behavior while preserving explicit replaceable assignments.</summary>
    /// <param name="baseMetadata">The closest inherited metadata.</param>
    /// <param name="dp">The property receiving this metadata.</param>
#nullable disable annotations
    protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
#nullable restore annotations
    {
        base.Merge(baseMetadata, dp);
        if (baseMetadata is not FrameworkPropertyMetadata frameworkMetadata)
        {
            return;
        }

        _flags |= frameworkMetadata._flags & CombinedFlags;
        var inherited = ReplaceableFlags & ~(FrameworkPropertyMetadataOptions)_settings;
        _flags = (_flags & ~inherited) | (frameworkMetadata._flags & inherited);
        if ((_settings & ExplicitUpdateSourceTrigger) != 0)
        {
            return;
        }

        _settings = (_settings & ~UpdateSourceTriggerMask) | (frameworkMetadata._settings & UpdateSourceTriggerMask);
    }

    /// <summary>Captures the property's read-only status before this metadata becomes immutable.</summary>
    /// <param name="dp">The property receiving this metadata.</param>
    /// <param name="targetType">The override owner, or null for initial registration.</param>
#nullable disable annotations
    protected override void OnApply(DependencyProperty dp, Type targetType)
#nullable restore annotations
    {
        base.OnApply(dp, targetType);
        _settings = dp.ReadOnly ? _settings | ReadOnlyProperty : _settings & ~ReadOnlyProperty;
    }

    /// <summary>Reads a framework flag without boxing its enumeration value.</summary>
    /// <param name="flag">The flag identity.</param>
    /// <returns>Whether the flag is enabled.</returns>
    private bool HasFlag(FrameworkPropertyMetadataOptions flag) => (_flags & flag) != 0;

    /// <summary>Changes a flag and remembers an explicit assignment, including false.</summary>
    /// <param name="flag">The flag identity.</param>
    /// <param name="value">The requested value.</param>
    private void SetFlag(FrameworkPropertyMetadataOptions flag, bool value)
    {
        VerifyMutable();
        _flags = value ? _flags | flag : _flags & ~flag;
        _settings |= (uint)flag;
    }

    /// <summary>Enables supplied options while leaving absent options unspecified for merging.</summary>
    /// <param name="flags">The supplied options.</param>
    private void InitializeOptions(FrameworkPropertyMetadataOptions flags)
    {
        _flags = flags & (CombinedFlags | ReplaceableFlags);
        _settings |= (uint)_flags | ExplicitLayoutFlags;
    }

    /// <summary>Rejects framework flag changes after property registration.</summary>
    private void VerifyMutable()
    {
        if (!IsSealed)
        {
            return;
        }

        throw new InvalidOperationException("The property metadata is already sealed.");
    }
}
