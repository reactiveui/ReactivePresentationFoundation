// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted in part from dotnet/wpf BindingBase.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Xaml;

namespace System.Windows.Data;

/// <summary>Supplies common target-value policies and markup attachment for binding definitions.</summary>
[Markup.MarkupExtensionReturnType(typeof(object))]
[Localizability(LocalizationCategory.None, Modifiability = Modifiability.Unmodifiable, Readability = Readability.Unreadable)]
public abstract partial class BindingBase : Markup.MarkupExtension, IXamlBindingMarkup
{
    /// <summary>Whether this definition has begun creating an expression.</summary>
    private bool _isSealed;

    /// <summary>Whether a fallback value has been explicitly assigned.</summary>
    private bool _hasFallbackValue;

    /// <summary>Whether a null replacement has been explicitly assigned.</summary>
    private bool _hasTargetNullValue;

    /// <summary>Initializes a new instance of the <see cref="BindingBase"/> class.</summary>
    internal BindingBase()
    {
    }

#nullable disable annotations
    /// <summary>Gets or sets the value used when a source or conversion is unavailable.</summary>
    public object FallbackValue
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            _hasFallbackValue = true;
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the replacement for a null source result.</summary>
    public object TargetNullValue
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            _hasTargetNullValue = true;
        }
    } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the composite format used for a string target.</summary>
    [DefaultValue(null)]
    public string StringFormat
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    }

    /// <summary>Gets or sets the name of the binding group this binding explicitly joins.</summary>
    [DefaultValue("")]
    public string BindingGroupName
    {
        get;
        set
        {
            CheckSealed();
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets a value indicating whether the binding reads its source itself when it is the value of a setter.</summary>
    internal virtual bool SuppliesSetterSource => false;

    /// <summary>Attaches this definition to an available dependency-property markup target.</summary>
    /// <param name="serviceProvider">The services supplied by the markup consumer.</param>
    /// <returns>The installed expression, or this definition when attachment must be deferred.</returns>
    public sealed override object ProvideValue(IServiceProvider serviceProvider)
    {
        return serviceProvider?.GetService(typeof(Markup.IProvideValueTarget)) is Markup.IProvideValueTarget target
            && target.TargetProperty is DependencyProperty property && target.TargetObject is DependencyObject owner
            ? BindingOperations.SetBinding(owner, property, this)
            : this;
    }

    /// <inheritdoc/>
    bool IXamlBindingMarkup.IsInstalledExpression(object value, object target, object property) =>
        value is BindingExpressionBase expression && ReferenceEquals(expression.Target, target) && ReferenceEquals(expression.TargetProperty, property);

#nullable restore annotations
    /// <summary>Reports whether a fallback value has been explicitly assigned.</summary>
    /// <returns>Whether the fallback has an explicit value, including null or the unavailable sentinel.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeFallbackValue() => _hasFallbackValue;

    /// <summary>Reports whether a null replacement has been explicitly assigned.</summary>
    /// <returns>Whether the replacement has an explicit value, including null or the unavailable sentinel.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeTargetNullValue() => _hasTargetNullValue;

    /// <summary>Prevents definition changes once expression creation has begun.</summary>
    internal void SealDefinition() => _isSealed = true;

    /// <summary>Rejects changes to a definition already used to create an expression.</summary>
    internal void CheckSealed()
    {
        if (!_isSealed)
        {
            return;
        }

        throw new InvalidOperationException("Binding cannot be changed after it has been used.");
    }

    /// <summary>Applies common target policies after source conversion.</summary>
    /// <param name="value">The resolved or converted source value.</param>
    /// <param name="targetType">The target property's value type.</param>
    /// <param name="culture">The conversion and formatting culture.</param>
    /// <param name="property">The dependency property, or null for a CLR target.</param>
    /// <param name="target">The target supplying applicable dependency-property metadata.</param>
    /// <returns>The final target value, or a sentinel that prevents transfer.</returns>
    internal object? ResolveTargetValue(object? value, Type targetType, Globalization.CultureInfo? culture, DependencyProperty? property, DependencyObject target)
        => ResolveTargetValue(value, targetType, culture, property, target, TargetNullValue);

    /// <summary>Applies target policies using the expression's converted null replacement.</summary>
    /// <param name="value">The transferred value.</param>
    /// <param name="targetType">The target type.</param>
    /// <param name="culture">The formatting culture.</param>
    /// <param name="property">The target dependency property.</param>
    /// <param name="target">The target object.</param>
    /// <param name="effectiveTargetNullValue">The converted null replacement.</param>
    /// <returns>The resulting target value.</returns>
    internal object? ResolveTargetValue(object? value, Type targetType, Globalization.CultureInfo? culture, DependencyProperty? property, DependencyObject target, object? effectiveTargetNullValue)
    {
        if (ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return GetFallbackValue(property, target);
        }

        return value is null && !ReferenceEquals(effectiveTargetNullValue, DependencyProperty.UnsetValue)
            ? effectiveTargetNullValue
            : FormatTargetValue(value, targetType, culture);
    }

    /// <summary>Creates the supported expression for a dependency-property target.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <returns>The expression owning the binding's real source observer.</returns>
    internal abstract BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template);

    /// <summary>Creates the source of the value of a setter, for a binding that reads its source itself.</summary>
    /// <returns>The source; null for a binding that is evaluated through its path.</returns>
    internal virtual ISetterBindingSource? CreateSetterSource() => null;

    /// <summary>Gets how a binding with one source transfers values when it is the value of a setter.</summary>
    /// <param name="mode">The direction of the binding.</param>
    /// <param name="trigger">When the binding writes its source.</param>
    /// <returns>Whether the binding has one source it can write; false for a binding with several sources.</returns>
    internal virtual bool TryGetSetterTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        mode = BindingMode.OneWay;
        trigger = UpdateSourceTrigger.Default;
        return false;
    }

    /// <summary>Creates an optional raw local expression for a nonvisual target.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <returns>A supported expression, or null when this definition uses the ordinary nonvisual admission path.</returns>
    internal virtual BindingExpressionBase? CreateNonvisualExpression(DependencyObject target, DependencyProperty property) => null;

    /// <summary>Validates definition-specific admission before an existing target expression is retired.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving dependency property.</param>
    internal virtual void ValidateForTarget(DependencyObject target, DependencyProperty property)
    {
        SealDefinition();
    }

    /// <summary>Resolves an unavailable value without reading target metadata on ordinary transfers.</summary>
    /// <param name="property">The target dependency property, when present.</param>
    /// <param name="target">The metadata owner.</param>
    /// <returns>The explicit fallback or applicable default.</returns>
    private object? GetFallbackValue(DependencyProperty? property, DependencyObject target)
    {
        if (!ReferenceEquals(FallbackValue, DependencyProperty.UnsetValue))
        {
            return FallbackValue;
        }

        return property is { } dependencyProperty ? dependencyProperty.GetMetadata(target.GetType()).DefaultValue : DependencyProperty.UnsetValue;
    }

    /// <summary>Formats successful values only for a string target.</summary>
    /// <param name="value">The value after null and fallback policies.</param>
    /// <param name="targetType">The target property's type.</param>
    /// <param name="culture">The explicit converter culture, when supplied.</param>
    /// <returns>The formatted value, or the original value when no format applies.</returns>
    private object? FormatTargetValue(object? value, Type targetType, Globalization.CultureInfo? culture)
    {
        if (StringFormat is not { } format || targetType != typeof(string) || ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        var composite = format.Contains('{') ? format : $"{{0:{format}}}";
        return string.Format(culture ?? Globalization.CultureInfo.CurrentCulture, composite, value);
    }
}
