// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores actual library-owned expressions in the existing raw local dictionary.</summary>
public partial class DependencyObject
{
    /// <summary>Reads an installed local expression without resolving its source.</summary>
    /// <param name="property">The queried identity.</param>
    /// <returns>The actual owned expression, if present.</returns>
    internal Expression? GetLocalExpression(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        return ReadLocalExpression(property);
    }

    /// <summary>Reads an expression identity without evaluating values or entering dispatcher-affine operations.</summary>
    /// <param name="property">The queried identity.</param>
    /// <returns>The installed expression, if present.</returns>
    internal Expression? PeekLocalExpression(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return ReadLocalExpression(property);
    }

    /// <summary>Installs a pending identity before its source can invoke application code.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The callback-free candidate.</param>
    internal void AttachLocalExpression(DependencyProperty property, Expression expression)
    {
        VerifyAccess();
        if (!expression.UsesRawLocalStorage || !ReferenceEquals(expression.ExpressionTarget, this) || !expression.OwnsLocalProperty(property))
        {
            throw new ArgumentException("The expression was constructed for another local target or property.", nameof(expression));
        }

        using var phase = BeginValuePublication(property, LocalExpressionPublication);
        var source = CaptureCurrentValueSource();
        try
        {
            if (!TryPrepareLocalExpression(property, expression, phase, out var previousEffective))
            {
                ReleaseLocalExpression(expression);
                return;
            }

            var previous = ReadLocalExpression(property);
            (_localValues ??= [])[property] = expression;
            RetireCurrentValueSource(property, ExpressionValuePriority.Local, source);
            RebaseCurrentValueSource(property, ExpressionValuePriority.Local, source);
            InstallInitialPendingExpression(property, expression);
            UpdateCloneEntry(property);
            InvalidateOlderValuePublications(property, phase);
            ReleaseLocalExpression(previous);
            if (phase.IsCurrent(this, property) && IsLocalExpression(property, expression))
            {
                expression.InitializeLocalSource();
                CompleteInitialPendingExpression(property, expression, previousEffective);
            }
        }
        catch (Exception error)
        {
            HandleFailedLocalAttachment(property, expression, source, error);
        }
    }

