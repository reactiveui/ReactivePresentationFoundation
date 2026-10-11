// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Owns weak entity-level notification validation.</content>
public partial class BindingGroup
{
    /// <summary>Reads entity-level error payloads while containing provider failures.</summary>
    /// <param name="source">The provider to query.</param>
    /// <returns>The payloads, or null when the provider failed.</returns>
    private static List<object?>? ReadNotifyErrorPayloads(INotifyDataErrorInfo source)
    {
        var payloads = new List<object?>();
        try
        {
            if (!source.HasErrors || source.GetErrors(string.Empty) is not { } errors)
            {
                return payloads;
            }

            foreach (var error in errors)
            {
                payloads.Add(error);
            }
        }
        catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
        {
            return null;
        }

        return payloads;
    }

    /// <summary>Reconciles entity-level error subscriptions against the current item set.</summary>
    private void ReconcileNotifyDataErrorSubscriptions() => ReconcileNotifyDataErrorSubscriptions(GetItems());

    /// <summary>Reconciles entity-level error subscriptions against a supplied item snapshot.</summary>
    /// <param name="items">The current source item snapshot.</param>
    private void ReconcileNotifyDataErrorSubscriptions(List<object> items)
    {
        var desired = new HashSet<INotifyDataErrorInfo>(ReferenceEqualityComparer.Instance);
        if (_validatesOnNotifyDataError && Owner is not null)
        {
            foreach (var item in items)
            {
                if (item is INotifyDataErrorInfo notifyDataError)
                {
                    _ = desired.Add(notifyDataError);
                }
            }
        }

        foreach (var source in CopyNotifySources())
        {
            if (!desired.Contains(source))
            {
                RemoveNotifySource(source);
            }
        }

        foreach (var source in desired)
        {
            AddNotifySource(source);
        }
    }

    /// <summary>Forwards one weakly observed error change onto the owner dispatcher.</summary>
    /// <param name="source">The changed error source.</param>
    private void OnNotifyDataErrorsChanged(INotifyDataErrorInfo source)
    {
        if (!_notifyErrors.ContainsKey(source))
        {
            return;
        }

        if (Owner is not { } owner || owner.CheckAccess())
        {
            RefreshNotifyDataErrors(source);
            return;
        }

        if (System.Threading.Interlocked.CompareExchange(ref _notifyRefreshPending, 1, 0) != 0)
        {
            return;
        }

        _ = owner.Dispatcher.BeginInvoke(RefreshQueuedNotifyDataErrors);
    }

    /// <summary>Refreshes every current entity error source after a coalesced cross-thread change.</summary>
    private void RefreshQueuedNotifyDataErrors()
    {
        System.Threading.Volatile.Write(ref _notifyRefreshPending, 0);
        foreach (var source in CopyNotifySources())
        {
            RefreshNotifyDataErrors(source);
        }
    }

    /// <summary>Adds and registers one weak notification source if it is not already present.</summary>
    /// <param name="source">The entity-level error source.</param>
    private void AddNotifySource(INotifyDataErrorInfo source)
    {
        if (_notifyErrors.ContainsKey(source))
        {
            return;
        }

        var subscription = NotifyDataErrorSubscription.Create(this, source);
        _notifyErrors.Add(source, new(subscription));
        try
        {
            subscription.Register();
        }
        catch
        {
            _ = _notifyErrors.Remove(source);
            subscription.Dispose();
            throw;
        }

        RefreshNotifyDataErrors(source);
    }

    /// <summary>Removes one weak notification source and all of its published errors.</summary>
    /// <param name="source">The departing entity-level error source.</param>
    private void RemoveNotifySource(INotifyDataErrorInfo source)
    {
        if (!_notifyErrors.TryGetValue(source, out var state))
        {
            return;
        }

        state.Subscription.Dispose();
        foreach (var error in state.Errors.ToArray())
        {
            RemoveGroupError(error);
        }

        _ = _notifyErrors.Remove(source);
    }

    /// <summary>Copies notification source keys without allocating a LINQ iterator.</summary>
    /// <returns>A stable source snapshot.</returns>
    private List<INotifyDataErrorInfo> CopyNotifySources()
    {
        var sources = new List<INotifyDataErrorInfo>(_notifyErrors.Count);
        sources.AddRange(_notifyErrors.Keys);

        return sources;
    }

    /// <summary>Replaces one item's entity-level error set.</summary>
    /// <param name="source">The notification source to query.</param>
    private void RefreshNotifyDataErrors(INotifyDataErrorInfo source)
    {
        if (!_notifyErrors.TryGetValue(source, out var state))
        {
            return;
        }

        var payloads = ReadNotifyErrorPayloads(source);
        if (payloads is null)
        {
            return;
        }

        var replacement = CreateNotifyValidationErrors(state.Errors, payloads);
        foreach (var error in replacement)
        {
            if (!state.Errors.Contains(error))
            {
                AddGroupError(error);
            }
        }

        foreach (var error in state.Errors)
        {
            if (!replacement.Contains(error))
            {
                RemoveGroupError(error);
            }
        }

        state.Errors.Clear();
        state.Errors.AddRange(replacement);
    }

    /// <summary>Creates validation errors while preserving matching published instances.</summary>
    /// <param name="previous">The previously published errors.</param>
    /// <param name="payloads">The current provider payloads.</param>
    /// <returns>The replacement error list.</returns>
    private List<ValidationError> CreateNotifyValidationErrors(List<ValidationError> previous, List<object?> payloads)
    {
        var replacement = new List<ValidationError>(payloads.Count);
        foreach (var payload in payloads)
        {
            ValidationError? match = null;
            foreach (var error in previous)
            {
                if (Equals(error.ErrorContent, payload))
                {
                    match = error;
                    break;
                }
            }

            replacement.Add(match ?? new(NotifyDataErrorValidationRule.Instance, this, payload, null));
        }

        return replacement;
    }
}
