// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using RPF.Core.CompiledBindings;

namespace RPF.CompiledBindings;

/// <summary>Adapts a typed compiled source to the framework's existing binding lifecycle.</summary>
/// <typeparam name="TValue">The statically known source leaf type.</typeparam>
public sealed class CompiledBinding<TValue> : BindingBase
{
    /// <summary>Creates an independent typed source for each expression.</summary>
    private readonly Func<bool, ICompiledBindingSource<TValue>> _sourceFactory;

    /// <summary>Whether the generated route supplies a setter.</summary>
    private readonly bool _canWrite;

    /// <summary>Initializes a new instance of the <see cref="CompiledBinding{TValue}"/> class.</summary>
    /// <param name="sourceFactory">The expression-owned source factory.</param>
    /// <param name="canWrite">Whether a source setter exists.</param>
    internal CompiledBinding(Func<bool, ICompiledBindingSource<TValue>> sourceFactory, bool canWrite)
    {
        _sourceFactory = sourceFactory;
        _canWrite = canWrite;
    }

    /// <summary>Gets or sets the direction, resolved against target metadata when Default.</summary>
    public BindingMode Mode { get; set; } = BindingMode.Default;

    /// <summary>Gets or sets the update trigger, resolved against target metadata when Default.</summary>
    public UpdateSourceTrigger UpdateSourceTrigger { get; set; } = UpdateSourceTrigger.Default;

    /// <summary>Gets or sets an explicit root, including an explicit null root.</summary>
    public object? Source
    {
        get;
        set
        {
            field = value;
            HasExplicitSource = true;
        }
    }

    /// <summary>Gets or sets the optional value converter.</summary>
    public IValueConverter? Converter { get; set; }

    /// <summary>Gets or sets the converter parameter.</summary>
    public object? ConverterParameter { get; set; }

    /// <summary>Gets or sets the converter culture.</summary>
    public CultureInfo? ConverterCulture { get; set; }

    /// <summary>Gets whether Source was explicitly assigned, including null.</summary>
    internal bool HasExplicitSource { get; private set; }

    /// <summary>Resolves the mode against the actual target's metadata.</summary>
    /// <param name="target">The receiving element.</param>
    /// <param name="property">The receiving property.</param>
    /// <returns>The effective transfer direction.</returns>
    internal BindingMode ResolveMode(DependencyObject target, DependencyProperty property)
    {
        if (Mode != BindingMode.Default)
        {
            return Mode;
        }

        return property.GetMetadata(target.GetType()) is FrameworkPropertyMetadata { BindsTwoWayByDefault: true } ? BindingMode.TwoWay : BindingMode.OneWay;
    }

    /// <inheritdoc/>
    internal override BindingExpressionBase CreateExpression(FrameworkElement target, DependencyProperty property, bool template) =>
        new CompiledBindingExpression<TValue>(target, property, this, template, _sourceFactory(ResolveMode(target, property) != BindingMode.OneTime));

    /// <inheritdoc/>
    internal override BindingExpressionBase CreateNonvisualExpression(DependencyObject target, DependencyProperty property) =>
        new CompiledBindingNonvisualExpression<TValue>(target, property, this, _sourceFactory(ResolveMode(target, property) != BindingMode.OneTime));

    /// <inheritdoc/>
    internal override void ValidateForTarget(FrameworkElement target, DependencyProperty property) => ValidateForObject(target, property);

    /// <summary>Validates the definition before any existing expression is retired.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving property.</param>
    internal void ValidateForObject(DependencyObject target, DependencyProperty property)
    {
        if (!Enum.IsDefined(Mode))
        {
            throw new ArgumentOutOfRangeException(nameof(Mode));
        }

        if (!Enum.IsDefined(UpdateSourceTrigger))
        {
            throw new ArgumentOutOfRangeException(nameof(UpdateSourceTrigger));
        }

        if (_canWrite || ResolveMode(target, property) is not (BindingMode.TwoWay or BindingMode.OneWayToSource))
        {
            return;
        }

        throw new InvalidOperationException("The compiled source route is read-only but the target binding mode requires a setter.");
    }
}
