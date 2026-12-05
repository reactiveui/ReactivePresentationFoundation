// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted in part from dotnet/wpf PriorityBindingExpression.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;

namespace System.Windows.Data;

/// <summary>Selects the first child binding that supplies a legal target value.</summary>
public sealed partial class PriorityBindingExpression : BindingExpressionBase
{
    /// <summary>Bounds source callbacks that continuously change the priority selection.</summary>
    private const int SelectionPassLimit = 32;

    /// <summary>Stores the child definitions until initialization after construction.</summary>
    private readonly Binding[] _definitions;

    /// <summary>Stores whether this expression supplies the template layer.</summary>
    private readonly bool _template;

    /// <summary>Receives settled values for an untargeted condition expression.</summary>
    private readonly Action? _changed;

    /// <summary>Stores the real child expressions in definition order.</summary>
    private BindingExpression[] _children = [];

    /// <summary>Stores the stable public child view.</summary>
    private ReadOnlyCollection<BindingExpressionBase>? _bindingExpressions;

    /// <summary>Observes target edits for the active child's update policy.</summary>
    private IDisposable? _targetSubscription;

    /// <summary>Identifies the active child, or minus one when every child is unavailable.</summary>
    private int _activeIndex = -1;

    /// <summary>Tracks target-resource acquisition.</summary>
    private bool _initialized;

    /// <summary>Retains the priority expression's status independently of its children.</summary>
    private BindingStatus _status;

    /// <summary>Prevents nested selection and target-publication loops.</summary>
    private bool _selecting;

    /// <summary>Requests another selection pass after a reentrant callback.</summary>
    private bool _selectionPending;

    /// <summary>Requests fresh source reads after a reentrant context change.</summary>
    private bool _refreshPending;

    /// <summary>Identifies the child deliberately refreshed by the current selection pass.</summary>
    private BindingExpression? _evaluatingChild;

    /// <summary>Tracks publication so source transfers do not become target proposals.</summary>
    private bool _publishing;

    /// <summary>Stores the current settled result for an untargeted consumer.</summary>
    private object? _currentValue = DependencyProperty.UnsetValue;

    /// <summary>Initializes a new instance of the <see cref="PriorityBindingExpression"/> class.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving dependency property.</param>
    /// <param name="binding">The retained priority definition.</param>
    /// <param name="template">Whether the expression supplies the template layer.</param>
    /// <param name="definitions">The admitted child definitions.</param>
    internal PriorityBindingExpression(DependencyObject target, DependencyProperty property, PriorityBinding binding, bool template, Binding[] definitions)
        : base(target, property, binding)
    {
        _template = template;
        _definitions = definitions;
    }

    /// <summary>Initializes a new instance of the <see cref="PriorityBindingExpression"/> class.</summary>
    /// <param name="target">The element supplying the source context.</param>
    /// <param name="binding">The priority definition used by a condition.</param>
    /// <param name="changed">The callback receiving a settled selection.</param>
    /// <param name="property">The property the value is for, when it is known; its metadata decides the direction of the children.</param>
    internal PriorityBindingExpression(FrameworkElement target, PriorityBinding binding, Action changed, DependencyProperty? property = null)
        : this(target, property ?? NoTargetProperty, binding, false, binding.GetSealedBindings()) => _changed = changed;

#nullable disable annotations
    /// <summary>Gets the priority definition that created this expression.</summary>
    public PriorityBinding ParentPriorityBinding => (PriorityBinding)ParentBindingBase;

    /// <summary>Gets the ordered real child expressions.</summary>
    public ReadOnlyCollection<BindingExpressionBase> BindingExpressions => _bindingExpressions ??= CreateChildExpressions();

    /// <summary>Gets the selected child, or null when every child is unavailable.</summary>
    public BindingExpressionBase ActiveBindingExpression => ActiveChild;

#nullable restore annotations

    /// <inheritdoc/>
    public override bool HasValidationError => ActiveChild?.HasValidationError ?? false;

    /// <summary>Gets the settled value for an untargeted consumer.</summary>
    internal object? CurrentValue => _currentValue;

    /// <inheritdoc/>
    internal override bool IsTemplate => _template;

    /// <inheritdoc/>
    internal override bool IsDirtyCore => ActiveChild?.IsDirty ?? false;

