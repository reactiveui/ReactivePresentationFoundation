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
    internal override DependencyObject? ValueSourceInheritanceParent => GetContentContextParent();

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

        var version = _logicalParentVersion;
        var parent = GetContentContextParent();
        var context = BeginInheritedValueUpdate(property);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (parent is null)
            {
                ClearInheritedValue(property, context);
            }
            else
            {
                var contributes = parent.TryReadInheritedValue(property, out var value);
                if (IsInheritedValueSourceCurrent(property, context) && ReferenceEquals(GetContentContextParent(), parent))
                {
                    if (contributes)
                    {
                        SetInheritedValue(property, value, context);
                    }
                    else
                    {
                        ClearInheritedValue(property, context);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (_logicalParentVersion == version && ReferenceEquals(GetContentContextParent(), parent))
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
        foreach (var property in properties)
        {
            if (!ReferenceEquals(property, DataContextProperty))
            {
                RefreshContentProperty(property, version, parent, ref failure);
            }
        }

        foreach (var property in parentProperties)
        {
            if (!ReferenceEquals(property, DataContextProperty) && Array.IndexOf(properties, property) < 0)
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
            GetContentContextParent() is { } parent && parent.TryReadInheritedValue(dependencyProperty, out var value))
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
        if (e.IsValueChange || e.Property.GetMetadata(GetType()) is not FrameworkPropertyMetadata { Inherits: true })
        {
            return;
        }

        RefreshContentContextChildren(e.Property);
    }

    /// <inheritdoc/>
    /// <param name="args">The actual committed old and new effective values.</param>
    protected override void OnEffectiveValueCommitted(DependencyPropertyChangedEventArgs args)
    {
        base.OnEffectiveValueCommitted(args);
        if (!ReferenceEquals(args.Property, DataContextProperty))
        {
            return;
        }

        _contentContext?.DataContextChanged?.Invoke(this, args);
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
