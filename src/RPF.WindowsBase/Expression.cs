// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains an expression's target identity and owner-thread attachment lifetime.</summary>
[System.ComponentModel.TypeConverter(typeof(ExpressionConverter))]
public class Expression
{
    /// <summary>Identifies the latest owner-thread value request without allocating request tokens.</summary>
    private ulong _valueRequestVersion;

    /// <summary>Identifies higher-priority effective writes made during callback-capable scope capture.</summary>
    private ulong _effectiveValueRevision;

    /// <summary>Tracks a newer higher-priority effective value without discarding this expression's base value.</summary>
    private bool _effectiveValueInvalidated;

    /// <summary>Initializes a new instance of the <see cref="Expression"/> class.</summary>
    /// <param name="target">The owner of the expression's effective value.</param>
    internal Expression(DependencyObject target) => ExpressionTarget = target;

    /// <summary>Initializes a new instance of the <see cref="Expression"/> class.</summary>
    /// <remarks>The inert expression acquires its identity on assignment.</remarks>
    internal Expression() => ExpressionTarget = null!;

    /// <summary>Gets the owner whose dispatcher controls the expression.</summary>
    internal DependencyObject ExpressionTarget { get; private set; }

    /// <summary>Gets whether the expression accepts the unresolved value sentinel.</summary>
    internal virtual bool AllowsUnsetBase => false;

    /// <summary>Gets whether an unresolved local result selects metadata default instead of lower layers.</summary>
    internal virtual bool UnsetUsesDefault => false;

    /// <summary>Gets whether a newly attached expression selects an uncoerced fresh fallback until its first transfer completes.</summary>
    internal virtual bool UsesInitialPendingDefault => false;

    /// <summary>Gets whether the pending initial value comes from target metadata rather than a lower layer.</summary>
    internal virtual bool UsesInitialMetadataDefault => false;

    /// <summary>Gets whether a rejected source accessor keeps its newly attached expression identity.</summary>
    internal virtual bool RetainsFailedLocalAttachment => false;

    /// <summary>Gets whether a current target proposal leaves this expression visible to raw local APIs.</summary>
    internal virtual bool PreservesLocalIdentityUnderCurrentValue => false;

    /// <summary>Gets whether the expression has retired its owned subscriptions.</summary>
    internal bool IsDetached { get; private set; }

    /// <summary>Gets whether this library-owned expression uses the raw local slot protocol.</summary>
    internal virtual bool UsesRawLocalStorage => false;

    /// <summary>Gets the provisional or accepted uncoerced local winner.</summary>
    internal virtual object? LocalBaseValue => null;

    /// <summary>Gets whether a real source transfer reached its raw acceptance boundary.</summary>
    internal virtual bool HasAcceptedLocalBase => false;

    /// <summary>Claims the one attachment allowed for a deferred expression.</summary>
    /// <param name="target">The receiving owner.</param>
    /// <param name="property">The receiving property.</param>
    /// <returns>Whether this expression supports deferred attachment.</returns>
    internal virtual bool TryAttachTarget(DependencyObject target, DependencyProperty property) => false;

    /// <summary>Records the owner after a deferred expression has validated its attachment.</summary>
    /// <param name="target">The receiving owner.</param>
    internal void SetExpressionTarget(DependencyObject target) => ExpressionTarget = target;

    /// <summary>Checks the immutable property identity without application callbacks.</summary>
    /// <param name="property">The proposed local identity.</param>
    /// <returns>Whether this expression was constructed for that identity.</returns>
    internal virtual bool OwnsLocalProperty(DependencyProperty property) => false;

    /// <summary>Records a provisional raw winner before the pending slot is published.</summary>
    /// <param name="value">The uncoerced winner captured under admission authority.</param>
    internal virtual void PrepareLocalBase(object? value) { }

    /// <summary>Records a validated source base at the callback-free raw boundary.</summary>
    /// <param name="value">The newly accepted uncoerced value.</param>
    internal virtual void AcceptLocalBase(object? value) { }

    /// <summary>Processes a prepared target proposal before its effective value is committed.</summary>
    /// <param name="value">The proposed effective value.</param>
    /// <param name="publicationIdentity">The exact target publication identity.</param>
    /// <returns>An optional scope lasting through publication.</returns>
    internal virtual IDisposable? BeginPreparedTargetPublication(object? value, object publicationIdentity) => null;

