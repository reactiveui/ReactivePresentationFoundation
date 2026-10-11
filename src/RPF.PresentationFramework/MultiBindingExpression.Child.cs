// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/MultiBindingExpression.cs.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Diagnostics;

namespace System.Windows.Data;

/// <content>Owns the child observers of the multi-binding.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>Owns the multi-binding role of one child, which the <see cref="BindingExpression"/> listed in <see cref="BindingExpressions"/> delegates to.</summary>
    internal sealed partial class MultiBindingChild
    {
        /// <summary>The child expression that publishes this role.</summary>
        private readonly BindingExpression _host;

        /// <summary>The aggregate expression receiving change notifications.</summary>
        private readonly MultiBindingExpression _parent;

        /// <summary>The child definition.</summary>
        private readonly Binding _binding;

        /// <summary>The retained source observer.</summary>
        private readonly BindingValueObserver _source;

        /// <summary>Whether this child retains one value until its root changes or an explicit refresh occurs.</summary>
        private readonly bool _oneTime;

        /// <summary>Stores whether the resolved child direction accepts source writes.</summary>
        private readonly bool _writesSource;

        /// <summary>The source root associated with the retained one-time value.</summary>
        private object? _oneTimeRoot;

        /// <summary>The retained converted one-time value.</summary>
        private object? _oneTimeValue;

        /// <summary>Whether the child has completed its first one-time transfer.</summary>
        private bool _hasOneTimeValue;

        /// <summary>Forces the next read to replace the retained one-time value.</summary>
        private bool _refreshOneTime;

        /// <summary>Stores the last converted value offered to the aggregate converter.</summary>
        private object? _currentValue = DependencyProperty.UnsetValue;

        /// <summary>Stores the status of the child, which WPF recomputes whenever the source of the child changes.</summary>
        private BindingStatus _status;

        /// <summary>Stores whether <see cref="_currentValue"/> is the result of the latest read of the source.</summary>
        private bool _valueCurrent;

        /// <summary>Initializes a new instance of the <see cref="MultiBindingChild"/> class.</summary>
        /// <param name="parent">The aggregate owner.</param>
        /// <param name="host">The child expression that publishes this role.</param>
        /// <param name="target">The binding target.</param>
        /// <param name="property">The target dependency property.</param>
        /// <param name="binding">The retained child definition.</param>
        internal MultiBindingChild(MultiBindingExpression parent, BindingExpression host, DependencyObject target, DependencyProperty property, Binding binding)
        {
            _host = host;
            _parent = parent;
            _binding = binding;
            _oneTime = binding.Mode == BindingMode.OneTime || (binding.Mode == BindingMode.Default && parent._mode == BindingMode.OneTime);
            _writesSource = ResolveWritesSource(binding.Mode, property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata);
            _source = target is FrameworkElement element
                ? new(element, binding, SourceChanged, deferInitialization: true)
                : new(target, binding, SourceChanged, binding.Path.Path, !_oneTime, property, _writesSource);
        }

        /// <summary>Gets the child expression that publishes this role.</summary>
        internal BindingExpression Expression => _host;

        /// <summary>Gets the aggregate expression that owns the child.</summary>
        internal MultiBindingExpression Parent => _parent;

        /// <summary>Gets the retained source observer, which the child expression shares.</summary>
        internal BindingValueObserver Source => _source;

        /// <summary>Gets the last converted value without reevaluating application converters.</summary>
        internal object? CurrentValue => _currentValue;

        /// <summary>Gets the current source root.</summary>
        internal object? Root => _source.Root;

        /// <summary>Gets the name of the resolved source property.</summary>
        internal string? SourcePropertyName => _source.SourcePropertyName;

        /// <summary>Gets the resolved source property's type.</summary>
        internal Type SourceType => _source.ValueType;

        /// <summary>Gets whether WPF supplies the resolved source type to the parent converter.</summary>
        internal bool UsesDefaultConverter => _binding.Converter is null;

        /// <summary>Gets whether this child accepts a reverse transfer from the parent.</summary>
        internal bool WritesSource => _writesSource;

        /// <summary>Gets whether this child reads the data context of the previous sibling.</summary>
        internal bool UsesPreviousData => _binding.RelativeSource?.Mode == RelativeSourceMode.PreviousData;

        /// <summary>Gets the status of the child.</summary>
        internal BindingStatus Status => _source.HasPathError && _status != BindingStatus.Unattached ? BindingStatus.PathError : _status;

        /// <summary>Gets the object that owns the resolved source property.</summary>
        internal object? SourceItem => _source.SourceItem;

        /// <summary>Gets whether source-update exceptions of this child become validation errors, either through its own definition or through the multi-binding.</summary>
        private bool ValidatesOnExceptions =>
            _binding.ValidatesOnExceptions || HasRule<ExceptionValidationRule>(_binding.ValidationRules) ||
            _parent.ParentMultiBinding.ValidatesOnExceptions || HasRule<ExceptionValidationRule>(_parent.ParentMultiBinding.ValidationRules);

        /// <summary>Gets the exception filter of the child, or else that of the multi-binding.</summary>
        private UpdateSourceExceptionFilterCallback? ExceptionFilter =>
            _binding.UpdateSourceExceptionFilter ?? _parent.ParentMultiBinding.UpdateSourceExceptionFilter;

        /// <summary>Gets whether the implicit data-error check applies to this child.</summary>
        private bool ValidatesOnDataErrors => _binding.ValidatesOnDataErrors;

        /// <summary>Completes the update of the target of the child expression by refreshing the aggregate.</summary>
        internal void UpdateTarget()
        {
            _valueCurrent = false;
            _parent.UpdateTarget();
        }

        /// <summary>Initializes the replacement before activating the source observer.</summary>
        internal void Initialize()
        {
            if (!_host.InitializeTargetNullValue(_binding.TargetNullValue) || _parent.IsDetached)
            {
                return;
            }

            _valueCurrent = false;
            _status = BindingStatus.Active;
            if (_host.Target is FrameworkElement)
            {
                _source.Initialize();
            }
            else
            {
                _source.Refresh();
            }
        }

        /// <summary>Resolves the sibling whose data context this previous-data child reads, which decides the implicit binding group as in WPF.</summary>
        /// <param name="element">The sibling, or null when there is no predecessor.</param>
        /// <returns>False while the predecessor is not known yet; otherwise true.</returns>
        internal bool TryGetPreviousDataElement(out FrameworkElement? element) => _source.TryGetPreviousDataElement(out element);

        /// <summary>Refreshes the retained source route.</summary>
        internal void RefreshSource()
        {
            _refreshOneTime = true;
            _valueCurrent = false;
            _source.Refresh();
        }

        /// <summary>Gets the converted child value before parent aggregation.</summary>
        /// <param name="reportDoNothing">Whether a converter result of DoNothing is returned instead of the retained value.</param>
        /// <returns>The converted child value or transfer sentinel.</returns>
        internal object? GetValue(bool reportDoNothing = false)
        {
            if (_valueCurrent && !reportDoNothing)
            {
                return _currentValue;
            }

            var root = _source.Root;
            if (TryGetRetainedValue(root, out var retained))
            {
                _currentValue = retained;
                _valueCurrent = true;
                RefreshNotifyErrors();
                return retained;
            }

            _refreshOneTime = false;
            var sourceValue = _source.Value;
            var value = ConvertValue(sourceValue);
            TraceTransfer(sourceValue, value);
            if (ReferenceEquals(value, Binding.DoNothing))
            {
                if (reportDoNothing)
                {
                    return value;
                }

                _valueCurrent = true;
                return KeepCurrentValue();
            }

            var unavailable = IsUnavailable(sourceValue, value);
            value = ResolveTargetNull(value);
            value = ResolveFallback(value);
            RetainOneTimeValue(root, value);
            _currentValue = value;
            _valueCurrent = true;
            RecordTransferStatus(unavailable);
            RefreshNotifyErrors();
            return value;
        }

        /// <summary>Applies the child converter and default source-type conversion.</summary>
        /// <param name="value">The corresponding parent converter result.</param>
        /// <returns>The converted source value or transfer sentinel.</returns>
        internal object? ConvertBack(object? value)
        {
            if (ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
            {
                return value;
            }

            value = _host.NormalizeRawTargetNull(value);
            if (_parent.IsDetached)
            {
                return DependencyProperty.UnsetValue;
            }

            var culture = _binding.ConverterCulture ?? _parent.ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
            try
            {
                return ConvertSourceValue(value, culture);
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                BindingTrace.BadConverterForUpdate(_host, value, exception);
                _host.ProcessSourceException(exception, ValidatesOnExceptions, ExceptionFilter);
                return DependencyProperty.UnsetValue;
            }
        }

        /// <summary>Runs the rules of this child for one update stage and the implicit data-error check at the updated-value stage.</summary>
        /// <param name="value">The child value for the stage.</param>
        /// <param name="step">The validation stage.</param>
        /// <returns>Whether the child accepted the value.</returns>
        internal bool ValidateStep(object? value, ValidationStep step)
        {
            if (ReferenceEquals(value, Binding.DoNothing))
            {
                return true;
            }

            if (ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return false;
            }

            var recoveredError = _host.GetStageError(step);
            if (!RunStageRules(value, step))
            {
                return false;
            }

            if (step == ValidationStep.UpdatedValue && !ApplyDataErrorValidation())
            {
                return false;
            }

            if (ReferenceEquals(_host.OwnValidationError, recoveredError))
            {
                _host.UpdateValidationError(null);
            }

            return !_parent.IsDetached;
        }

        /// <summary>Runs the raw and converted rules of this child on its part of an edit without writing the source.</summary>
        /// <param name="value">The raw value the reverse converter of the multi-binding produced for this child.</param>
        /// <returns>Whether the child accepted its part.</returns>
        internal bool ValidateWithoutUpdate(object? value)
        {
            if (ReferenceEquals(value, Binding.DoNothing))
            {
                return true;
            }

            if (!ValidateStep(_host.NormalizeRawTargetNull(value), ValidationStep.RawProposedValue))
            {
                return false;
            }

            var converted = ConvertBack(value);
            return !ReferenceEquals(converted, DependencyProperty.UnsetValue) && ValidateStep(converted, ValidationStep.ConvertedProposedValue);
        }

        /// <summary>Applies an explicitly automatic child update before the parent's conversion and commit.</summary>
        /// <param name="value">The raw proposal returned by the aggregate converter.</param>
        /// <returns>The separately converted parent-commit value.</returns>
        internal object? PrepareSourceValue(object? value)
        {
            if (!ValidateStep(_host.NormalizeRawTargetNull(value), ValidationStep.RawProposedValue))
            {
                return DependencyProperty.UnsetValue;
            }

            if (_writesSource && _binding.UpdateSourceTrigger == UpdateSourceTrigger.PropertyChanged)
            {
                value = UpdateAutomaticSourceProposal(value);
            }

            return ConvertBack(value);
        }

        /// <summary>Writes one already converted result to the resolved child source.</summary>
        /// <param name="value">The source value.</param>
        /// <returns>Whether the source accepted the value; a failure is processed as a source-update exception.</returns>
        internal bool SetSourceValue(object? value)
        {
            try
            {
                _source.SetValue(value);
                return true;
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                BindingTrace.WorkerUpdateFailed(_host, Unwrap(exception));
                _host.ProcessSourceException(exception, ValidatesOnExceptions || _host.BindingGroup is not null, ExceptionFilter);
                _status = BindingStatus.UpdateSourceError;
                return false;
            }
        }

        /// <summary>Handles a change of the source of the child.</summary>
        /// <param name="observer">The observer that changed.</param>
        /// <returns>Whether the change belongs to this child.</returns>
        internal bool ReceiveSourceChange(BindingValueObserver observer)
        {
            if (!ReferenceEquals(observer, _source))
            {
                return false;
            }

            _valueCurrent = false;
            if (_status == BindingStatus.UpdateSourceError)
            {
                _status = BindingStatus.Active;
            }

            if (_parent.UsesRawLocalStorage)
            {
                _source.Refresh();
            }

            if (_oneTime && _hasOneTimeValue && ReferenceEquals(_oneTimeRoot, _source.Root))
            {
                return true;
            }

            _parent.ChildChanged();
            return true;
        }

        /// <summary>Refreshes the aggregate expression.</summary>
        internal void RefreshExpression() => _parent.RefreshExpression();

        /// <summary>Retires the child.</summary>
        /// <param name="disposing">Whether the managed lifetime ends.</param>
        internal void Dispose(bool disposing)
        {
            if (!disposing || _host.IsDetached)
            {
                return;
            }

            try
            {
                _host.DisposeExpression();
                _source.Dispose();
            }
            finally
            {
                ReleaseNotifyErrors();
            }
        }

        /// <summary>Checks whether a rule collection holds a rule of one type.</summary>
        /// <typeparam name="TRule">The rule type.</typeparam>
        /// <param name="rules">The rule collection.</param>
        /// <returns>Whether a rule of the type is present.</returns>
        private static bool HasRule<TRule>(Collection<ValidationRule> rules)
            where TRule : ValidationRule
        {
            foreach (var rule in rules)
            {
                if (rule is TRule)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Checks whether a converter result still needs default source conversion.</summary>
        /// <param name="value">The candidate result.</param>
        /// <param name="targetType">The resolved source type.</param>
        /// <returns>Whether default conversion is required.</returns>
        private static bool NeedsDefaultConversion(object? value, Type targetType)
        {
            if (value is null || ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
            {
                return false;
            }

            var conversionType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            return !targetType.IsInstanceOfType(value) && !conversionType.IsInstanceOfType(value);
        }

        /// <summary>Resolves child Default against the target dependency property's metadata.</summary>
        /// <param name="mode">The declared child direction.</param>
        /// <param name="metadata">The target property metadata.</param>
        /// <returns>Whether the effective child direction writes its source.</returns>
        private static bool ResolveWritesSource(BindingMode mode, FrameworkPropertyMetadata? metadata)
        {
            if (mode == BindingMode.Default)
            {
                mode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
            }

            return mode is BindingMode.TwoWay or BindingMode.OneWayToSource;
        }

        /// <summary>Writes an explicit automatic child proposal and retransfers any setter normalization.</summary>
        /// <param name="value">The raw child proposal.</param>
        /// <returns>The accepted raw value for the parent's separate conversion.</returns>
        private object? UpdateAutomaticSourceProposal(object? value)
        {
            var automaticValue = ConvertBack(value);
            if (_parent.IsDetached || ReferenceEquals(automaticValue, Binding.DoNothing) ||
                ReferenceEquals(automaticValue, DependencyProperty.UnsetValue))
            {
                return value;
            }

            _ = SetSourceValue(automaticValue);
            if (_binding.Mode == BindingMode.OneWayToSource)
            {
                return value;
            }

            _source.Refresh();
            _valueCurrent = false;
            var acceptedValue = GetValue(true);
            return ReferenceEquals(acceptedValue, Binding.DoNothing) ? value : acceptedValue;
        }

        /// <summary>Converts and normalizes a child source proposal.</summary>
        /// <param name="value">The raw proposal.</param>
        /// <param name="culture">The conversion culture.</param>
        /// <returns>The source value or transfer sentinel.</returns>
        private object? ConvertSourceValue(object? value, Globalization.CultureInfo culture)
        {
            if (_binding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, _source.ValueType, _binding.ConverterParameter, culture);
            }
            else if (!BindingNullValue.IsNull(value))
            {
                value = DefaultValueConverter.ConvertBack(value, _source.ValueType, culture);
            }

            if (BindingNullValue.IsNull(value) && (value is null || !_source.ValueType.IsInstanceOfType(value)))
            {
                return _source.AcceptsDatabaseNull ? DBNull.Value : BindingNullValue.ForType(_source.ValueType);
            }

            return NeedsDefaultConversion(value, _source.ValueType)
                ? DefaultValueConverter.ConvertBack(value, _source.ValueType, culture)
                : value;
        }

        /// <summary>Applies the child converter while preserving transfer sentinels.</summary>
        /// <param name="value">The raw child value.</param>
        /// <returns>The converted value.</returns>
        private object? ConvertValue(object? value)
        {
            var culture = _binding.ConverterCulture ?? _parent.ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
            return !ReferenceEquals(value, DependencyProperty.UnsetValue) &&
                !ReferenceEquals(value, Binding.DoNothing) &&
                _binding.Converter is { } converter
                ? converter.Convert(value, typeof(object), _binding.ConverterParameter, culture)
                : value;
        }

        /// <summary>Keeps the value the child offered before, as WPF does when the converter of the child returns DoNothing.</summary>
        /// <returns>The previous value, or the fallback value while the child has none.</returns>
        private object? KeepCurrentValue()
        {
            _currentValue = ResolveFallback(_currentValue);
            RefreshNotifyErrors();
            return _currentValue;
        }

        /// <summary>Checks whether the child has no value after conversion for a reason other than its path.</summary>
        /// <param name="sourceValue">The value read from the source.</param>
        /// <param name="converted">The converter result.</param>
        /// <returns>Whether a converter rejected a value, or no value and no fallback value exist.</returns>
        private bool IsUnavailable(object? sourceValue, object? converted) =>
            ReferenceEquals(converted, DependencyProperty.UnsetValue) && !_source.HasPathError &&
            (!ReferenceEquals(sourceValue, DependencyProperty.UnsetValue) || ReferenceEquals(_binding.FallbackValue, DependencyProperty.UnsetValue));

        /// <summary>Records the status of the latest transfer unless a failed source update still stands.</summary>
        /// <param name="unavailable">Whether the transfer produced no value.</param>
        private void RecordTransferStatus(bool unavailable)
        {
            if (_status == BindingStatus.UpdateSourceError)
            {
                return;
            }

            _status = unavailable ? BindingStatus.UpdateTargetError : BindingStatus.Active;
        }

        /// <summary>Applies the child fallback policy.</summary>
        /// <param name="value">The converted child value.</param>
        /// <returns>The original or fallback value.</returns>
        private object? ResolveFallback(object? value) =>
            ReferenceEquals(value, DependencyProperty.UnsetValue) && !ReferenceEquals(_binding.FallbackValue, DependencyProperty.UnsetValue)
                ? _binding.FallbackValue
                : value;

        /// <summary>Applies the child null replacement policy.</summary>
        /// <param name="value">The converted child value.</param>
        /// <returns>The original or replacement value.</returns>
        private object? ResolveTargetNull(object? value) =>
            BindingNullValue.IsNull(value) && !ReferenceEquals(_host.EffectiveTargetNullValue, DependencyProperty.UnsetValue)
                ? _host.EffectiveTargetNullValue
                : value;

        /// <summary>Reads the retained one-time value when its source root is unchanged.</summary>
        /// <param name="root">The current source root.</param>
        /// <param name="value">The retained value.</param>
        /// <returns>Whether a retained value is available.</returns>
        private bool TryGetRetainedValue(object? root, out object? value)
        {
            value = _oneTimeValue;
            return _oneTime && _hasOneTimeValue && !_refreshOneTime && ReferenceEquals(_oneTimeRoot, root);
        }

        /// <summary>Retains one converted child value for one-time transfer semantics.</summary>
        /// <param name="root">The current source root.</param>
        /// <param name="value">The converted child value.</param>
        private void RetainOneTimeValue(object? root, object? value)
        {
            if (!_oneTime)
            {
                return;
            }

            _oneTimeRoot = root;
            _oneTimeValue = value;
            _hasOneTimeValue = true;
        }

        /// <summary>Runs the rules of this child that belong to one stage and publishes the first failure.</summary>
        /// <param name="value">The value for the stage.</param>
        /// <param name="step">The validation stage.</param>
        /// <returns>Whether every rule accepted the value.</returns>
        private bool RunStageRules(object? value, ValidationStep step)
        {
            var culture = _binding.ConverterCulture ?? _parent.ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
            foreach (var rule in _binding.ValidationRules)
            {
                if (rule.ValidationStep != step || rule is NotifyDataErrorValidationRule)
                {
                    continue;
                }

                var result = rule.Validate(value!, culture, _host) ?? throw new InvalidOperationException("A validation rule returned null.");
                if (_parent.IsDetached)
                {
                    return false;
                }

                if (!result.IsValid)
                {
                    _host.UpdateValidationError(new(rule, _host, result.ErrorContent, null));
                    return false;
                }
            }

            return true;
        }

        /// <summary>Applies the implicit synchronous data-error check after the child source was written.</summary>
        /// <returns>Whether the source reports no error for the child property.</returns>
        private bool ApplyDataErrorValidation()
        {
            if (!ValidatesOnDataErrors)
            {
                return true;
            }

            var content = GetDataError();
            if (_parent.IsDetached)
            {
                return false;
            }

            if (content is null)
            {
                if (ReferenceEquals(_host.OwnValidationError?.RuleInError, DataErrorValidationRule.Instance))
                {
                    _host.UpdateValidationError(null);
                }

                return true;
            }

            _host.UpdateValidationError(new(DataErrorValidationRule.Instance, _host, content, null));
            return false;
        }

        /// <summary>Reads the current synchronous validation message of the child property.</summary>
        /// <returns>The nonempty validation message, if any.</returns>
        private string? GetDataError()
        {
            var propertyName = _source.SourcePropertyName;
            if (_source.SourceItem is not IDataErrorInfo dataErrors || string.IsNullOrEmpty(propertyName))
            {
                return null;
            }

            try
            {
                var message = dataErrors[propertyName];
                return string.IsNullOrEmpty(message) ? null : message;
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                return null;
            }
        }

        /// <summary>Routes actual source notifications through the expression listener contract.</summary>
        private void SourceChanged() => _ = ((IWeakEventListener)_host).ReceiveWeakEvent(typeof(BindingValueObserver), _source, EventArgs.Empty);
    }
}
