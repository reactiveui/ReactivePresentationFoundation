// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Stores a multi-binding as a raw local expression on a target that is not an element.</summary>
public sealed partial class MultiBindingExpression
{
    /// <summary>Stores the accepted or provisional raw base of a nonvisual target.</summary>
    private object? _localBaseValue;

    /// <summary>Stores whether a transfer crossed the raw acceptance boundary.</summary>
    private bool _hasAcceptedLocalBase;

    /// <inheritdoc/>
    internal override bool UsesRawLocalStorage => Target is not FrameworkElement;

    /// <inheritdoc/>
    internal override bool UsesInitialPendingDefault => UsesRawLocalStorage;

    /// <inheritdoc/>
    internal override object? LocalBaseValue => _localBaseValue;

    /// <inheritdoc/>
    internal override bool HasAcceptedLocalBase => _hasAcceptedLocalBase;

    /// <summary>Gets whether a source update may start now.</summary>
    private bool CanWriteSources => !IsDetached && !IsInitializingTargetNullValue && !_updatingSource && WritesSource;

    /// <inheritdoc/>
    internal override bool OwnsLocalProperty(DependencyProperty property) => ReferenceEquals(TargetProperty, property);

    /// <inheritdoc/>
    internal override void PrepareLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = false;
    }

    /// <inheritdoc/>
    internal override void AcceptLocalBase(object? value)
    {
        _localBaseValue = value;
        _hasAcceptedLocalBase = true;
    }

    /// <inheritdoc/>
    internal override void ValidateLocalTarget()
    {
        if (TargetProperty is { } property && !property.ReadOnly && property.GetMetadata(Target.GetType()) is not FrameworkPropertyMetadata { IsDataBindingAllowed: false })
        {
            return;
        }

        throw new ArgumentException("The target dependency property does not permit data binding.", "dp");
    }

    /// <inheritdoc/>
    internal override void InitializeLocalSource() => RefreshExpression();

    /// <inheritdoc/>
    internal override void ReleaseOwnedResources()
    {
        ClearValidationErrors();
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ReleaseChildrenAndObservers(ref failure);
        failure?.Throw();
    }

    /// <inheritdoc/>
    internal override Expression CopyForFreezable(DependencyObject target, DependencyProperty property) =>
        new MultiBindingExpression(target, property, ParentMultiBinding, false, _definitions);

    /// <summary>Releases the children, the target observation and the focus observation.</summary>
    /// <param name="failure">The first failure, which is kept when later releases fail too.</param>
    private void ReleaseChildrenAndObservers(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var targetSubscription = _targetSubscription;
        _targetSubscription = null;
        foreach (var child in _children)
        {
            try
            {
                child.Expression.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        ReleaseTargetSubscription(targetSubscription, ref failure);
        try
        {
            ReleaseLostFocus();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Stops observing the focus of an element target.</summary>
    private void ReleaseLostFocus()
    {
        if (Target is not FrameworkElement element)
        {
            return;
        }

        element.LostFocus -= TargetLostFocus;
    }
}