    /// <summary>Prepares a pending expression value and its previous effective history for invalidation.</summary>
    /// <param name="value">The prepared raw value, if one is required.</param>
    /// <param name="previous">The effective value captured before preparation callbacks.</param>
    /// <returns>Whether invalidation should publish the prepared value.</returns>
    internal virtual bool TryPrepareTargetInvalidation(out object? value, out object? previous)
    {
        value = null;
        previous = null;
        return false;
    }

    /// <summary>Scopes invalidation of a pending target value.</summary>
    /// <param name="publicationIdentity">The exact invalidation publication.</param>
    /// <param name="prepared">Whether a value was prepared before callbacks reentered.</param>
    /// <returns>The optional expression-owned scope.</returns>
    internal virtual IDisposable? BeginTargetInvalidation(object publicationIdentity, bool prepared) => null;

    /// <summary>Completes a successful target invalidation.</summary>
    internal virtual void CompleteTargetInvalidation() { }

    /// <summary>Validates library-specific target metadata within the admission phase.</summary>
    internal virtual void ValidateLocalTarget() { }

    /// <summary>Starts application source work only after this expression owns its local slot.</summary>
    internal virtual void InitializeLocalSource() { }

    /// <summary>Releases expression-owned resources after its detached lifetime has been claimed.</summary>
    internal virtual void ReleaseOwnedResources() { }

    /// <summary>Refreshes a volatile expression immediately before its effective value is read.</summary>
    /// <remarks>The default expression has no read-time work.</remarks>
    internal virtual void RefreshValueBeforeRead() { }

    /// <summary>Creates an independently owned expression for a cloned Freezable property.</summary>
    /// <param name="target">The clone receiving the expression.</param>
    /// <param name="property">The cloned property identity.</param>
    /// <returns>The independently owned expression copy.</returns>
    internal virtual Expression CopyForFreezable(DependencyObject target, DependencyProperty property) =>
        throw new InvalidOperationException("This expression does not support Freezable cloning.");

    /// <summary>Begins a newer owned value request.</summary>
    /// <returns>The version checked after application callbacks.</returns>
    internal ulong BeginValueRequest()
    {
        _effectiveValueInvalidated = false;
        _valueRequestVersion++;
        return _valueRequestVersion;
    }

    /// <summary>Starts source work while retaining a higher-priority write made during scope capture.</summary>
    /// <param name="capturedEffectiveRevision">The effective-write revision observed before callbacks.</param>
    /// <returns>The new source request identity.</returns>
    internal ulong BeginValueRequest(ulong capturedEffectiveRevision)
    {
        var preserveEffectiveWrite = _effectiveValueRevision != capturedEffectiveRevision;
        var request = BeginValueRequest();
        _effectiveValueInvalidated = preserveEffectiveWrite;
        return request;
    }

    /// <summary>Observes request authority without superseding an active publication on cache hits.</summary>
    /// <returns>The value request and effective-write revisions.</returns>
    internal (ulong ValueRequest, ulong EffectiveRevision) CaptureValueRequestState() => (_valueRequestVersion, _effectiveValueRevision);

    /// <summary>Invalidates an older request when an accepted higher-priority target write occurs.</summary>
    internal void InvalidateValueRequest()
    {
        _valueRequestVersion++;
    }

    /// <summary>Preserves the owned base value while superseding an older effective publication.</summary>
    internal void InvalidateEffectiveValueRequest()
    {
        _effectiveValueInvalidated = true;
        _effectiveValueRevision++;
    }

    /// <summary>Checks both attachment lifetime and the latest value request.</summary>
    /// <param name="version">The captured request version.</param>
    /// <returns>Whether this request may still publish.</returns>
    internal bool IsValueRequestCurrent(ulong version) => !IsDetached && _valueRequestVersion == version;

    /// <summary>Checks whether both base and effective publication still belong to the request.</summary>
    /// <param name="version">The captured base request.</param>
    /// <returns>Whether the effective publication remains current.</returns>
    internal bool IsValuePublicationCurrent(ulong version) => IsValueRequestCurrent(version) && !_effectiveValueInvalidated;

    /// <summary>Reevaluates the current base after a higher-priority layer was cleared.</summary>
    internal void RestartEffectiveValueRequest() => _effectiveValueInvalidated = false;

    /// <summary>Claims the single owner-thread retirement of an expression.</summary>
    /// <returns>Whether the caller must release the expression's owned state.</returns>
    internal bool DetachExpression()
    {
        ExpressionTarget.VerifyAccess();
        if (IsDetached)
        {
            return false;
        }

        IsDetached = true;
        return true;
    }
}
