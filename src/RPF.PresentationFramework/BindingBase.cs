// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Supplies common target-value policies and markup attachment for binding definitions.</summary>
public abstract class BindingBase : Markup.MarkupExtension
{
    /// <summary>Initializes a new instance of the <see cref="BindingBase"/> class.</summary>
    internal BindingBase()
    {
    }

    /// <summary>Gets or sets the value used when a source or conversion is unavailable.</summary>
    public object? FallbackValue { get; set; } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the replacement for a null source result.</summary>
    public object? TargetNullValue { get; set; } = DependencyProperty.UnsetValue;

    /// <summary>Gets or sets the composite format used for a string target.</summary>
    public string? StringFormat { get; set; }

    /// <summary>Gets or sets the name of the binding group this binding explicitly joins.</summary>
    public string BindingGroupName { get; set; } = string.Empty;

    /// <summary>Attaches this definition to an available dependency-property markup target.</summary>
    /// <param name="serviceProvider">The services supplied by the markup consumer.</param>
    /// <returns>The installed expression, or this definition when attachment must be deferred.</returns>
    public sealed override object ProvideValue(IServiceProvider? serviceProvider)
    {
        return serviceProvider?.GetService(typeof(Markup.IProvideValueTarget)) is Markup.IProvideValueTarget target
            && target.TargetProperty is DependencyProperty property && target.TargetObject is DependencyObject owner
            ? BindingOperations.SetBinding(owner, property, this)
            : this;
    }

    /// <summary>Reports whether a non-default fallback participates in serialization.</summary>
    /// <returns>Whether the effective fallback differs from the unavailable sentinel.</returns>
    public bool ShouldSerializeFallbackValue() => !ReferenceEquals(FallbackValue, DependencyProperty.UnsetValue);

    /// <summary>Reports whether a null replacement participates in serialization.</summary>
    /// <returns>Whether the effective replacement differs from the unavailable sentinel.</returns>
    public bool ShouldSerializeTargetNullValue() => !ReferenceEquals(TargetNullValue, DependencyProperty.UnsetValue);

    /// <summary>Applies common target policies after source conversion.</summary>
    /// <param name="value">The resolved or converted source value.</param>
    /// <param name="targetType">The target property's value type.</param>
    /// <param name="culture">The conversion and formatting culture.</param>
    /// <param name="property">The dependency property, or null for a CLR target.</param>
    /// <param name="target">The target supplying applicable dependency-property metadata.</param>
    /// <returns>The final target value, or a sentinel that prevents transfer.</returns>
    internal object? ResolveTargetValue(object? value, Type targetType, Globalization.CultureInfo? culture, DependencyProperty? property, DependencyObject target)
    {
        if (ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return GetFallbackValue(property, target);
        }

        if (value is null && !ReferenceEquals(TargetNullValue, DependencyProperty.UnsetValue))
        {
            value = TargetNullValue;
        }

        return FormatTargetValue(value, targetType, culture);
    }

    /// <summary>Creates the supported expression for a dependency-property target.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <returns>The expression owning the binding's real source observer.</returns>
    internal abstract BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template);

    /// <summary>Creates an optional raw local expression for a nonvisual target.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <returns>A supported expression, or null when this definition uses the ordinary nonvisual admission path.</returns>
    internal virtual BindingExpressionBase? CreateNonvisualExpression(DependencyObject target, DependencyProperty property) => null;

    /// <summary>Validates definition-specific admission before an existing target expression is retired.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving dependency property.</param>
    internal virtual void ValidateForTarget(FrameworkElement target, DependencyProperty property)
    {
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
