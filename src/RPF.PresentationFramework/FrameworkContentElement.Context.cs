// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides inherited values for actual nonvisual framework ownership.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Occurs when the effective data context changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler DataContextChanged
#nullable restore annotations
    {
        add
        {
            VerifyAccess();
            if (value is null)
            {
                return;
            }

            InitializeInheritedObservationStorage(DataContextProperty);
            (_contentContext ??= new()).DataContextChanged += value;
        }

        remove
        {
            VerifyAccess();
            if (_contentContext is not { } state)
            {
                return;
            }

            state.DataContextChanged -= value;
        }
    }

    /// <summary>Occurs after an inherited value is committed for detached framework mentees.</summary>
    internal event EventHandler<DependencyPropertyChangedEventArgs>? InheritedMentorValueChanged
    {
        add => (_contentContext ??= new()).MentorValueChanged += value;
        remove
        {
            if (_contentContext is not { } state)
            {
                return;
            }

            state.MentorValueChanged -= value;
        }
    }

    /// <summary>Gets or sets the effective inherited data context.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Localizability(LocalizationCategory.NeverLocalize)]
#nullable disable annotations
    public object DataContext
#nullable restore annotations
    {
        get => GetValue(DataContextProperty);
        set => SetValue(DataContextProperty, value);
    }

    /// <inheritdoc/>
    internal override bool HasFrameworkInheritanceParent => GetContentContextParent() is not null;

    /// <inheritdoc/>
    internal override bool PreservesInheritedModifiers => true;

    /// <inheritdoc/>
    internal override DependencyObject? ValueSourceInheritanceParent => GetContentContextParent();

    /// <inheritdoc/>
    internal override bool UsesCachedDetachedBoundaryInheritance => true;

    /// <inheritdoc/>
    internal override InheritanceBoundaryFlags CaptureInheritanceBoundary(DependencyObject parent) => InheritanceBoundary.Capture(this, parent);

    /// <inheritdoc/>
    internal override bool AllowsCapturedInheritanceBoundary(DependencyProperty property, Type parentType, InheritanceBoundaryFlags boundary) =>
        InheritanceBoundary.Allows(this, parentType, property, boundary);

    /// <inheritdoc/>
    internal override bool ShouldProvideInheritanceContext(DependencyObject target, DependencyProperty? property) => target is not FrameworkElement and not FrameworkContentElement;

    /// <summary>Finds the actual logical source, including existing document fallback contexts.</summary>
    /// <returns>The effective framework context owner.</returns>
    internal virtual DependencyObject? GetContentContextParent() => Parent;

    /// <summary>Captures known inherited identities before invoking caller callbacks.</summary>
    /// <returns>The immutable tracked property snapshot.</returns>
    internal DependencyProperty[] GetInheritedPropertySnapshot() => _contentContext?.GetInheritedPropertySnapshot() ?? [];

    /// <summary>Refreshes one identity and still-current document descendants after a source change.</summary>
    /// <param name="property">The inherited property identity.</param>
    internal virtual void RefreshInheritedProperty(DependencyProperty property)
    {
        if (property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        SynchronizeInheritedParentRoute();
        if (!CanRefreshInheritedProperty(property))
        {
            return;
        }

        using var propagation = BeginInheritedPropagationScope();
        var version = _logicalParentVersion;
        var parent = GetContentContextParent();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RefreshContentInheritedValue(property);
        }
        catch (Exception exception)
        {
            propagation.StopUnacceptedValues();
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (propagation.CanPropagate(property) && _logicalParentVersion == version && ReferenceEquals(GetContentContextParent(), parent))
        {
            try
            {
                RefreshContentContextChildren(property);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Admits actual ancestry below explicit and theme sources through the inherited request fence.</summary>
    /// <param name="property">The inherited identity.</param>
    internal void RefreshContentInheritedValue(DependencyProperty property)
    {
        if (PreservesUnnotifiedInheritedBoundaryValue(property))
        {
            return;
        }

        SynchronizeInheritedParentRoute();
        if (HasRetainedBoundaryValue(property))
        {
            return;
        }

        var context = BeginInheritedValueUpdate(property);
        var parent = GetContentContextParent();
        if (parent is null)
        {
            ClearInheritedValue(property, context);
            return;
        }

        object? value = null;
        var contributes = CanInheritFromParent(property, parent) && TryReadContentValue(parent, property, out value);
        if (!IsInheritedValueSourceCurrent(property, context) || !ReferenceEquals(parent, GetContentContextParent()))
        {
            return;
        }

        if (contributes)
        {
            SetInheritedValue(property, value, context);
        }
        else
        {
            ClearInheritedValue(property, context);
        }
    }

    /// <summary>Refreshes existing recursive document membership without inventing base membership.</summary>
    /// <param name="property">The inherited identity.</param>
    internal virtual void RefreshContentContextChildren(DependencyProperty property)
    {
    }

    /// <summary>Refreshes resources only for content types with an existing presentation model.</summary>
    internal virtual void RefreshContentResources()
    {
    }

    /// <summary>Refreshes immutable identity sets across a single current parent transition.</summary>
    internal void RefreshContentContext()
    {
        using var inheritedRoute = BeginInheritedParentContextRefresh();
        VerifyAccess();
        var version = _logicalParentVersion;
        var parent = GetContentContextParent();
        var properties = GetInheritedPropertySnapshot();
        var parentProperties = parent switch
        {
            FrameworkElement element => element.GetInheritedPropertySnapshot(),
            FrameworkContentElement content => content.GetInheritedPropertySnapshot(),
            _ => [],
        };
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RefreshContentProperty(DataContextProperty, version, parent, ref failure);
        RefreshContentProperty(LanguageProperty, version, parent, ref failure);
        foreach (var property in properties)
        {
            if (!ReferenceEquals(property, DataContextProperty) && !ReferenceEquals(property, LanguageProperty))
            {
                RefreshContentProperty(property, version, parent, ref failure);
            }
        }

        foreach (var property in parentProperties)
        {
            if (!ReferenceEquals(property, DataContextProperty) && !ReferenceEquals(property, LanguageProperty) && Array.IndexOf(properties, property) < 0)
            {
                RefreshContentProperty(property, version, parent, ref failure);
            }
        }

        failure?.Throw();
    }

    /// <summary>Invalidates captured contexts when an existing nonlogical document source changes.</summary>
    /// <returns>The new source revision before callbacks begin.</returns>
    internal ulong AdvanceContentContextVersion()
    {
        VerifyAccess();
        _logicalParentVersion = unchecked(_logicalParentVersion + 1);
        return _logicalParentVersion;
    }

    /// <summary>Reads the effective value of a property without selecting the style of the element, which the conditions of its triggers read while it is selected.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The effective value.</returns>
    internal object? ReadEffectiveValue(DependencyProperty property) => base.GetValueCore(property);

    /// <inheritdoc/>
    /// <param name="dp">The property identity.</param>
    /// <returns>The effective value on the current ownership route.</returns>
#nullable disable annotations
    protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(dp);
        VerifyAccess();
        RefreshContentStyle();
        if (!ReferenceEquals(dp, DataContextProperty) && dp.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
        {
            TrackContentProperty(dp);
        }

        if (GetLocalExpression(dp) is ResourceReferenceExpression { IsRefreshingResource: false } expression)
        {
            _ = expression.RefreshResource();
        }

        return base.GetValueCore(dp);
    }

    /// <inheritdoc/>
    /// <param name="dependencyProperty">The inherited property identity.</param>
    /// <returns>The actual ancestor value or metadata default.</returns>
    protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
    {
        if (dependencyProperty.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true } &&
            TryReadFrameworkInheritedFallback(dependencyProperty, out var value))
        {
            StageResolvedValueSource(dependencyProperty, BaseValueSourceInternal.Inherited);
            return value;
        }

        return base.ResolveFallbackValue(dependencyProperty);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (ReferenceEquals(e.Property, StyleProperty) && e.IsValueChange)
        {
            PublishContentStyleChange((Style?)e.OldValue, (Style?)e.NewValue);
        }

        PublishContentInheritedChange(e);
        RefreshThemeStyleAfterKeyChange(e);
    }

    /// <summary>Reads an inherited value including the editor default for an implicit document.</summary>
    /// <param name="parent">The current content parent.</param>
    /// <param name="property">The inherited property.</param>
    /// <param name="value">The value supplied by the parent.</param>
    /// <returns>Whether the parent supplies a value.</returns>
    private bool TryReadContentValue(DependencyObject parent, DependencyProperty property, out object? value)
    {
        if (parent is RichTextBox { UsesImplicitDocument: true } editor &&
            ReferenceEquals(property, Documents.TextElement.FontSizeProperty) && ReferenceEquals(editor.Document, this))
        {
            value = editor.GetValue(property);
            return true;
        }

        return parent.TryReadInheritedValue(property, out value);
    }

    /// <summary>Lets an initialized element find its theme style again after the default style key or the override of the default style changed, which the theme style is a factor of in WPF.</summary>
    /// <param name="e">The committed property change.</param>
    private void RefreshThemeStyleAfterKeyChange(DependencyPropertyChangedEventArgs e)
    {
        if (!e.IsValueChange || !_initialization.IsInitialized || (!ReferenceEquals(e.Property, OverridesDefaultStyleProperty) && !ReferenceEquals(e.Property, DefaultStyleKeyProperty)))
        {
            return;
        }

        _contentThemeApplied = false;
        RefreshContentStyle();
    }

    /// <summary>Propagates an inherited content value change.</summary>
    /// <param name="e">The committed property change.</param>
    private void PublishContentInheritedChange(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        if (ReferenceEquals(e.Property, DataContextProperty) && e.IsValueChange)
        {
            _contentContext?.DataContextChanged?.Invoke(this, e);
        }

        if (!e.IsValueChange && !HasInheritedPropagationScope())
        {
            RefreshContentContextChildren(e.Property);
        }

        _contentContext?.MentorValueChanged?.Invoke(this, e);
    }

    /// <summary>Reads the stored style without entering content resource refresh.</summary>
    /// <returns>The currently stored effective style value.</returns>
    private object? ReadExplicitContentStyle() => base.GetValueCore(StyleProperty);

    /// <summary>Reads Style metadata fallback without reusing an obsolete implicit layer.</summary>
    /// <returns>The default Style value.</returns>
    private object? ReadContentStyleFallback() => base.ResolveFallbackValue(StyleProperty);

    /// <summary>Tracks an identity without changing an active inherited request's authority.</summary>
    /// <param name="property">The inherited property identity.</param>
    private void TrackContentProperty(DependencyProperty property) =>
        _ = ((_contentContext ??= new()).InheritedRequests ??= []).TryAdd(property, default);

    /// <summary>Preserves independent refresh progress and stops an obsolete ownership phase.</summary>
    /// <param name="property">The captured inherited identity.</param>
    /// <param name="version">The captured actual parent revision.</param>
    /// <param name="parent">The captured value source.</param>
    /// <param name="failure">The first original callback failure.</param>
    private void RefreshContentProperty(DependencyProperty property, ulong version, DependencyObject? parent, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_logicalParentVersion != version || !ReferenceEquals(GetContentContextParent(), parent))
        {
            return;
        }

        try
        {
            RefreshInheritedProperty(property);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
