// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Diagnostics;

namespace System.Windows.Data;

/// <summary>Combines ordered child binding values and publishes one target expression.</summary>
public sealed partial class MultiBindingExpression : BindingExpressionBase
{
    /// <summary>Bounds application callbacks that continuously invalidate aggregate conversion.</summary>
    private const int TransferPassLimit = 32;

    /// <summary>Stores the immutable child definitions until admission starts their observers.</summary>
    private readonly Binding[] _definitions;

    /// <summary>Stores the admitted synchronization mode.</summary>
    private readonly BindingMode _mode;

    /// <summary>Stores when target edits are copied back to the child sources.</summary>
    private readonly UpdateSourceTrigger _trigger;

    /// <summary>Stores whether the target belongs to a template.</summary>
    private readonly bool _template;

    /// <summary>Stores the child-role expressions and their observers.</summary>
    private MultiBindingChild[] _children = [];

    /// <summary>Exposes the immutable child expression view.</summary>
    private ReadOnlyCollection<BindingExpressionBase> _bindingExpressions = Array.AsReadOnly<BindingExpressionBase>([]);

    /// <summary>Stores source roots used to gate one-time refreshes.</summary>
    private object?[]? _oneTimeRoots;

    /// <summary>Prevents nested aggregate transfer loops.</summary>
    private bool _transferring;

    /// <summary>Remembers a newer child notification received during conversion.</summary>
    private bool _transferPending;

    /// <summary>Observes accepted target edits while this expression remains installed.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Tracks whether target observation and lost-focus routing have been acquired.</summary>
    private bool _initialized;

    /// <summary>Prevents reentrant child creation during application conversion callbacks.</summary>
    private bool _creatingChildren;

    /// <summary>Prevents nested aggregate source writes.</summary>
    private bool _updatingSource;

    /// <summary>Stores whether the transfer in progress re-reads the sources after a source update.</summary>
    private bool _afterSourceUpdate;

    /// <summary>Stores whether the target contains an uncommitted aggregate edit.</summary>
    private bool _isDirty;

    /// <summary>Stores the status that WPF keeps from attachment on and changes only when a transfer lacks a value or an update fails.</summary>
    private BindingStatus _status;

    /// <summary>Initializes a new instance of the <see cref="MultiBindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target dependency property.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <param name="children">The admitted child definition snapshot.</param>
    internal MultiBindingExpression(DependencyObject target, DependencyProperty property, MultiBinding binding, bool template, Binding[] children)
        : base(target, property, binding)
    {
        _template = template;
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _trigger = binding.UpdateSourceTrigger == UpdateSourceTrigger.Default
            ? metadata?.DefaultUpdateSourceTrigger ?? UpdateSourceTrigger.PropertyChanged
            : binding.UpdateSourceTrigger;
        _definitions = children;
    }

    /// <summary>Gets the definition that created this expression.</summary>
    public MultiBinding ParentMultiBinding => (MultiBinding)ParentBindingBase;

    /// <summary>Gets the ordered child-role expressions.</summary>
    public ReadOnlyCollection<BindingExpressionBase> BindingExpressions => _bindingExpressions;

    /// <inheritdoc/>
    internal override bool IsTemplate => _template;

    /// <inheritdoc/>
    internal override bool IsDirtyCore => _isDirty;

    /// <inheritdoc/>
    internal override BindingStatus StatusCore => _status;

    /// <inheritdoc/>
    internal override bool PreservesTargetAssignment => !IsDetached && WritesSource;

    /// <summary>Gets whether target values can update the child sources.</summary>
    private bool WritesSource => _mode is BindingMode.TwoWay or BindingMode.OneWayToSource;

    /// <inheritdoc/>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        if (IsInitializingTargetNullValue || _creatingChildren)
        {
            return;
        }

