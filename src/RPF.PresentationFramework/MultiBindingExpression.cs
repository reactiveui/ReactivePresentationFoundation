// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Data;

/// <summary>Combines ordered child binding values and publishes one target expression.</summary>
public sealed class MultiBindingExpression : BindingExpressionBase
{
    /// <summary>Bounds application callbacks that continuously invalidate aggregate conversion.</summary>
    private const int TransferPassLimit = 32;

    /// <summary>Stores the immutable child definitions until admission starts their observers.</summary>
    private readonly Binding[] _definitions;

    /// <summary>Stores the admitted synchronization mode.</summary>
    private readonly BindingMode _mode;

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

    /// <summary>Initializes a new instance of the <see cref="MultiBindingExpression"/> class.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="property">The target dependency property.</param>
    /// <param name="binding">The retained definition.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <param name="children">The admitted child definition snapshot.</param>
    internal MultiBindingExpression(FrameworkElement target, DependencyProperty property, MultiBinding binding, bool template, Binding[] children)
        : base(target, property, binding)
    {
        _template = template;
        var metadata = property.GetMetadata(target.GetType()) as FrameworkPropertyMetadata;
        var defaultMode = metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
        _mode = binding.Mode == BindingMode.Default ? defaultMode : binding.Mode;
        _definitions = children;
    }

    /// <summary>Gets the definition that created this expression.</summary>
    public MultiBinding ParentMultiBinding => (MultiBinding)ParentBindingBase;

    /// <summary>Gets the ordered child-role expressions.</summary>
    public ReadOnlyCollection<BindingExpressionBase> BindingExpressions => _bindingExpressions;

    /// <inheritdoc/>
    internal override bool IsTemplate => _template;

    /// <inheritdoc/>
    public override void UpdateTarget()
    {
        base.UpdateTarget();
        TransferTargetValue(true);
    }

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer) => false;

    /// <inheritdoc/>
    internal override void RefreshExpression() => TransferTargetValue(true);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing || IsDetached)
        {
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

        foreach (var child in _children)
        {
            try
            {
                child.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Checks the nullable and dependency-property assignment contract.</summary>
    /// <param name="property">The target property.</param>
    /// <param name="value">The candidate target value.</param>
    /// <returns>Whether the dependency property accepts the value.</returns>
    private static bool IsValidTargetValue(DependencyProperty property, object? value) =>
        value is null ? !property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) is not null : property.IsValidValue(value);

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

    /// <summary>Handles one already-refreshed child notification.</summary>
    private void ChildChanged()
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

        if (IsDetached)
        {
            return false;
        }

        var children = new MultiBindingChildExpression[_definitions.Length];
        var expressions = new BindingExpressionBase[_definitions.Length];
        var created = 0;
        try
        {
            for (; created < _definitions.Length; created++)
            {
                var child = new MultiBindingChildExpression(this, TargetElement, TargetProperty!, _definitions[created]);
                children[created] = child;
                expressions[created] = child;
                if (IsDetached)
                {
                    var cleanupFailure = RetireChildren(children, created + 1);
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
        value is null && !ReferenceEquals(ParentMultiBinding.TargetNullValue, DependencyProperty.UnsetValue)
            ? ParentMultiBinding.TargetNullValue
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

        /// <summary>The source root associated with the retained one-time value.</summary>
        private object? _oneTimeRoot;

        /// <summary>The retained converted one-time value.</summary>
        private object? _oneTimeValue;

        /// <summary>Whether the child has completed its first one-time transfer.</summary>
        private bool _hasOneTimeValue;

        /// <summary>Forces the next read to replace the retained one-time value.</summary>
        private bool _refreshOneTime;

        /// <summary>Initializes a new instance of the <see cref="MultiBindingChildExpression"/> class.</summary>
        /// <param name="parent">The aggregate owner.</param>
        /// <param name="target">The binding target.</param>
        /// <param name="property">The target dependency property.</param>
        /// <param name="binding">The retained child definition.</param>
        internal MultiBindingChildExpression(MultiBindingExpression parent, FrameworkElement target, DependencyProperty property, Binding binding)
            : base(target, property, binding)
        {
            _parent = parent;
            _binding = binding;
            _oneTime = binding.Mode == BindingMode.OneTime || (binding.Mode == BindingMode.Default && parent._mode == BindingMode.OneTime);
            _source = new(target, binding, SourceChanged);
        }

        /// <summary>Gets the current source root.</summary>
        internal object? Root => _source.Root;

        /// <inheritdoc/>
        public override void UpdateTarget()
        {
            base.UpdateTarget();
            _parent.UpdateTarget();
        }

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
                return retained;
            }

            _refreshOneTime = false;
            var value = ConvertValue(_source.Value);
            value = ResolveFallback(value);
            value = ResolveTargetNull(value);
            RetainOneTimeValue(root, value);
            return value;
        }

        /// <inheritdoc/>
        internal override bool ReceiveSourceChange(BindingValueObserver observer)
        {
            if (!ReferenceEquals(observer, _source))
            {
                return false;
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
            value is null && !ReferenceEquals(_binding.TargetNullValue, DependencyProperty.UnsetValue)
                ? _binding.TargetNullValue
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
}
