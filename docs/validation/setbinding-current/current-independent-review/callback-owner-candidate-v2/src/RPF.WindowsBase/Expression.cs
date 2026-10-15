// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains an expression's target identity and owner-thread attachment lifetime.</summary>
public class Expression
{
    /// <summary>Identifies the latest owner-thread value request without allocating request tokens.</summary>
    private ulong _valueRequestVersion;

    /// <summary>Tracks a newer higher-priority effective value without discarding this expression's base value.</summary>
    private bool _effectiveValueInvalidated;

    /// <summary>Initializes a new instance of the <see cref="Expression"/> class.</summary>
    /// <param name="target">The owner of the expression's effective value.</param>
    internal Expression(DependencyObject target) => ExpressionTarget = target;

    /// <summary>Gets the owner whose dispatcher controls the expression.</summary>
    internal DependencyObject ExpressionTarget { get; }

    /// <summary>Gets whether the expression has retired its owned subscriptions.</summary>
    internal bool IsDetached { get; private set; }

    /// <summary>Begins a newer owned value request.</summary>
    /// <returns>The version checked after application callbacks.</returns>
    internal ulong BeginValueRequest()
    {
        _effectiveValueInvalidated = false;
        _valueRequestVersion++;
        return _valueRequestVersion;
    }

    /// <summary>Invalidates an older request when an accepted higher-priority target write occurs.</summary>
    internal void InvalidateValueRequest()
    {
        _valueRequestVersion++;
    }

    /// <summary>Preserves the owned base value while superseding an older effective publication.</summary>
    internal void InvalidateEffectiveValueRequest() => _effectiveValueInvalidated = true;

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