        TransferTargetValue(true);
    }

    /// <inheritdoc/>
    public override void UpdateSource()
    {
        base.UpdateSource();
        if (!CanWriteSources || !EnsureChildren())
        {
            return;
        }

        if (_status == BindingStatus.UpdateSourceError)
        {
            _status = BindingStatus.Active;
        }

        if (!TryPrepareSourceUpdate(out var converted))
        {
            return;
        }

        var wroteSource = WriteConvertedValues(converted);
        if (IsDetached)
        {
            return;
        }

        Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: true);
        if (!wroteSource)
        {
            return;
        }

        _isDirty = false;
        _ = ValidateRules(converted, ValidationStep.UpdatedValue) && ValidateRules(converted, ValidationStep.CommittedValue);
        if (_mode != BindingMode.TwoWay)
        {
            return;
        }

        RetransferAfterSourceUpdate();
    }

    /// <inheritdoc/>
    internal override object? GetSourceItem(object? newValue)
    {
        if (newValue is null)
        {
            return null;
        }

        foreach (var child in _children)
        {
            if (Equals(child.CurrentValue, newValue))
            {
                return child.SourceItem;
            }
        }

        return null;
    }

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer) => false;

    /// <inheritdoc/>
    internal override void RefreshExpression()
    {
        Target.VerifyAccess();
        RefreshBindingGroupMembership();
        if (IsDetached || !InitializeTargetNullValue(ParentMultiBinding.TargetNullValue) || IsDetached)
        {
            return;
        }

        var request = BeginValueRequest();
        if (!_initialized && _mode == BindingMode.OneWayToSource)
        {
            var defaultValue = TargetProperty!.GetMetadata(Target.GetType()).DefaultValue;
            Target.SetExpressionValue(TargetProperty, defaultValue, this, request, _template);
            if (IsDetached)
            {
                return;
            }
        }

        if (!_initialized && !InitializeTargetObservers(request))
        {
            return;
        }

        if (_mode == BindingMode.OneWayToSource)
        {
            UpdateSource();
        }
        else
        {
            TransferTargetValue(true);
        }
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        if (UsesRawLocalStorage && TargetProperty is { } property)
        {
            Target.DisposeLocalExpression(property, this);
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            base.Dispose(true);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        ReleaseChildrenAndObservers(ref failure);
        failure?.Throw();
    }

    /// <summary>Checks the nullable and dependency-property assignment contract.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The candidate target value.</param>
    /// <returns>Whether the dependency property accepts the value.</returns>
    private static bool IsValidTargetValue(DependencyProperty property, object? value) =>
        value is null ? !property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) is not null : property.IsValidValue(value);

    /// <summary>Releases the observation of the target while retaining the first failure.</summary>
    /// <param name="subscription">The observation, when one was acquired.</param>
    /// <param name="failure">The first failure, which is kept when later releases fail too.</param>
    private static void ReleaseTargetSubscription(IDisposable? subscription, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            subscription?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Retires partially created children and retains both construction and cleanup failures.</summary>
    /// <param name="children">The candidate child storage.</param>
    /// <param name="created">The number of initialized children.</param>
    /// <param name="constructionFailure">The original construction failure.</param>
    /// <returns>The failure that describes the complete failed operation.</returns>
    private static Exception RetireFailedChildren(MultiBindingChild[] children, int created, Exception constructionFailure)
    {
        var cleanupFailure = RetireChildren(children, created);
        return cleanupFailure is null ? constructionFailure : new AggregateException(constructionFailure, cleanupFailure);
    }

    /// <summary>Retires a partially constructed child set in reverse ownership order.</summary>
    /// <param name="children">The candidate child storage.</param>
    /// <param name="created">The number of initialized children.</param>
    /// <returns>The first cleanup failure, if any.</returns>
    private static Exception? RetireChildren(MultiBindingChild[] children, int created)
    {
        Exception? failure = null;
        for (var index = created - 1; index >= 0; index--)
        {
            try
            {
                children[index].Expression.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        }

        return failure;
    }

    /// <summary>Runs the parent reverse converter against the current aggregate target value.</summary>
    /// <param name="targetValue">The normalized target value.</param>
    /// <returns>The ordered child proposals, or null when the aggregate cannot be written.</returns>
    private object?[]? ConvertProposedValue(object? targetValue)
    {
        var converter = ParentMultiBinding.Converter;
        if (converter is null)
        {
            return null;
        }

        var targetTypes = new Type[_children.Length];
        for (var index = 0; index < targetTypes.Length; index++)
        {
            targetTypes[index] = _children[index].UsesDefaultConverter
                ? _children[index].SourceType
                : TargetProperty!.PropertyType;
        }

        var culture = ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        if (IsDetached)
        {
            return null;
        }

        var values = converter.ConvertBack(targetValue!, targetTypes, ParentMultiBinding.ConverterParameter!, culture);
        if (IsDetached)
        {
            return null;
        }

        if (values is null)
        {
            BindingTrace.BadMultiConverterForUpdate(this, converter, targetValue);
            return null;
        }

        if (values.Length != _children.Length)
        {
            BindingTrace.MultiValueConverterMismatch(this, converter, _children.Length, values.Length);
        }

        return TraceUnsetValues(values, converter, targetTypes) ? null : values;
    }

    /// <summary>Reports every child value that the reverse converter left unset.</summary>
    /// <param name="values">The converted values.</param>
    /// <param name="converter">The converter.</param>
    /// <param name="targetTypes">The requested types.</param>
    /// <returns>Whether any value is unset.</returns>
    private bool TraceUnsetValues(object[] values, IMultiValueConverter converter, Type[] targetTypes)
    {
        var hasUnset = false;
        var count = Math.Min(values.Length, _children.Length);
        for (var index = 0; index < count; index++)
        {
            if (ReferenceEquals(values[index], DependencyProperty.UnsetValue))
            {
                BindingTrace.UnsetValueInMultiBindingUpdate(this, converter, index, targetTypes[index]);
                hasUnset = true;
            }
        }

        return hasUnset;
    }

    /// <summary>Validates the target value, splits it for the children and converts each part for its source.</summary>
    /// <param name="converted">The converted child values.</param>
    /// <returns>Whether the raw and converted rules accepted the edit and every child converted its part.</returns>
    private bool TryPrepareSourceUpdate([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out object?[]? converted)
    {
        converted = null;
        if (!TrySplitTarget(out var values))
        {
            return false;
        }

        converted = values is null ? null : PrepareSourceValues(values);
        if (converted is null && !IsDetached)
        {
            SetUpdateSourceError();
            if (OwnValidationError is null)
            {
                UpdateValidationError(new(Controls.ConversionValidationRule.Instance, this, "The proposed value could not be converted.", null));
            }
        }

        return converted is not null && !IsDetached && ValidateRules(converted, ValidationStep.ConvertedProposedValue);
    }

    /// <summary>Runs the raw-value rules on the target value and splits it for the children with the reverse converter.</summary>
    /// <param name="values">The child values, or null when the converter cannot split the target value.</param>
    /// <returns>Whether the raw-value rules accepted the target value and the expression is still attached.</returns>
    private bool TrySplitTarget(out object?[]? values)
    {
        values = null;
        _updatingSource = true;
        try
        {
            var target = NormalizeRawTargetNull(Target.GetValue(TargetProperty!));
            if (IsDetached || !ValidateRules(target, ValidationStep.RawProposedValue))
            {
                return false;
            }

            values = ConvertProposedValue(target);
            return true;
        }
        finally
        {
            _updatingSource = false;
        }
    }

    /// <summary>Converts every eligible child proposal for its source.</summary>
    /// <param name="values">The ordered parent converter results.</param>
    /// <returns>The converted values, or null when a child cannot convert its proposal.</returns>
    private object?[]? PrepareSourceValues(object?[] values)
    {
        _updatingSource = true;
        try
        {
            var count = Math.Min(values.Length, _children.Length);
            var convertedValues = new object?[count];
            for (var index = 0; index < count; index++)
            {
                var value = values[index];
                if (!ReferenceEquals(value, Binding.DoNothing))
                {
                    value = _children[index].PrepareSourceValue(value);
                    if (ReferenceEquals(value, DependencyProperty.UnsetValue) || IsDetached)
                    {
                        return null;
                    }
                }

                convertedValues[index] = value;
            }

            return convertedValues;
        }
        finally
        {
            _updatingSource = false;
        }
    }

    /// <summary>Writes every converted child proposal to its source.</summary>
    /// <param name="convertedValues">The converted child values.</param>
    /// <returns>Whether at least one source accepted a value.</returns>
    private bool WriteConvertedValues(object?[] convertedValues)
    {
        _updatingSource = true;
        try
        {
            var wroteSource = false;
            for (var index = 0; index < convertedValues.Length && !IsDetached; index++)
            {
                var child = _children[index];
                var value = convertedValues[index];
                if (ReferenceEquals(value, Binding.DoNothing) || !child.WritesSource)
                {
                    continue;
                }

                if (ReferenceEquals(value, DependencyProperty.UnsetValue))
                {
                    continue;
                }

                if (child.SetSourceValue(value))
                {
                    wroteSource = true;
                }
                else
                {
                    SetUpdateSourceError();
                }
            }

            return wroteSource;
        }
        finally
        {
            _updatingSource = false;
        }
    }

    /// <summary>Re-reads the sources after they were written; an unchanged target value raises no TargetUpdated event.</summary>
    private void RetransferAfterSourceUpdate()
    {
        _afterSourceUpdate = true;
        try
        {
            TransferTargetValue(true);
        }
        finally
        {
            _afterSourceUpdate = false;
        }
    }

    /// <summary>Handles one already-refreshed child notification.</summary>
    private void ChildChanged()
    {
        if (IsDetached)
        {
            return;
        }

        if (_previousDataGroupPending)
        {
            RefreshBindingGroupMembership();
        }

        if (_mode == BindingMode.OneWayToSource)
        {
            return;
        }

        if (_transferring || _updatingSource)
        {
            _transferPending = true;
            InvalidateValueRequest();
            return;
        }

        if (_mode == BindingMode.OneTime && !OneTimeRootsChanged())
        {
            return;
        }

        TransferTargetValue(false);
    }

    /// <summary>Runs a bounded aggregate conversion and publication loop.</summary>
    /// <param name="refreshSources">Whether each child source route must be re-resolved first.</param>
    private void TransferTargetValue(bool refreshSources)
    {
        if (IsDetached)
        {
            return;
        }

        if (_transferring)
        {
            _transferPending = true;
            InvalidateValueRequest();
            return;
        }

        if (!EnsureChildren())
        {
            return;
        }

        _transferring = true;
        try
        {
            for (var pass = 0; pass < TransferPassLimit; pass++)
            {
                if (RunTransferPass(ref refreshSources))
                {
                    return;
                }
            }

            throw new InvalidOperationException("MultiBinding source changes did not settle within the supported transfer limit.");
        }
        finally
        {
            _transferring = false;
            _transferPending = false;
        }
    }

    /// <summary>Runs one aggregate conversion pass.</summary>
    /// <param name="refreshSources">Whether the child routes still require an explicit refresh.</param>
    /// <returns>Whether the transfer is complete or obsolete.</returns>
    private bool RunTransferPass(ref bool refreshSources)
    {
        _transferPending = false;
        var request = BeginValueRequest();
        if (refreshSources)
        {
            RefreshChildren();
            refreshSources = false;
        }

        if (IsDetached)
        {
            return true;
        }

        var value = ResolveTargetValue();
        if (IsDetached)
        {
            return true;
        }

        if (_transferPending || !IsValueRequestCurrent(request))
        {
            return false;
        }

        if (!ReferenceEquals(value, Binding.DoNothing))
        {
            var unchanged = _afterSourceUpdate && Equals(value, Target.GetValue(TargetProperty!));
            Target.SetExpressionValue(TargetProperty!, value, this, request, _template);
            _isDirty = false;
            if (!unchanged)
            {
                Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: false);
            }
        }

        CaptureOneTimeRoots();
        return !_transferPending;
    }

    /// <summary>Refreshes every child source route before an explicit target transfer.</summary>
    private void RefreshChildren()
    {
        foreach (var child in _children)
        {
            child.RefreshSource();
        }
    }

    /// <summary>Combines child values and applies the canonical parent target policies.</summary>
    /// <returns>The value to publish or the do-nothing sentinel.</returns>
    private object? ResolveTargetValue()
    {
        var values = GetChildValues();
        var property = TargetProperty!;
        if (ParentMultiBinding.Converter is null && property.PropertyType != typeof(string))
        {
            // WPF applies a format to a string target only, so without a converter nothing is transferred and the target reads its fallback.
            BindingTrace.MultiValueConverterMissingForTransfer(this);
            return ResolveFallback(property);
        }

        var culture = ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        object? value = ParentMultiBinding.Converter is { } converter
            ? converter.Convert(values!, property.PropertyType, ParentMultiBinding.ConverterParameter!, culture)
            : values;
        if (ParentMultiBinding.Converter is null && Array.Exists(values, static value => ReferenceEquals(value, DependencyProperty.UnsetValue)))
        {
            value = DependencyProperty.UnsetValue;
        }

        value = ApplyStringFormat(value, values, property, culture);

        return ReferenceEquals(value, Binding.DoNothing) ? value : FinishTargetValue(property, value);
    }

    /// <summary>Applies the target-null value and the validity check to a combined value, falling back when it is unavailable.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The combined value.</param>
    /// <returns>The value to publish.</returns>
    private object? FinishTargetValue(DependencyProperty property, object? value)
    {
        value = ResolveTargetNull(value);
        if (!ReferenceEquals(value, DependencyProperty.UnsetValue) && !IsValidTargetValue(property, value))
        {
            BindingTrace.BadValueAtTransfer(this, value);
            value = DependencyProperty.UnsetValue;
        }

        return ReferenceEquals(value, DependencyProperty.UnsetValue) ? ResolveFallback(property) : value;
    }

    /// <summary>Creates the child observers only after the parent expression has been admitted.</summary>
    /// <returns>Whether the parent remained attached while the children were created.</returns>
    private bool EnsureChildren()
    {
        if (_children.Length != 0)
        {
            return true;
        }

        if (IsDetached || _creatingChildren)
        {
            return false;
        }

        _creatingChildren = true;
        try
        {
            return CreateChildren();
        }
        finally
        {
            _creatingChildren = false;
        }
    }

    /// <summary>Constructs and activates each child while the creation guard is held.</summary>
    /// <returns>Whether all children were retained.</returns>
    private bool CreateChildren()
    {
        var children = new MultiBindingChild[_definitions.Length];
        var expressions = new BindingExpressionBase[_definitions.Length];
        var created = 0;
        try
        {
            while (created < _definitions.Length)
            {
                var expression = new BindingExpression(Target, TargetProperty!, _definitions[created], this);
                var child = expression.CreateMultiChild();
                children[created] = child;
                expressions[created] = expression;
                created++;
                child.Initialize();
                if (IsDetached)
                {
                    var cleanupFailure = RetireChildren(children, created);
                    if (cleanupFailure is not null)
                    {
                        throw cleanupFailure;
                    }

                    return false;
                }
            }
        }
        catch (Exception exception)
        {
            throw RetireFailedChildren(children, created, exception);
        }

        _children = children;
        _bindingExpressions = Array.AsReadOnly(expressions);
        if (_status == BindingStatus.Unattached)
        {
            _status = BindingStatus.Active;
        }

        return true;
    }

    /// <summary>Acquires target mutation and focus observations once.</summary>
    /// <param name="request">The captured initialization request.</param>
    /// <returns>Whether the expression still owns the observations.</returns>
    private bool InitializeTargetObservers(ulong request)
    {
        if (WritesSource && TargetProperty is { } property && _targetSubscription is null)
        {
            var changes = Target.ObserveExpressionChanges(property, this, request);
            if (changes is null || IsDetached)
            {
                return false;
            }

            var subscription = changes.Subscribe(new TargetObserver(this));
            if (IsDetached || _initialized)
            {
                subscription.Dispose();
                return !IsDetached;
            }

            _targetSubscription = subscription;
        }

        if (_initialized)
        {
            return !IsDetached;
        }

        _initialized = true;
        return AcquireLostFocus();
    }

    /// <summary>Observes the focus of an element target.</summary>
    /// <returns>Whether the expression still owns the observation.</returns>
    private bool AcquireLostFocus()
    {
        if (Target is not FrameworkElement element)
        {
            return !IsDetached;
        }

        element.LostFocus += TargetLostFocus;
        if (!IsDetached)
        {
            return true;
        }

        element.LostFocus -= TargetLostFocus;
        return false;
    }

    /// <summary>Copies a pending aggregate edit when focus leaves the target.</summary>
    /// <param name="sender">The focus event source.</param>
    /// <param name="args">The routed focus event data.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args)
    {
        if (_trigger != UpdateSourceTrigger.LostFocus || IsDetached || DefersToBindingGroup)
        {
            return;
        }

        UpdateSource();
    }

    /// <summary>Reads the ordered converted child values.</summary>
    /// <returns>The current aggregate input values.</returns>
    private object?[] GetChildValues()
    {
        var values = new object?[_children.Length];
        for (var index = 0; index < _children.Length; index++)
        {
            values[index] = _children[index].GetValue();
        }

        return values;
    }

    /// <summary>Applies canonical parent composite formatting.</summary>
    /// <param name="value">The converter result or child value array.</param>
    /// <param name="values">The ordered child values.</param>
    /// <param name="property">The target property.</param>
    /// <param name="culture">The formatting culture.</param>
    /// <returns>The formatted result or unavailable sentinel.</returns>
    private object? ApplyStringFormat(object? value, object?[] values, DependencyProperty property, Globalization.CultureInfo culture)
    {
        if (ParentMultiBinding.StringFormat is not { } format || property.PropertyType != typeof(string) ||
            ReferenceEquals(value, DependencyProperty.UnsetValue) || ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        var composite = format.Contains('{') ? format : $"{{0:{format}}}";
        try
        {
            return ParentMultiBinding.Converter is null
                ? string.Format(culture, composite, values)
                : string.Format(culture, composite, value);
        }
        catch (FormatException)
        {
            return DependencyProperty.UnsetValue;
        }
    }

    /// <summary>Applies the parent null replacement after conversion and formatting.</summary>
    /// <param name="value">The converted target value.</param>
    /// <returns>The original or replacement value.</returns>
    private object? ResolveTargetNull(object? value) =>
        BindingNullValue.IsNull(value) && !ReferenceEquals(EffectiveTargetNullValue, DependencyProperty.UnsetValue)
            ? EffectiveTargetNullValue
            : value;

    /// <summary>Resolves an unavailable aggregate to the explicit fallback or metadata default.</summary>
    /// <param name="property">The target dependency property.</param>
    /// <returns>The fallback target value.</returns>
    private object? ResolveFallback(DependencyProperty property)
    {
        if (!ReferenceEquals(ParentMultiBinding.FallbackValue, DependencyProperty.UnsetValue))
        {
            return ParentMultiBinding.FallbackValue;
        }

        // WPF reports the missing value once, and only while the aggregate is otherwise active.
        if (_status == BindingStatus.Active)
        {
            _status = BindingStatus.UpdateTargetError;
        }

        return property.GetMetadata(Target.GetType()).DefaultValue;
    }

    /// <summary>Records that an update of the sources failed, as WPF does for an unconvertible edit or a source that rejects its part.</summary>
    private void SetUpdateSourceError()
    {
        if (!IsDetached)
        {
            _status = BindingStatus.UpdateSourceError;
        }
    }

    /// <summary>Captures current roots after a successful one-time transfer.</summary>
    private void CaptureOneTimeRoots()
    {
        if (_mode != BindingMode.OneTime)
        {
            return;
        }

        _oneTimeRoots ??= new object?[_children.Length];
        for (var index = 0; index < _children.Length; index++)
        {
            _oneTimeRoots[index] = _children[index].Root;
        }
    }

    /// <summary>Determines whether a one-time binding has entered a new source context.</summary>
    /// <returns>Whether at least one root source identity changed.</returns>
    private bool OneTimeRootsChanged()
    {
        if (_oneTimeRoots is null)
        {
            return true;
        }

        for (var index = 0; index < _children.Length; index++)
        {
            if (!ReferenceEquals(_oneTimeRoots[index], _children[index].Root))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Observes accepted target edits without treating source transfers as edits.</summary>
    /// <param name="expression">The owning aggregate expression.</param>
    private sealed class TargetObserver(MultiBindingExpression expression) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value)
        {
            if (expression.IsDetached || expression._transferring)
            {
                return;
            }

            expression._isDirty = true;
            if (expression._trigger != UpdateSourceTrigger.PropertyChanged || expression.DefersToBindingGroup)
            {
                return;
            }

            if (expression.DeferSourceUpdate(expression.WritesSource, expression._trigger))
            {
                return;
            }

            expression.UpdateSource();
        }

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}