    /// <summary>Clears only a real binding origin, leaving ordinary local assignments intact.</summary>
    /// <param name="property">The receiving identity.</param>
    internal void ClearLocalExpression(DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        VerifyAccess();
        if (ReadLocalExpression(property) is not { } expression)
        {
            return;
        }

        using var phase = BeginValuePublication(property);
        var source = CaptureCurrentValueSource();
        VerifyMutationAccess();
        if (!phase.IsCurrent(this, property) || !IsLocalExpression(property, expression))
        {
            return;
        }

        _ = _localValues!.Remove(property);
        RetireCurrentValueSource(property, ExpressionValuePriority.Local, source);
        RebaseCurrentValueSource(property, ExpressionValuePriority.Local, source);
        UpdateCloneEntry(property);
        InvalidateOlderValuePublications(property, phase);
        InvalidateInheritedValueRequest(property);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        TryReleaseLocalExpression(expression, ref failure);
        if (phase.IsCurrent(this, property))
        {
            TryRefreshLocalExpression(property, phase, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Retires the public disposal extension without restoring a retired prior expression.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The expected current expression.</param>
    internal void DisposeLocalExpression(DependencyProperty property, Expression expression)
    {
        VerifyAccess();
        using var phase = BeginValuePublication(property);
        var source = CaptureCurrentValueSource();
        VerifyMutationAccess();
        if (!phase.IsCurrent(this, property))
        {
            return;
        }

        var removed = CollapseLocalExpression(property, expression, source, phase);
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        TryReleaseLocalExpression(expression, ref failure);
        if (removed && phase.IsCurrent(this, property))
        {
            TryRefreshLocalExpression(property, phase, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Validates an ordinary local request before a higher layer retires an external expression.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The requested value.</param>
    internal void ValidateLocalValueRequest(DependencyProperty dependencyProperty, object? value)
    {
        VerifyMutationAccess();
        if (!dependencyProperty.IsValidType(value))
        {
            throw new ArgumentException(InvalidValueMessage);
        }

        ValidateChildAccess(value);
        ValidateRequestedValue(dependencyProperty, value);
    }

    /// <summary>Commits a local request whose type, child affinity, and registered validator have already accepted it.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The accepted value.</param>
    internal void SetValidatedLocalValue(DependencyProperty dependencyProperty, object? value)
    {
        SetAdmittedValue(dependencyProperty, value, false);
    }

    /// <summary>Claims retirement before any resource release can reenter.</summary>
    /// <param name="expression">The captured old owner, if any.</param>
    private static void ReleaseLocalExpression(Expression? expression)
    {
        if (expression?.DetachExpression() != true)
        {
            return;
        }

        expression.ReleaseOwnedResources();
    }

    /// <summary>Finishes a captured release while preserving an earlier failure.</summary>
    /// <param name="expression">The captured owner.</param>
    /// <param name="failure">The original or first cleanup error.</param>
    private static void TryReleaseLocalExpression(Expression? expression, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            ReleaseLocalExpression(expression);
        }
        catch (Exception error)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Retains a rejected writable path or retires an ordinary failed attachment.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The candidate whose initialization failed.</param>
    /// <param name="source">The captured modifier authority.</param>
    /// <param name="error">The original initialization failure.</param>
    private void HandleFailedLocalAttachment(DependencyProperty property, Expression expression, in CurrentValueSourceStamp source, Exception error)
    {
        var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        if (expression.RetainsFailedLocalAttachment && IsLocalExpression(property, expression))
        {
            original.Throw();
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
        using var cleanup = BeginValuePublication(property);
        var removed = CollapseLocalExpression(property, expression, source, cleanup);
        TryReleaseLocalExpression(expression, ref failure);
        if (removed && cleanup.IsCurrent(this, property))
        {
            TryRefreshLocalExpression(property, cleanup, ref failure);
        }

        original.Throw();
    }

    /// <summary>Prepares the provisional raw winner under the original admission authority.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The inert candidate.</param>
    /// <param name="phase">The exact admission phase.</param>
    /// <param name="previous">The actual effective history captured before pending source installation.</param>
    /// <returns>Whether every application callout preserved this attempt.</returns>
    private bool TryPrepareLocalExpression(DependencyProperty property, Expression expression, ValuePublicationPhase phase, out object? previous)
    {
        previous = null;
        VerifyMutationAccess();
        if (!phase.IsCurrent(this, property))
        {
            return false;
        }

        expression.ValidateLocalTarget();
        if (!phase.IsCurrent(this, property))
        {
            return false;
        }

        if (expression.UsesInitialPendingDefault)
        {
            previous = ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
            var fallback = expression.UsesInitialMetadataDefault
                ? property.GetMetadata(GetType()).ResolveDefault(this, property)
                : ResolveFallbackValue(property);
            if (IsSealed || !phase.IsCurrent(this, property))
            {
                return false;
            }

            expression.PrepareLocalBase(fallback);
            return true;
        }

        InitializeStorage(property, phase: phase);
        if (!phase.IsCurrent(this, property))
        {
            return false;
        }

        previous = ReadPublicationPreviousValue(property, ReadCurrentAssignmentPreviousValue(property));
        if (!phase.IsCurrent(this, property))
        {
            return false;
        }

        var provisional = ResolveValue(property);
        if (!phase.IsCurrent(this, property))
        {
            return false;
        }

        expression.PrepareLocalBase(ApplyCurrentValue(property, provisional));
        return true;
    }

    /// <summary>Checks raw identity, owner, property and lifetime without application callbacks.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The expected owner.</param>
    /// <returns>Whether the raw slot still belongs to this expression.</returns>
    private bool IsLocalExpression(DependencyProperty property, Expression expression) =>
        ReferenceEquals(ReadLocalExpression(property), expression);

    /// <summary>Recognizes only an installed library-owned generic expression.</summary>
    /// <param name="property">The raw property identity.</param>
    /// <returns>The current expression, if present.</returns>
    private Expression? ReadLocalExpression(DependencyProperty property) =>
        _localValues?.GetValueOrDefault(property) is Expression expression && IsLocalExpressionValue(property, expression)
            ? expression
            : null;

    /// <summary>Checks a value already read from the raw slot without looking it up again.</summary>
    /// <param name="property">The slot identity.</param>
    /// <param name="expression">The slot value.</param>
    /// <returns>Whether its library-owned identity matches this slot.</returns>
    private bool IsLocalExpressionValue(DependencyProperty property, Expression expression) =>
        expression.UsesRawLocalStorage && (!expression.IsDetached || TryReadAcceptedExpressionBase(property, expression, out _)) && ReferenceEquals(expression.ExpressionTarget, this) &&
        expression.OwnsLocalProperty(property);

    /// <summary>Projects the local uncoerced winner while raw APIs keep the expression identity.</summary>
    /// <param name="property">The requested identity.</param>
    /// <param name="value">The selected scalar base.</param>
    /// <returns>Whether a local source is present.</returns>
    private bool TryGetLocalBaseValue(DependencyProperty property, out object? value)
        => TryGetLocalBaseValue(property, out value, out _);

    /// <summary>Resolves one actual local slot while preserving its expression identity across application callbacks.</summary>
    /// <param name="property">The requested identity.</param>
    /// <param name="value">The selected scalar base.</param>
    /// <param name="isExpression">Whether the selected value belongs to the captured local expression.</param>
    /// <returns>Whether that captured local source supplies a base value.</returns>
    private bool TryGetLocalBaseValue(DependencyProperty property, out object? value, out bool isExpression)
    {
        isExpression = false;
        if (!TryGetLayerValue(_localValues, property, out value))
        {
            return false;
        }

        if (value is not Expression expression || !IsLocalExpressionValue(property, expression))
        {
            return true;
        }

        isExpression = true;
        return TryReadCapturedExpressionBase(property, expression, out value);
    }

    /// <summary>Accepts only a markup value which is already the exact installed owner.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="value">The proposed local assignment.</param>
    /// <returns>Whether no second assignment is necessary.</returns>
    private bool TryAcceptLocalExpression(DependencyProperty property, object? value)
    {
        if (value is not Expression expression || !expression.UsesRawLocalStorage)
        {
            return false;
        }

        if (IsLocalExpression(property, expression))
        {
            return true;
        }

        if (expression.TryAttachTarget(this, property))
        {
            AttachLocalExpression(property, expression);
            return true;
        }

        throw new ArgumentException("The expression is not the current binding for this target and property.", nameof(value));
    }

    /// <summary>Preserves only a base that really crossed an accepted transfer boundary.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="expression">The expected owner.</param>
    /// <param name="source">The captured modifier authority.</param>
    /// <param name="phase">The cleanup's own phase.</param>
    /// <returns>Whether a pending raw origin was removed and needs effective refresh.</returns>
    private bool CollapseLocalExpression(DependencyProperty property, Expression expression, in CurrentValueSourceStamp source, ValuePublicationPhase phase)
    {
        if (!IsLocalExpression(property, expression))
        {
            return false;
        }

        if (expression.HasAcceptedLocalBase)
        {
            _localValues![property] = expression.LocalBaseValue;
            UpdateCloneEntry(property);
            InvalidateOlderValuePublications(property, phase);
            return false;
        }

        _ = _localValues!.Remove(property);
        RetireCurrentValueSource(property, ExpressionValuePriority.Local, source);
        RebaseCurrentValueSource(property, ExpressionValuePriority.Local, source);
        UpdateCloneEntry(property);
        InvalidateOlderValuePublications(property, phase);
        return true;
    }

    /// <summary>Refreshes a removed pending origin without replacing the original failure.</summary>
    /// <param name="property">The receiving identity.</param>
    /// <param name="phase">The exact cleanup authority.</param>
    /// <param name="failure">The original or first cleanup error.</param>
    /// <param name="previous">The old unresolved reference before source removal.</param>
    private void TryRefreshLocalExpression(
        DependencyProperty property,
        ValuePublicationPhase phase,
        ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure,
        DeferredPropertyValue? previous = null)
    {
        try
        {
            RefreshEffectiveValue(property, phase, previous);
        }
        catch (Exception error)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }
    }

    /// <summary>Validates and assigns an authorized local value.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    /// <param name="value">The requested value.</param>
    private void SetLocalValue(DependencyProperty dependencyProperty, object? value)
    {
        if (TryAcceptLocalExpression(dependencyProperty, value))
        {
            VerifyMutationAccess();
            return;
        }

        if (TrySetCurrentLocalExpression(dependencyProperty, value))
        {
            return;
        }

        ValidateLocalValueRequest(dependencyProperty, value);
        SetValidatedLocalValue(dependencyProperty, value);
    }

    /// <summary>Routes an ordinary target proposal through the current layer while its raw source-writing expression remains attached.</summary>
    /// <param name="property">The writable local identity.</param>
    /// <param name="value">The proposed scalar value.</param>
    /// <returns>Whether an installed source-writing expression accepted the current-value route.</returns>
    private bool TrySetCurrentLocalExpression(DependencyProperty property, object? value)
    {
        if (value is Expression)
        {
            return false;
        }

        VerifyMutationAccess();
        if (ReadLocalExpression(property) is not { PreservesLocalIdentityUnderCurrentValue: true })
        {
            return false;
        }

        SetCurrentValue(property, value);
        return true;
    }

    /// <summary>Clears an authorized local assignment.</summary>
    /// <param name="dependencyProperty">The property identity.</param>
    private void ClearLocalValue(DependencyProperty dependencyProperty)
    {
        VerifyMutationAccess();
        if (TryClearRetainedBoundaryValue(dependencyProperty))
        {
            return;
        }

        var previous = ReadCurrentValueModifier(dependencyProperty)?.Deferred is { Factory: not null } deferred ? deferred.Reference : null;
        var source = CaptureCurrentValueSource();
        var retired = ReadLocalExpression(dependencyProperty);
        using var localPhase = retired is null ? null : BeginValuePublication(dependencyProperty);
        var removed = _localValues?.Remove(dependencyProperty) == true;
        if (!removed && ReadCurrentValueModifier(dependencyProperty) is null)
        {
            RecoerceClearedInheritedAlias(dependencyProperty);
            return;
        }

        RetireCurrentValueSource(dependencyProperty, ExpressionValuePriority.Local, source);
        InvalidateOlderValuePublications(dependencyProperty, localPhase);
        InvalidateExpressionValueRequest(dependencyProperty, ExpressionValuePriority.Local);
        InvalidateInheritedValueRequest(dependencyProperty);
        if (retired is null)
        {
            RefreshEffectiveValue(dependencyProperty, previous: previous);
            return;
        }

        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        TryReleaseLocalExpression(retired, ref failure);
        TryRefreshLocalExpression(dependencyProperty, localPhase!, ref failure, previous);
        failure?.Throw();
    }

    /// <summary>Reevaluates a metadata-coerced inherited alias even when native element storage retained no local modifier.</summary>
    /// <param name="property">The cleared identity.</param>
    private void RecoerceClearedInheritedAlias(DependencyProperty property)
    {
        if (PreservesInheritedModifiers || !UsesIndirectInheritedStorage(property) ||
            ReadStoredBaseValueSource(property) != BaseValueSourceInternal.Inherited ||
            property.GetMetadata(GetType()).CoerceValueCallback is null)
        {
            return;
        }

        SetAdmittedValue(property, null, current: true, recoerce: true);
    }
}
