// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Matches an exact request and actual storage receipt, never merely an active owner/property.</summary>
internal sealed class EnabledConstraintFrame
{
    /// <summary>Stores the request revision before forced admission.</summary>
    private readonly ulong _beforeRequest;

    /// <summary>Stores the source transition revision.</summary>
    private readonly ulong _transition;

    /// <summary>Checks the captured ownership route without callbacks.</summary>
    private readonly Func<bool> _routeCurrent;

    /// <summary>Records whether the exact accepting notification was claimed.</summary>
    private bool _notificationClaimed;

    /// <summary>Permanently records rejection of this frame.</summary>
    private bool _rejected;

    /// <summary>Initializes a new instance of the <see cref="EnabledConstraintFrame"/> class.</summary>
    /// <param name="state">The current callback-free enabled generations.</param>
    /// <param name="routeCurrent">Checks whether the captured route remains current.</param>
    internal EnabledConstraintFrame(EnabledConstraintState state, Func<bool> routeCurrent)
    {
        _beforeRequest = state.RequestVersion;
        ExpectedRequest = unchecked(_beforeRequest + 1);
        _transition = state.TransitionVersion;
        _routeCurrent = routeCurrent;
    }

    /// <summary>Gets the request revision expected from this forced coercion.</summary>
    internal ulong ExpectedRequest { get; }

    /// <summary>Gets or sets the actual storage acceptance revision.</summary>
    internal ulong? AcceptanceVersion { get; set; }

    /// <summary>Gets or sets the exact phase continuation query.</summary>
    internal Func<bool>? Continuation { get; set; }

    /// <summary>Gets or sets the exact accepting metadata delivery query.</summary>
    internal Func<bool>? IsDeliveringNotification { get; set; }

    /// <summary>Gets or sets whether inline descendant expansion succeeded.</summary>
    internal bool ExpansionSucceeded { get; set; }

    /// <summary>Gets whether the exact accepting notification was claimed.</summary>
    internal bool NotificationClaimed => _notificationClaimed;

    /// <summary>Queries exact accepted phase admission only while its private synchronous scope is alive.</summary>
    /// <returns>Whether the exact accepted phase can still expand descendants.</returns>
    internal bool CanContinue() => Continuation?.Invoke() == true;

    /// <summary>Checks request, acceptance, transition and route generations, permanently retaining rejection.</summary>
    /// <param name="state">The current callback-free enabled generations.</param>
    /// <returns>Whether this frame remains current.</returns>
    internal bool IsCurrent(EnabledConstraintState state)
    {
        if (_rejected)
        {
            return false;
        }

        var requestCurrent = AcceptanceVersion is { } accepted
            ? state.RequestVersion == ExpectedRequest && state.AcceptanceVersion == accepted
            : state.RequestVersion == _beforeRequest || state.RequestVersion == ExpectedRequest;
        if (requestCurrent && state.TransitionVersion == _transition && _routeCurrent())
        {
            return true;
        }

        _rejected = true;
        return false;
    }

    /// <summary>Claims only the actual metadata delivery for this exact accepted private phase.</summary>
    /// <returns>Whether this call claimed the exact forced notification.</returns>
    internal bool TryClaimNotification()
    {
        // Only WB's actual delivery of this exact accepted private phase can claim the frame.
        // Unlike continuation, this certificate stays true for historical delivery after source rejection.
        // A public effective callback nested before acceptance or during observers has its own phase.
        if (_notificationClaimed || IsDeliveringNotification?.Invoke() != true)
        {
            return false;
        }

        _notificationClaimed = true;
        return true;
    }
}
