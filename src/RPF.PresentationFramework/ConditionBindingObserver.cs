// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Owns untargeted condition bindings without creating a synthetic element or property.</summary>
internal sealed class ConditionBindingObserver : IDisposable
{
    /// <summary>Bounds converter callbacks that continually invalidate their own sources.</summary>
    private const int TransferPassLimit = 32;

    /// <summary>Retains the actual element providing binding source context.</summary>
    private readonly FrameworkElement _target;

    /// <summary>Retains the supported condition definition.</summary>
    private readonly Data.BindingBase _binding;

    /// <summary>Retains the property the binding sets, when it is the value of a setter.</summary>
    private readonly DependencyProperty? _property;

    /// <summary>Notifies the owning evaluator after a live source change.</summary>
    private readonly Action _changed;

    /// <summary>Owns every admitted leaf before any aggregate conversion can run.</summary>
    private readonly List<Leaf> _leaves = [];

    /// <summary>Owns the canonical untargeted priority expression before observation begins.</summary>
    private Data.PriorityBindingExpression? _priority;

    /// <summary>The source of a binding that reads its source itself, such as a compiled binding.</summary>
    private Data.ISetterBindingSource? _custom;

    /// <summary>Tracks whether all leaf observers have been retained.</summary>
    private bool _initialized;

    /// <summary>Rejects notifications after ownership retirement.</summary>
    private bool _disposed;

    /// <summary>Prevents nested converters from publishing an obsolete aggregate.</summary>
    private bool _reading;

    /// <summary>Tracks source changes occurring inside application converters.</summary>
    private ulong _revision;

    /// <summary>Identifies the last settled single-binding transfer, including retained DoNothing.</summary>
    private ulong? _singleTransferRevision;

    /// <summary>Retains the last transferred value when a converter returns DoNothing.</summary>
    private object? _value;