    /// <inheritdoc/>
    internal override BindingStatus StatusCore => _status;

    /// <inheritdoc/>
    internal override bool PreservesTargetAssignment => !IsDetached && (ActiveChild?.PreservesTargetAssignment ?? true);

    /// <summary>Gets the active single-source expression.</summary>
    private BindingExpression? ActiveChild => _activeIndex < 0 ? null : _children[_activeIndex];

    /// <inheritdoc/>
    public override void UpdateSource() => ActiveChild?.UpdateSource();

    /// <inheritdoc/>
    public override void UpdateTarget() => ActiveChild?.UpdateTarget();

    /// <summary>Gets how the child that supplies the value transfers values from the target to its source.</summary>
    /// <param name="mode">The direction of the child.</param>
    /// <param name="trigger">When the child writes its source.</param>
    /// <returns>Whether a child supplies the value.</returns>
    internal bool TryGetWriteTransfer(out BindingMode mode, out UpdateSourceTrigger trigger)
    {
        if (ActiveChild is { } child)
        {
            return child.ParentBinding.TryGetSetterTransfer(out mode, out trigger);
        }

        mode = BindingMode.OneWay;
        trigger = UpdateSourceTrigger.Default;
        return false;
    }

    /// <summary>Writes a value of the target to the source of the child that supplies the value, as a local binding does.</summary>
    /// <param name="value">The value of the target.</param>
    internal void WriteSourceValue(object? value) => ActiveChild?.ProposeSourceValue(value);

    /// <inheritdoc/>
    internal override object? GetSourceItem(object? newValue) =>
        ActiveBindingExpression is { } active ? active.GetSourceItem(newValue) : true;

    /// <inheritdoc/>
    internal override bool ReceiveSourceChange(BindingValueObserver observer) => false;

    /// <inheritdoc/>
    internal override bool ValidateWithoutUpdateCore() => ActiveChild?.ValidateWithoutUpdateCore() ?? true;

    /// <inheritdoc/>
    internal override void RefreshBindingGroupMembership() => ActiveChild?.RefreshBindingGroupMembership();

    /// <inheritdoc/>
    internal override void RefreshExpression()
    {
        Target.VerifyAccess();
        if (IsDetached)
        {
            return;
        }

        if (!InitializeTargetNullValue(ParentPriorityBinding.TargetNullValue) || IsDetached)
        {
            return;
        }

        if (_status == BindingStatus.Unattached)
        {
            _status = BindingStatus.Active;
        }

        _ = BindingExpressions;
        if (!_initialized && !InitializeTargetObservers())
        {
            return;
        }

        SelectAndPublish(true);
    }

    /// <summary>Receives a transfer from one attentive real child.</summary>
    /// <param name="child">The child publishing its converted result.</param>
    /// <param name="value">The child result, including transfer sentinels.</param>
    /// <param name="effectiveRevision">The effective-write revision captured before the child's callbacks.</param>
    internal void AcceptChildValue(BindingExpression child, object? value, ulong? effectiveRevision = null)
    {
        if (IsDetached || !child.IsPriorityAttentive)
        {
            return;
        }

        if (!child.AcceptPriorityValue(value))
        {
            return;
        }

        if (_selecting)
        {
            if (!ReferenceEquals(_evaluatingChild, child))
            {
                _selectionPending = true;
                _refreshPending = true;
                InvalidateValueRequest();
            }

            return;
        }

        SelectAndPublish(false, effectiveRevision);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDetached && UsesRawLocalStorage && TargetProperty is { } property)
        {
            Target.DisposeLocalExpression(property, this);
            return;
        }

