// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Data;

/// <summary>Weakly forwards one notification source without retaining the binding target.</summary>
internal sealed class ExpressionErrorsSubscription : IDisposable
{
    /// <summary>The subscription is active.</summary>
    private const int ActiveState = 0;

    /// <summary>The subscription is removing its event handler.</summary>
    private const int RetiringState = 1;

    /// <summary>The subscription has released its provider.</summary>
    private const int RetiredState = 2;

    /// <summary>Stores the weakly referenced binding expression.</summary>
    private readonly WeakReference<BindingExpressionBase> _owner;

    /// <summary>Stores the subscribed provider until event retirement succeeds.</summary>
    private INotifyDataErrorInfo? _source;

    /// <summary>Stores the event-retirement state: zero is active, one is retiring, and two is retired.</summary>
    private int _disposeState;

    /// <summary>Stores whether registration started and therefore requires a matching removal attempt.</summary>
    private bool _registrationStarted;

    /// <summary>Tracks an application-owned event add accessor that has not yet returned.</summary>
    private bool _registering;

    /// <summary>Initializes a new instance of the <see cref="ExpressionErrorsSubscription"/> class.</summary>
    /// <param name="owner">The binding expression receiving changes while alive.</param>
    /// <param name="source">The long-lived application error source.</param>
    /// <param name="propertyName">The property queried when errors change.</param>
    internal ExpressionErrorsSubscription(BindingExpressionBase owner, INotifyDataErrorInfo source, string propertyName)
    {
        _owner = new(owner);
        _source = source;
        PropertyName = propertyName;
    }

    /// <summary>Gets the application error source.</summary>
    public INotifyDataErrorInfo Source => _source ?? throw new ObjectDisposedException(nameof(ExpressionErrorsSubscription));

    /// <summary>Gets the property queried for current errors.</summary>
    public string PropertyName { get; }

    /// <summary>Gets whether the handler has already been removed.</summary>
    internal bool IsDisposed => System.Threading.Volatile.Read(ref _disposeState) == RetiredState;

    /// <inheritdoc/>
    public void Dispose()
    {
        if (System.Threading.Interlocked.CompareExchange(ref _disposeState, RetiringState, ActiveState) != ActiveState)
        {
            return;
        }

        if (_registering)
        {
            return;
        }

        RetireHandler();
    }

    /// <summary>Creates and tracks one fully initialized weak subscription before registration.</summary>
    /// <param name="owner">The binding expression receiving changes while alive.</param>
    /// <param name="source">The long-lived application error source.</param>
    /// <param name="propertyName">The property queried when errors change.</param>
    /// <returns>The unregistered subscription ready to publish into its owning slot.</returns>
    internal static ExpressionErrorsSubscription Create(BindingExpressionBase owner, INotifyDataErrorInfo source, string propertyName)
    {
        var subscription = new ExpressionErrorsSubscription(owner, source, propertyName);
        owner.TrackNotifyDataErrorSubscription(subscription);
        return subscription;
    }

    /// <summary>Replaces the subscription of one slot when its source identity changes.</summary>
    /// <param name="owner">The expression receiving changes while alive.</param>
    /// <param name="slot">The owned subscription slot.</param>
    /// <param name="source">The desired source.</param>
    /// <param name="propertyName">The property queried for errors.</param>
    internal static void Replace(BindingExpressionBase owner, ref ExpressionErrorsSubscription? slot, INotifyDataErrorInfo? source, string propertyName)
    {
        if (slot?.Matches(source, propertyName) == true || (slot is null && source is null))
        {
            return;
        }

        var previous = slot;
        slot = null;
        previous?.Dispose();
        if (source is null || owner.IsDetached)
        {
            return;
        }

        var replacement = Create(owner, source, propertyName);
        slot = replacement;
        try
        {
            replacement.Register();
        }
        catch (Exception registrationFailure)
        {
            if (ReferenceEquals(slot, replacement))
            {
                slot = null;
            }

            throw RetireFailed(replacement, registrationFailure);
        }
    }

    /// <summary>Reads one notification source with WPF-compatible concurrent-enumeration retries.</summary>
    /// <param name="source">The application error source.</param>
    /// <param name="propertyName">The requested property or empty entity-level name.</param>
    /// <param name="destination">The successful payload destination.</param>
    internal static void ReadErrors(INotifyDataErrorInfo source, string propertyName, List<object?> destination)
    {
        if (!source.HasErrors)
        {
            return;
        }

        const int retryCount = 3;
        for (var attempt = 0; attempt <= retryCount; attempt++)
        {
            try
            {
                var current = new List<object?>();
                if (source.GetErrors(propertyName) is { } reported)
                {
                    foreach (var error in reported)
                    {
                        current.Add(error);
                    }
                }

                destination.AddRange(current);
                return;
            }
            catch (InvalidOperationException) when (attempt < retryCount)
            {
            }
        }
    }

    /// <summary>Registers the handler after the owning slot can observe this subscription.</summary>
    internal void Register()
    {
        if (_registrationStarted)
        {
            return;
        }

        _registrationStarted = true;
        _registering = true;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            Source.ErrorsChanged += ErrorsChanged;
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        _registering = false;
        if (System.Threading.Volatile.Read(ref _disposeState) == RetiringState)
        {
            try
            {
                RetireHandler();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Checks whether this subscription already represents the requested source.</summary>
    /// <param name="source">The requested source.</param>
    /// <param name="propertyName">The requested property name.</param>
    /// <returns>Whether the identity and query match.</returns>
    internal bool Matches(INotifyDataErrorInfo? source, string propertyName) =>
        ReferenceEquals(_source, source) && PropertyName == propertyName;

    /// <summary>Retires a failed registration while retaining both application failures when cleanup also fails.</summary>
    /// <param name="subscription">The failed subscription.</param>
    /// <param name="registrationFailure">The original event-add failure.</param>
    /// <returns>The failure to throw.</returns>
    private static Exception RetireFailed(ExpressionErrorsSubscription subscription, Exception registrationFailure)
    {
        try
        {
            subscription.Dispose();
            return registrationFailure;
        }
        catch (Exception cleanupFailure)
        {
            return new AggregateException(registrationFailure, cleanupFailure);
        }
    }

    /// <summary>Removes the registered handler and releases the provider, allowing a failed removal to be retried.</summary>
    private void RetireHandler()
    {
        try
        {
            var source = _source!;
            if (_registrationStarted)
            {
                source.ErrorsChanged -= ErrorsChanged;
            }

            _source = null;
            System.Threading.Volatile.Write(ref _disposeState, RetiredState);
        }
        catch
        {
            System.Threading.Volatile.Write(ref _disposeState, ActiveState);
            throw;
        }
    }

    /// <summary>Forwards the event only while the weak binding owner remains alive.</summary>
    /// <param name="sender">The notification source.</param>
    /// <param name="args">The changed-error metadata.</param>
    private void ErrorsChanged(object? sender, DataErrorsChangedEventArgs args)
    {
        if (_owner.TryGetTarget(out var owner) && !owner.IsDetached)
        {
            owner.NotifyDataErrorsChanged();
            return;
        }

        Dispose();
    }
}