    /// <summary>Initializes a new instance of the <see cref="ConditionBindingObserver"/> class.</summary>
    /// <param name="target">The actual styled or templated element.</param>
    /// <param name="binding">The condition binding.</param>
    /// <param name="changed">The owner callback.</param>
    /// <param name="property">The property the binding sets when it is the value of a setter; null for a condition.</param>
    internal ConditionBindingObserver(FrameworkElement target, Data.BindingBase binding, Action changed, DependencyProperty? property = null)
    {
        _target = target;
        _binding = binding;
        _property = property;
        _changed = changed;
        _value = ReferenceEquals(binding.FallbackValue, DependencyProperty.UnsetValue) ? null : binding.FallbackValue;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        var custom = _custom;
        _custom = null;
        custom?.Dispose();
        var priority = _priority;
        _priority = null;
        var leaves = _leaves.ToArray();
        _leaves.Clear();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            priority?.Dispose();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        foreach (var leaf in leaves)
        {
            try
            {
                leaf.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Rejects unsupported aggregate definitions before existing condition ownership changes.</summary>
    /// <param name="binding">The requested definition.</param>
    internal static void ValidateDefinition(Data.BindingBase binding)
    {
        if (binding is Data.Binding or Data.PriorityBinding || binding.SuppliesSetterSource)
        {
            return;
        }

        if (binding is not Data.MultiBinding multi)
        {
            throw new NotSupportedException("The condition BindingBase type is not supported.");
        }

        if (multi.Converter is null && string.IsNullOrEmpty(multi.StringFormat))
        {
            throw new InvalidOperationException("A condition MultiBinding requires a Converter or StringFormat.");
        }

        if (!string.IsNullOrEmpty(multi.BindingGroupName))
        {
            throw new NotSupportedException("MultiBinding source transactions are not yet supported by BindingGroup.");
        }

        ValidateChildren(multi);
    }

    /// <summary>
    /// Reads the value the binding has for a property of the target: the value itself, or the value converted as a binding converts
    /// by default, or else the default value of the property.
    /// </summary>
    /// <param name="property">The property the value is for.</param>
    /// <returns>A value the property accepts.</returns>
    internal object? ReadValueFor(DependencyProperty property)
    {
        var value = ReadValue();
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return property.GetMetadata(_target).DefaultValue;
        }

        if (property.IsValidValue(value))
        {
            return value;
        }

        var culture = (_binding as Data.Binding)?.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        var converted = Data.DefaultValueConverter.Convert(value, property.PropertyType, culture);
        return !ReferenceEquals(converted, DependencyProperty.UnsetValue) && property.IsValidValue(converted) ? converted : property.GetMetadata(_target).DefaultValue;
    }

    /// <summary>
    /// Writes a value of the target to the source of the binding: to the one source of a binding, through its converter when it has one; to
    /// the sources of a MultiBinding, through the converter of the MultiBinding that splits the value; to the source of the child of a
    /// PriorityBinding that supplies the value. A binding that is not observed is left alone.
    /// </summary>
    /// <param name="property">The property of the target the value is of.</param>
    /// <param name="value">The value of the target.</param>
    internal void WriteValue(DependencyProperty property, object? value)
    {
        if (_disposed || !_initialized)
        {
            return;
        }

        if (_custom is { } custom)
        {
            custom.Write(value);
            return;
        }

        if (_binding is Data.MultiBinding multi)
        {
            WriteAggregate(multi, property, value);
            return;
        }

        if (_priority is { } priority)
        {
            priority.WriteSourceValue(value);
            return;
        }

        if (_leaves is not [var leaf])
        {
            return;
        }

        leaf.WriteValue(value);
    }

    /// <summary>Gets how the binding transfers values from its target to its source, once it has been read.</summary>
    /// <param name="mode">The direction of the binding.</param>
    /// <param name="trigger">When the binding writes its source.</param>
    /// <returns>Whether the binding can write its source.</returns>
    internal bool TryGetWriteTransfer(out Data.BindingMode mode, out Data.UpdateSourceTrigger trigger) =>
        _priority is { } priority ? priority.TryGetWriteTransfer(out mode, out trigger) : _binding.TryGetSetterTransfer(out mode, out trigger);

    /// <summary>Starts observations after the evaluator has retained this owner.</summary>
    internal void Initialize()
    {
        if (_binding.CreateSetterSource() is { } custom)
        {
            _custom = custom;
            custom.Changed += CustomSourceChanged;
            custom.Attach(_target);
            _initialized = true;
            return;
        }

        ValidateDefinition(_binding);
        if (_binding is Data.MultiBinding multi)
        {
            AddLeaves(multi);
        }
        else if (GetPriority() is { } priority)
        {
            _priority = new(_target, priority, SourceChanged, _property);
            _priority.RefreshExpression();
        }
        else
        {
            AddLeaf((Data.Binding)_binding);
        }

        _initialized = true;
    }

    /// <summary>Reads a current object transfer while retaining settled values during callbacks.</summary>
    /// <returns>The converted condition value.</returns>
    internal object? ReadValue()
    {
        if (_disposed || _reading)
        {
            return _value;
        }

        if (_custom is { } custom)
        {
            var read = custom.Read();
            _value = ReferenceEquals(read, DependencyProperty.UnsetValue) ? _binding.FallbackValue : read;
            return _value;
        }

        _reading = true;
        try
        {
            if (_priority is { } priority)
            {
                _value = priority.CurrentValue;
                return _value;
            }

            return _binding is Data.Binding single ? ReadSingle(single) : ReadAggregate((Data.MultiBinding)_binding);
        }
        finally
        {
            _reading = false;
        }
    }

    /// <summary>Tells whether the write path of a binding is a real binding expression, because the binding validates what it writes.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>Whether the binding has validation rules or validates the source.</returns>
    private static bool ValidatesWrites(Data.Binding binding) =>
        binding.ValidationRules.Count > 0 || binding.ValidatesOnExceptions || binding.ValidatesOnDataErrors || binding.ValidatesOnNotifyDataErrors ||
        binding.UpdateSourceExceptionFilter is not null;

    /// <summary>Checks that every aggregate child is an observable leaf.</summary>
    /// <param name="multi">The parent definition.</param>
    private static void ValidateChildren(Data.MultiBinding multi)
    {
        foreach (var definition in multi.Bindings)
        {
            if (definition is not Data.Binding binding)
            {
                throw new NotSupportedException("Condition MultiBinding accepts only Binding children.");
            }

            if (binding.UpdateSourceTrigger is Data.UpdateSourceTrigger.LostFocus or Data.UpdateSourceTrigger.Explicit)
            {
                throw new InvalidOperationException("A MultiBinding child UpdateSourceTrigger must be Default or PropertyChanged.");
            }
        }
    }

    /// <summary>Recognizes CLR, database and SQL null values under the canonical binding contract.</summary>
    /// <param name="value">The value transferred by a source or converter.</param>
    /// <returns>Whether the value represents null.</returns>
    private static bool IsNullValue(object? value) => value is null || Convert.IsDBNull(value) || value is global::System.Data.SqlTypes.INullable { IsNull: true };

    /// <summary>Applies aggregate fallback and null policies after successful object conversion.</summary>
    /// <param name="multi">The parent definition.</param>
    /// <param name="value">The converted aggregate.</param>
    /// <returns>The transferred object value.</returns>
    private static object? ResolveAggregateValue(Data.MultiBinding multi, object? value)
    {
        if (ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            return ReferenceEquals(multi.FallbackValue, DependencyProperty.UnsetValue) ? null : multi.FallbackValue;
        }

        return IsNullValue(value) && !ReferenceEquals(multi.TargetNullValue, DependencyProperty.UnsetValue) ? multi.TargetNullValue : value;
    }

    /// <summary>Applies single-binding null conversion before sentinel and fallback handling.</summary>
    /// <param name="single">The condition definition.</param>
    /// <param name="value">The source or converted value.</param>
    /// <returns>The transferred object value.</returns>
    private static object? ResolveSingleValue(Data.Binding single, object? value)
    {
        if (!ReferenceEquals(value, DependencyProperty.UnsetValue))
        {
            if (!ReferenceEquals(single.TargetNullValue, DependencyProperty.UnsetValue) && IsNullValue(value))
            {
                return single.TargetNullValue;
            }

            if (ReferenceEquals(value, DBNull.Value) && single.Converter is null)
            {
                value = DependencyProperty.UnsetValue;
            }
        }

        return value;
    }

    /// <summary>Gets the definition whose real binding expression supplies the value, or null when the leaves of this observer do.</summary>
    /// <returns>The PriorityBinding of the setter, or one holding the single Binding of the setter when it validates what it writes.</returns>
    private Data.PriorityBinding? GetPriority()
    {
        if (_binding is Data.PriorityBinding priority)
        {
            return priority;
        }

        if (_property is null || _binding is not Data.Binding single || !ValidatesWrites(single))
        {
            return null;
        }

        // A single binding with rules is evaluated by the real expression of a priority binding that has it as its only child, so that
        // validation, conversion and the source setter are those of a local binding.
        var wrapper = new Data.PriorityBinding();
        wrapper.Bindings.Add(single);
        return wrapper;
    }

    /// <summary>Retains the leaf of every child of a MultiBinding.</summary>
    /// <param name="multi">The definition.</param>
    private void AddLeaves(Data.MultiBinding multi)
    {
        var definitions = new Data.Binding[multi.Bindings.Count];
        for (var index = 0; index < definitions.Length; index++)
        {
            definitions[index] = (Data.Binding)multi.Bindings[index];
        }

        foreach (var definition in definitions)
        {
            if (_disposed)
            {
                return;
            }

            AddLeaf(definition);
        }
    }

    /// <summary>Retains one context-aware leaf before source observation can invoke application code.</summary>
    /// <param name="binding">The child definition.</param>
    private void AddLeaf(Data.Binding binding)
    {
        var leaf = new Leaf(binding);
        _leaves.Add(leaf);
        leaf.Initialize(_target, SourceChanged);
    }

    /// <summary>Evaluates a single binding using the untargeted object contract.</summary>
    /// <param name="single">The condition definition.</param>
    /// <returns>The retained current condition value.</returns>
    private object? ReadSingle(Data.Binding single)
    {
        if (_singleTransferRevision == _revision)
        {
            return _value;
        }

        for (var pass = 0; pass < TransferPassLimit && !_disposed; pass++)
        {
            var revision = _revision;
            var value = _leaves[0].RawValue;
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue) && single.Converter is { } converter)
            {
                value = converter.Convert(value, typeof(object), single.ConverterParameter, single.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
            }

            if (TryTransferSingle(single, value, revision))
            {
                return _value;
            }
        }

        return _disposed ? _value : throw new InvalidOperationException("Condition Binding source changes did not settle within the supported transfer limit.");
    }

    /// <summary>Publishes a single transfer only while its source revision remains current.</summary>
    /// <param name="single">The condition definition.</param>
    /// <param name="value">The source or converted value.</param>
    /// <param name="revision">The revision before application conversion.</param>
    /// <returns>Whether this pass settled without invalidation.</returns>
    private bool TryTransferSingle(Data.Binding single, object? value, ulong revision)
    {
        if (_disposed || revision != _revision)
        {
            return false;
        }

        var resolved = ResolveSingleValue(single, value);
        if (_disposed || revision != _revision)
        {
            return false;
        }

        _singleTransferRevision = revision;
        if (ReferenceEquals(resolved, Data.Binding.DoNothing))
        {
            return true;
        }

        if (ReferenceEquals(resolved, DependencyProperty.UnsetValue))
        {
            resolved = ReferenceEquals(single.FallbackValue, DependencyProperty.UnsetValue) ? null : single.FallbackValue;
        }

        _value = resolved;
        return true;
    }

    /// <summary>Evaluates an untargeted aggregate using the object target contract.</summary>
    /// <param name="multi">The parent definition.</param>
    /// <returns>The retained current aggregate.</returns>
    private object? ReadAggregate(Data.MultiBinding multi)
    {
        for (var pass = 0; pass < TransferPassLimit && !_disposed; pass++)
        {
            var revision = _revision;
            var values = ReadChildren(multi);
            if (_disposed || revision != _revision)
            {
                continue;
            }

            if (TryTransferAggregate(multi, values, revision))
            {
                return _value;
            }
        }

        return _disposed ? _value : throw new InvalidOperationException("Condition MultiBinding source changes did not settle within the supported transfer limit.");
    }

    /// <summary>Publishes an aggregate only while its source revision remains current.</summary>
    /// <param name="multi">The parent definition.</param>
    /// <param name="values">The converted child values.</param>
    /// <param name="revision">The source revision before child conversion.</param>
    /// <returns>Whether this transfer completed without invalidation.</returns>
    private bool TryTransferAggregate(Data.MultiBinding multi, object?[] values, ulong revision)
    {
        // WPF's untargeted NoTarget property has type object, so StringFormat is ineffective.
        if (multi.Converter is not { } converter)
        {
            return true;
        }

        var value = converter.Convert(values!, typeof(object), multi.ConverterParameter!, multi.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture);
        if (_disposed || revision != _revision)
        {
            return false;
        }

        if (ReferenceEquals(value, Data.Binding.DoNothing))
        {
            return true;
        }

        var resolved = ResolveAggregateValue(multi, value);
        if (_disposed || revision != _revision)
        {
            return false;
        }

        _value = resolved;
        return true;
    }

    /// <summary>Reads converted children while checking ownership after every user converter.</summary>
    /// <param name="multi">The parent supplying the default converter culture.</param>
    /// <returns>The ordered child values.</returns>
    private object?[] ReadChildren(Data.MultiBinding multi)
    {
        var values = new object?[_leaves.Count];
        for (var index = 0; index < values.Length && !_disposed; index++)
        {
            values[index] = _leaves[index].ReadValue(multi.ConverterCulture);
        }

        return values;
    }

    /// <summary>Splits a value of the target with the converter of a MultiBinding and writes each part to the source of its child binding.</summary>
    /// <param name="multi">The definition.</param>
    /// <param name="property">The property of the target the value is of.</param>
    /// <param name="value">The value of the target.</param>
    private void WriteAggregate(Data.MultiBinding multi, DependencyProperty property, object? value)
    {
        if (multi.Converter is not { } converter || _leaves.Count == 0)
        {
            return;
        }

        var culture = multi.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        var proposals = converter.ConvertBack(value!, GetSourceTypes(property), multi.ConverterParameter!, culture);
        if (_disposed || proposals is null)
        {
            return;
        }

        var converted = ConvertProposals(proposals, multi.ConverterCulture);
        if (converted is null)
        {
            return;
        }

        WriteConverted(converted, property.GetMetadata(_target) as FrameworkPropertyMetadata);
    }

    /// <summary>Gets the types the converter of a MultiBinding converts a value of the target to: the type of the source, or of the target for a child with a converter.</summary>
    /// <param name="property">The property of the target.</param>
    /// <returns>The type for each child binding.</returns>
    private Type[] GetSourceTypes(DependencyProperty property)
    {
        var types = new Type[_leaves.Count];
        for (var index = 0; index < types.Length; index++)
        {
            types[index] = _leaves[index].UsesDefaultConverter ? _leaves[index].ValueType : property.PropertyType;
        }

        return types;
    }

    /// <summary>Writes the converted values to the sources of the child bindings that write, leaving out the ones a converter left alone.</summary>
    /// <param name="converted">The values, one for each child binding.</param>
    /// <param name="metadata">The metadata of the target property.</param>
    private void WriteConverted(object?[] converted, FrameworkPropertyMetadata? metadata)
    {
        for (var index = 0; index < converted.Length && !_disposed; index++)
        {
            if (!ReferenceEquals(converted[index], Data.Binding.DoNothing) && _leaves[index].WritesSource(metadata))
            {
                _leaves[index].SetSource(converted[index]);
            }
        }
    }

    /// <summary>Converts the values a MultiBinding converter gave back to the types of the sources, before any of them is written.</summary>
    /// <param name="proposals">The values the converter gave back, one for each child binding.</param>
    /// <param name="culture">The converter culture of the MultiBinding.</param>
    /// <returns>The values to write, with DoNothing for the ones to leave alone; null when any of them is UnsetValue or cannot be converted.</returns>
    private object?[]? ConvertProposals(object?[] proposals, Globalization.CultureInfo? culture)
    {
        var converted = new object?[Math.Min(proposals.Length, _leaves.Count)];
        for (var index = 0; index < converted.Length; index++)
        {
            var proposal = proposals[index];
            if (ReferenceEquals(proposal, DependencyProperty.UnsetValue))
            {
                return null;
            }

            converted[index] = ReferenceEquals(proposal, Data.Binding.DoNothing) ? proposal : _leaves[index].ConvertForSource(proposal, culture);
            if (_disposed || ReferenceEquals(converted[index], DependencyProperty.UnsetValue))
            {
                return null;
            }
        }

        return converted;
    }

    /// <summary>Passes on a change of a source the binding reads itself.</summary>
    /// <param name="sender">The source.</param>
    /// <param name="e">The event data.</param>
    private void CustomSourceChanged(object? sender, EventArgs e) => SourceChanged();

    /// <summary>Invalidates a running converter before notifying the live evaluator.</summary>
    private void SourceChanged()
    {
        if (_disposed)
        {
            return;
        }

        _revision++;
        if (!_initialized || _reading)
        {
            return;
        }

        _changed();
    }

    /// <summary>Owns a real source observer and the child transfer policies.</summary>
    /// <param name="binding">The leaf definition.</param>
    private sealed class Leaf(Data.Binding binding) : IDisposable
    {
        /// <summary>Retains the actual framework-context source observer.</summary>
        private Data.BindingValueObserver? _observer;

        /// <summary>Retains a child's last transferred value for DoNothing.</summary>
        private object? _value = binding.FallbackValue;

        /// <summary>Tracks retirement during application-owned source registration.</summary>
        private bool _disposed;

        /// <summary>Gets the unmodified source value before binding transfer policies.</summary>
        internal object? RawValue => _observer!.Value;

        /// <summary>Gets a value indicating whether the binding converts values by default, because it has no converter of its own.</summary>
        internal bool UsesDefaultConverter => binding.Converter is null;

        /// <summary>Gets the type of the source.</summary>
        internal Type ValueType => _observer?.ValueType ?? typeof(object);

        /// <inheritdoc/>
        public void Dispose()
        {
            _disposed = true;
            var observer = _observer;
            _observer = null;
            observer?.Dispose();
        }

        /// <summary>Starts the source route using the actual condition target.</summary>
        /// <param name="target">The actual target context.</param>
        /// <param name="changed">The retained parent callback.</param>
        internal void Initialize(FrameworkElement target, Action changed)
        {
            var observer = new Data.BindingValueObserver(target, binding, changed);
            if (_disposed)
            {
                observer.Dispose();
                return;
            }

            _observer = observer;
        }

        /// <summary>Writes a value of the target to the source, through the converter of the binding when it has one.</summary>
        /// <param name="value">The value of the target.</param>
        internal void WriteValue(object? value) => SetSource(ConvertForSource(value, null));

        /// <summary>Gets whether the binding writes its source, which a direction that is not set decides by the target property.</summary>
        /// <param name="metadata">The metadata of the target property.</param>
        /// <returns>Whether the source is written.</returns>
        internal bool WritesSource(FrameworkPropertyMetadata? metadata) => binding.Mode switch
        {
            Data.BindingMode.TwoWay or Data.BindingMode.OneWayToSource => true,
            Data.BindingMode.Default => metadata is { BindsTwoWayByDefault: true },
            _ => false,
        };

        /// <summary>Converts a value of the target to the type of the source, through the converter of the binding when it has one.</summary>
        /// <param name="value">The value of the target.</param>
        /// <param name="parentCulture">The converter culture of the MultiBinding, when the binding is one of its children.</param>
        /// <returns>The value for the source, or a sentinel that prevents the write.</returns>
        internal object? ConvertForSource(object? value, Globalization.CultureInfo? parentCulture)
        {
            if (_observer is not { } observer)
            {
                return Data.Binding.DoNothing;
            }

            var culture = binding.ConverterCulture ?? parentCulture ?? Globalization.CultureInfo.CurrentCulture;
            if (binding.Converter is { } converter)
            {
                return converter.ConvertBack(value, observer.ValueType, binding.ConverterParameter, culture);
            }

            // The source has another type than the target: convert as a binding converts by default.
            return value is not null && !observer.ValueType.IsInstanceOfType(value) ? Data.DefaultValueConverter.ConvertBack(value, observer.ValueType, culture) : value;
        }

        /// <summary>Writes a converted value to the source, unless a converter left it out.</summary>
        /// <param name="value">The value for the source.</param>
        internal void SetSource(object? value)
        {
            if (_observer is not { } observer || ReferenceEquals(value, Data.Binding.DoNothing) || ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return;
            }

            observer.SetValue(value);
        }

        /// <summary>Applies leaf converters, fallback and null replacement before aggregation.</summary>
        /// <param name="parentCulture">The parent converter culture.</param>
        /// <returns>The transferred child value.</returns>
        internal object? ReadValue(Globalization.CultureInfo? parentCulture)
        {
            var value = RawValue;
            if (!ReferenceEquals(value, DependencyProperty.UnsetValue) && !ReferenceEquals(value, Data.Binding.DoNothing) && binding.Converter is { } converter)
            {
                value = converter.Convert(value, typeof(object), binding.ConverterParameter, binding.ConverterCulture ?? parentCulture ?? Globalization.CultureInfo.CurrentCulture);
            }

            if (ReferenceEquals(value, Data.Binding.DoNothing))
            {
                return _value;
            }

            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                value = binding.FallbackValue;
            }
            else if (IsNullValue(value) && !ReferenceEquals(binding.TargetNullValue, DependencyProperty.UnsetValue))
            {
                value = binding.TargetNullValue;
            }

            _value = value;
            return value;
        }
    }
}
