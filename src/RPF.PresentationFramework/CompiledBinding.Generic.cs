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

    /// <inheritdoc/>
    internal override bool SuppliesSetterSource => true;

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
    internal override ISetterBindingSource CreateSetterSource() => new SetterSource(this, _sourceFactory(true));

    /// <inheritdoc/>
    internal override bool TryGetSetterTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        mode = Mode;
        trigger = UpdateSourceTrigger;
        return true;
    }

    /// <inheritdoc/>
    internal override void ValidateForTarget(DependencyObject target, DependencyProperty property) => ValidateForObject(target, property);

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

    /// <summary>The source of the value of a setter: the compiled accessors of the binding, applied to the source of one element.</summary>
    /// <param name="binding">The binding.</param>
    /// <param name="source">The compiled accessors.</param>
    private sealed class SetterSource(CompiledBinding<TValue> binding, ICompiledBindingSource<TValue> source) : ISetterBindingSource
    {
        /// <summary>The element whose data context is the source, when the binding names none.</summary>
        private FrameworkElement? _target;

        /// <inheritdoc/>
        public event EventHandler? Changed;

        /// <summary>Gets the culture of the converter.</summary>
        private CultureInfo Culture => binding.ConverterCulture ?? CultureInfo.CurrentCulture;

        /// <inheritdoc/>
        public void Attach(FrameworkElement target)
        {
            source.Changed += OnSourceChanged;
            if (binding.HasExplicitSource)
            {
                source.SetSource(binding.Source);
                return;
            }

            _target = target;
            target.DataContextChanged += OnDataContextChanged;
            source.SetSource(target.DataContext);
        }

        /// <inheritdoc/>
        public object? Read()
        {
            if (!source.TryGetValue(out var value))
            {
                return DependencyProperty.UnsetValue;
            }

            return binding.Converter is { } converter ? converter.Convert(value, typeof(object), binding.ConverterParameter, Culture) : value;
        }

        /// <inheritdoc/>
        public void Write(object? value)
        {
            if (binding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, typeof(TValue), binding.ConverterParameter, Culture);
            }

            if (value is TValue typed)
            {
                _ = source.TrySetValue(typed);
            }
            else if (value is null && default(TValue) is null)
            {
                _ = source.TrySetValue(default!);
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            source.Changed -= OnSourceChanged;
            if (_target is { } target)
            {
                target.DataContextChanged -= OnDataContextChanged;
                _target = null;
            }

            source.Dispose();
        }

        /// <summary>Passes a change of the source on.</summary>
        /// <param name="sender">The compiled accessors.</param>
        /// <param name="e">The event data.</param>
        private void OnSourceChanged(object? sender, EventArgs e) => Changed?.Invoke(this, e);

        /// <summary>Follows the data context of the element.</summary>
        /// <param name="sender">The element.</param>
        /// <param name="e">The change.</param>
        private void OnDataContextChanged(object? sender, DependencyPropertyChangedEventArgs e)
        {
            source.SetSource(e.NewValue);
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
