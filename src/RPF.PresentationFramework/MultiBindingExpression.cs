// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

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
    private MultiBindingChildExpression[] _children = [];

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

    /// <summary>Stores whether the target contains an uncommitted aggregate edit.</summary>
    private bool _isDirty;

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

        if (!TryPrepareSourceUpdate(out var converted) || !WriteConvertedValues(converted) || IsDetached)
        {
            return;
        }

        _isDirty = false;
        _ = ValidateRules(converted, ValidationStep.UpdatedValue) && ValidateRules(converted, ValidationStep.CommittedValue);
        if (_mode != BindingMode.TwoWay)
        {
            return;
        }

        TransferTargetValue(true);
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
                return child.GetSourceItem(newValue);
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

    /// <summary>Runs one cleanup action while retaining the first failure.</summary>
    /// <param name="release">The cleanup action, when a resource was acquired.</param>
    /// <param name="failure">The first captured cleanup failure.</param>
    private static void CaptureRelease(Action? release, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            release?.Invoke();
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
    private static Exception RetireFailedChildren(MultiBindingChildExpression[] children, int created, Exception constructionFailure)
    {
        var cleanupFailure = RetireChildren(children, created);
        return cleanupFailure is null ? constructionFailure : new AggregateException(constructionFailure, cleanupFailure);
    }

    /// <summary>Retires a partially constructed child set in reverse ownership order.</summary>
    /// <param name="children">The candidate child storage.</param>
    /// <param name="created">The number of initialized children.</param>
    /// <returns>The first cleanup failure, if any.</returns>
    private static Exception? RetireChildren(MultiBindingChildExpression[] children, int created)
    {
        Exception? failure = null;
        for (var index = created - 1; index >= 0; index--)
        {
            try
            {
                children[index].Dispose();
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
        if (IsDetached || values is null)
        {
            return null;
        }

        var count = Math.Min(values.Length, _children.Length);
        for (var index = 0; index < count; index++)
        {
            if (ReferenceEquals(values[index], DependencyProperty.UnsetValue))
            {
                return null;
            }
        }

        return values;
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

                child.SetSourceValue(value);
                wroteSource = true;
            }

            return wroteSource;
        }
        finally
        {
            _updatingSource = false;
        }
    }

    /// <summary>Handles one already-refreshed child notification.</summary>
    private void ChildChanged()
    {
        if (IsDetached)
        {
            return;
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
            Target.SetExpressionValue(TargetProperty!, value, this, request, _template);
            _isDirty = false;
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
        var culture = ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
        object? value = ParentMultiBinding.Converter is { } converter
            ? converter.Convert(values!, property.PropertyType, ParentMultiBinding.ConverterParameter!, culture)
            : values;
        if (ParentMultiBinding.Converter is null && Array.Exists(values, static value => ReferenceEquals(value, DependencyProperty.UnsetValue)))
        {
            value = DependencyProperty.UnsetValue;
        }

        value = ApplyStringFormat(value, values, property, culture);

        if (ReferenceEquals(value, Binding.DoNothing))
        {
            return value;
        }

        value = ResolveTargetNull(value);
        return ReferenceEquals(value, DependencyProperty.UnsetValue) || !IsValidTargetValue(property, value)
            ? ResolveFallback(property)
            : value;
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
        var children = new MultiBindingChildExpression[_definitions.Length];
        var expressions = new BindingExpressionBase[_definitions.Length];
        var created = 0;
        try
        {
            while (created < _definitions.Length)
            {
                var child = new MultiBindingChildExpression(this, Target, TargetProperty!, _definitions[created]);
                children[created] = child;
                expressions[created] = child;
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
    private object? ResolveFallback(DependencyProperty property) =>
        !ReferenceEquals(ParentMultiBinding.FallbackValue, DependencyProperty.UnsetValue)
            ? ParentMultiBinding.FallbackValue
            : property.GetMetadata(Target.GetType()).DefaultValue;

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

    /// <summary>Owns one child observer without publishing it as a target expression.</summary>
    private sealed class MultiBindingChildExpression : BindingExpressionBase
    {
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

        /// <summary>Initializes a new instance of the <see cref="MultiBindingChildExpression"/> class.</summary>
        /// <param name="parent">The aggregate owner.</param>
        /// <param name="target">The binding target.</param>
        /// <param name="property">The target dependency property.</param>
        /// <param name="binding">The retained child definition.</param>
        internal MultiBindingChildExpression(MultiBindingExpression parent, DependencyObject target, DependencyProperty property, Binding binding)
            : base(target, property, binding)
        {
            _parent = parent;
            _binding = binding;
            _oneTime = binding.Mode == BindingMode.OneTime || (binding.Mode == BindingMode.Default && parent._mode == BindingMode.OneTime);
            _writesSource = ResolveWritesSource(binding.Mode, property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata);
            _source = target is FrameworkElement element
                ? new(element, binding, SourceChanged, deferInitialization: true)
                : new(target, binding, SourceChanged, binding.Path.Path, !_oneTime, property, _writesSource);
        }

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

        /// <inheritdoc/>
        public override void UpdateTarget()
        {
            base.UpdateTarget();
            _parent.UpdateTarget();
        }

        /// <summary>Initializes the replacement before activating the source observer.</summary>
        internal void Initialize()
        {
            if (!InitializeTargetNullValue(_binding.TargetNullValue) || _parent.IsDetached)
            {
                return;
            }

            if (Target is FrameworkElement)
            {
                _source.Initialize();
            }
            else
            {
                _source.Refresh();
            }
        }

        /// <inheritdoc/>
        internal override object? GetSourceItem(object? newValue) => _source.SourceItem;

        /// <summary>Refreshes the retained source route.</summary>
        internal void RefreshSource()
        {
            _refreshOneTime = true;
            _source.Refresh();
        }

        /// <summary>Gets the converted child value before parent aggregation.</summary>
        /// <returns>The converted child value or transfer sentinel.</returns>
        internal object? GetValue()
        {
            var root = _source.Root;
            if (TryGetRetainedValue(root, out var retained))
            {
                _currentValue = retained;
                return retained;
            }

            _refreshOneTime = false;
            var value = ConvertValue(_source.Value);
            value = ResolveTargetNull(value);
            value = ResolveFallback(value);
            RetainOneTimeValue(root, value);
            _currentValue = value;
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

            value = NormalizeRawTargetNull(value);
            if (_parent.IsDetached)
            {
                return DependencyProperty.UnsetValue;
            }

            var culture = _binding.ConverterCulture ?? _parent.ParentMultiBinding.ConverterCulture ?? Globalization.CultureInfo.CurrentCulture;
            return ConvertSourceValue(value, culture);
        }

        /// <summary>Applies an explicitly automatic child update before the parent's conversion and commit.</summary>
        /// <param name="value">The raw proposal returned by the aggregate converter.</param>
        /// <returns>The separately converted parent-commit value.</returns>
        internal object? PrepareSourceValue(object? value)
        {
            if (_writesSource && _binding.UpdateSourceTrigger == UpdateSourceTrigger.PropertyChanged)
            {
                value = UpdateAutomaticSourceProposal(value);
            }

            return ConvertBack(value);
        }

        /// <summary>Writes one already converted result to the resolved child source.</summary>
        /// <param name="value">The source value.</param>
        internal void SetSourceValue(object? value) => _source.SetValue(value);

        /// <inheritdoc/>
        internal override bool ReceiveSourceChange(BindingValueObserver observer)
        {
            if (!ReferenceEquals(observer, _source))
            {
                return false;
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

        /// <inheritdoc/>
        internal override void RefreshExpression() => _parent.RefreshExpression();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (!disposing || IsDetached)
            {
                return;
            }

            base.Dispose(true);
            _source.Dispose();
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

            SetSourceValue(automaticValue);
            if (_binding.Mode == BindingMode.OneWayToSource)
            {
                return value;
            }

            _source.Refresh();
            var acceptedValue = GetValue();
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
            BindingNullValue.IsNull(value) && !ReferenceEquals(EffectiveTargetNullValue, DependencyProperty.UnsetValue)
                ? EffectiveTargetNullValue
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

        /// <summary>Routes actual source notifications through the expression listener contract.</summary>
        private void SourceChanged() => _ = ((IWeakEventListener)this).ReceiveWeakEvent(typeof(BindingValueObserver), _source, EventArgs.Empty);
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