        try
        {
            DisposePriorityResources(disposing);
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <summary>Releases one resource independently while retaining the first producer failure.</summary>
    /// <param name="resource">The resource to release.</param>
    /// <param name="failure">The first observed failure.</param>
    private static void Release(IDisposable? resource, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            resource?.Dispose();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Releases retained children and target resources before base retirement.</summary>
    /// <param name="disposing">Whether managed resources are being released.</param>
    private void DisposePriorityResources(bool disposing)
    {
        if (!disposing || IsDetached)
        {
            return;
        }

        _ = DetachExpression();
        ReleasePriorityResources();
    }

    /// <summary>Releases the children, the target observation and the validation state.</summary>
    private void ReleasePriorityResources()
    {
        var subscription = _targetSubscription;
        _targetSubscription = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            SetBindingGroup(null, false);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        _activeIndex = -1;
        foreach (var child in _children)
        {
            Release(child, ref failure);
        }

        Release(subscription, ref failure);
        SetLostFocusSubscription(false);
        ClearValidationErrors();
        failure?.Throw();
    }

    /// <summary>Creates every child after the parent constructor has finished.</summary>
    /// <returns>The retained public view of real child identities.</returns>
    private ReadOnlyCollection<BindingExpressionBase> CreateChildExpressions()
    {
        _children = new BindingExpression[_definitions.Length];
        var view = new BindingExpressionBase[_definitions.Length];
        for (var index = 0; index < _definitions.Length; index++)
        {
            BindingExpression child = Target is FrameworkElement element
                ? new(element, TargetProperty!, _definitions[index], _template, this)
                : new(Target, TargetProperty!, _definitions[index], this);
            _children[index] = child;
            view[index] = child;
        }

        return Array.AsReadOnly(view);
    }

    /// <summary>Acquires the shared target observers after the parent owns all children.</summary>
    /// <returns>Whether the expression remains attached.</returns>
    private bool InitializeTargetObservers()
    {
        _initialized = true;
        if (_changed is not null)
        {
            return true;
        }

        if (Target is not FrameworkElement && !AnyChildWritesSource())
        {
            return true;
        }

        var request = BeginValueRequest();
        var changes = Target.ObserveExpressionChanges(TargetProperty!, this, request);
        if (changes is null || IsDetached)
        {
            return false;
        }

        var subscription = changes.Subscribe(new TargetObserver(this));
        if (IsDetached)
        {
            subscription.Dispose();
            return false;
        }

        _targetSubscription = subscription;
        SetLostFocusSubscription(true);
        return !IsDetached;
    }

    /// <summary>Settles selection before publishing the active child's value.</summary>
    /// <param name="refresh">Whether attentive sources must be read again.</param>
    /// <param name="effectiveRevision">The revision captured before a child's application callbacks.</param>
    private void SelectAndPublish(bool refresh, ulong? effectiveRevision = null)
    {
        if (_selecting)
        {
            _selectionPending = true;
            _refreshPending |= refresh;
            InvalidateValueRequest();
            return;
        }

        _selecting = true;
        try
        {
            for (var pass = 0; pass < SelectionPassLimit && !IsDetached; pass++)
            {
                _selectionPending = false;
                refresh |= _refreshPending;
                _refreshPending = false;
                var request = effectiveRevision is { } captured ? BeginValueRequest(captured) : BeginValueRequest();
                effectiveRevision = null;
                var index = ChooseActiveChild(refresh, request);
                if (IsValueRequestCurrent(request))
                {
                    ChangeActiveChild(index, request);
                    PublishValue(request);
                }

                if (!_selectionPending)
                {
                    return;
                }

                refresh = false;
            }

            if (!IsDetached)
            {
                throw new InvalidOperationException("Priority binding source changes did not settle during selection.");
            }
        }
        finally
        {
            _evaluatingChild = null;
            _selecting = false;
        }
    }

    /// <summary>Finds the first successful child while leaving higher failures attentive.</summary>
    /// <param name="refresh">Whether already attentive sources must be refreshed.</param>
    /// <param name="request">The current parent selection authority.</param>
    /// <returns>The selected index or minus one.</returns>
    private int ChooseActiveChild(bool refresh, ulong request)
    {
        for (var index = 0; index < _children.Length; index++)
        {
            var child = _children[index];
            _evaluatingChild = child;
            if (!child.IsPriorityAttentive)
            {
                child.ActivatePriorityChild();
            }
            else if (refresh)
            {
                child.Refresh();
            }

            _evaluatingChild = null;
            if (!IsValueRequestCurrent(request))
            {
                return -1;
            }

            if (!ReferenceEquals(child.PriorityValue, DependencyProperty.UnsetValue))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Transfers target, validation and group ownership to the chosen child.</summary>
    /// <param name="index">The chosen child index.</param>
    /// <param name="request">The parent selection authority.</param>
    private void ChangeActiveChild(int index, ulong request)
    {
        RefreshActiveChild(index, request);

        if (index < 0)
        {
            return;
        }

        for (var lower = index + 1; lower < _children.Length && IsValueRequestCurrent(request); lower++)
        {
            _children[lower].DeactivatePriorityChild();
        }
    }

    /// <summary>Transfers active validation, group membership and source-only ownership.</summary>
    /// <param name="index">The selected child index.</param>
    /// <param name="request">The current parent selection request.</param>
    private void RefreshActiveChild(int index, ulong request)
    {
        var previous = ActiveChild;
        _activeIndex = index;
        if (ReferenceEquals(previous, ActiveChild))
        {
            return;
        }

        previous?.RefreshPriorityActivation();
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        ActiveChild?.RefreshPriorityActivation();
        BindingGroup?.RefreshPriorityMember(this);
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        if (ActiveChild is not { IsPrioritySourceOnly: true } sourceOnly || _changed is not null)
        {
            return;
        }

        sourceOnly.UpdateSource();
    }

    /// <summary>Publishes one settled child value or the parent's final fallback.</summary>
    /// <param name="request">The parent selection authority.</param>
    private void PublishValue(ulong request)
    {
        if (!IsValueRequestCurrent(request))
        {
            return;
        }

        var active = ActiveChild;
        var fallbackUnavailable = false;
        var value = active is not null ? active.PriorityValue : GetParentFallback(out fallbackUnavailable);
        if (!IsValueRequestCurrent(request) || ReferenceEquals(value, Binding.DoNothing))
        {
            return;
        }

        if (fallbackUnavailable && _status == BindingStatus.Active)
        {
            _status = BindingStatus.UpdateTargetError;
        }

        _currentValue = value;
        if (_changed is not null)
        {
            _changed();
            CompleteChildTransfer(active, request);
            return;
        }

        _publishing = true;
        try
        {
            Target.SetExpressionValue(TargetProperty!, value, this, request, _template);
        }
        finally
        {
            _publishing = false;
        }

        CompleteChildTransfer(active, request);
    }

    /// <summary>Completes forward validation while the published child retains selection authority.</summary>
    /// <param name="child">The child whose value was published.</param>
    /// <param name="request">The parent request that published the value.</param>
    private void CompleteChildTransfer(BindingExpression? child, ulong request)
    {
        if (child is null || !IsValuePublicationCurrent(request) || !ReferenceEquals(ActiveChild, child))
        {
            return;
        }

        child.CompletePriorityTargetTransfer(request);
    }

    /// <summary>Resolves the parent fallback only after every child has failed.</summary>
    /// <param name="unavailable">Whether no valid fallback was supplied.</param>
    /// <returns>The legal parent fallback or applicable metadata default.</returns>
    private object? GetParentFallback(out bool unavailable)
    {
        var fallback = ParentPriorityBinding.FallbackValue;
        if (!ReferenceEquals(fallback, DependencyProperty.UnsetValue) && !ReferenceEquals(fallback, Binding.DoNothing))
        {
            fallback = DefaultValueConverter.Convert(fallback, TargetProperty!.PropertyType, Globalization.CultureInfo.CurrentCulture);
        }

        unavailable = ReferenceEquals(fallback, DependencyProperty.UnsetValue) || ReferenceEquals(fallback, Binding.DoNothing) || !TargetProperty!.IsValidValue(fallback);
        return unavailable ? TargetProperty!.GetMetadata(Target.GetType()).DefaultValue : fallback;
    }

    /// <summary>Forwards focus loss to the currently selected child's trigger.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="args">The routed focus event.</param>
    private void TargetLostFocus(object? sender, RoutedEventArgs args) => ActiveChild?.ReceivePriorityLostFocus(sender, args);

    /// <summary>Routes accepted target proposals to the active child's ordinary update pipeline.</summary>
    /// <param name="owner">The expression retaining this observer.</param>
    private sealed class TargetObserver(PriorityBindingExpression owner) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <inheritdoc/>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value)
        {
            if (owner.IsDetached || owner._publishing)
            {
                return;
            }

            owner.ActiveChild?.ReceivePriorityTargetChange(value);
        }

        /// <inheritdoc/>
        public void OnError(Exception error) { }

        /// <inheritdoc/>
        public void OnCompleted() { }
    }
}
