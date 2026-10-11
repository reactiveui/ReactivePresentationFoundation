// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs.
using System.ComponentModel;
using System.Windows.Controls;

namespace System.Windows.Data;

/// <content>Observes the <see cref="INotifyDataErrorInfo"/> errors of the source of each child.</content>
public sealed partial class MultiBindingExpression
{
    /// <summary>Owns the error observation of one child.</summary>
    internal sealed partial class MultiBindingChild
    {
        /// <summary>Stores the weak subscription to errors on the owner of the bound property.</summary>
        private ExpressionErrorsSubscription? _errorOwnerSubscription;

        /// <summary>Stores the weak subscription to entity-level errors on the bound value.</summary>
        private ExpressionErrorsSubscription? _errorValueSubscription;

        /// <summary>Coalesces foreign-thread error notifications into one dispatcher refresh.</summary>
        private int _errorsChangePending;

        /// <summary>Gets whether the errors of the source are read, which both the child and the multi-binding must allow as in WPF.</summary>
        private bool ValidatesOnNotifyDataErrors => _binding.ValidatesOnNotifyDataErrors && _parent.ParentMultiBinding.ValidatesOnNotifyDataErrors;

        /// <summary>Gets whether source changes reach the target, so that the errors of the source are observed and not read once.</summary>
        private bool ObservesSource =>
            !_oneTime && ResolveChildMode() is BindingMode.OneWay or BindingMode.TwoWay && _parent._mode is BindingMode.OneWay or BindingMode.TwoWay;

        /// <summary>Refreshes the errors of the child after its source raised a change event.</summary>
        internal void NotifyDataErrorsChanged()
        {
            if (_host.IsDetached || _parent.IsDetached)
            {
                return;
            }

            if (_host.Target.CheckAccess())
            {
                RefreshNotifyErrors();
            }
            else if (System.Threading.Interlocked.CompareExchange(ref _errorsChangePending, 1, 0) == 0)
            {
                _ = _host.Target.Dispatcher.BeginInvoke(RefreshQueuedErrors);
            }
        }

        /// <summary>Follows the current source item and value and publishes their errors on the target.</summary>
        private void RefreshNotifyErrors()
        {
            if (_host.IsDetached || _parent.IsDetached)
            {
                return;
            }

            var enabled = ValidatesOnNotifyDataErrors;
            var observes = enabled && ObservesSource;
            SyncSubscriptions(observes);
            if (_host.IsDetached)
            {
                return;
            }

            if (!enabled)
            {
                _host.UpdateNotifyValidationErrors(NotifyDataErrorValidationRule.Instance, []);
            }
            else if (TryCollectErrors(observes, out var errors))
            {
                // Without an INotifyDataErrorInfo source nothing is read and no list exists; an empty list literal here would create one.
                if (errors is null)
                {
                    _host.UpdateNotifyValidationErrors(NotifyDataErrorValidationRule.Instance, []);
                }
                else
                {
                    _host.UpdateNotifyValidationErrors(NotifyDataErrorValidationRule.Instance, errors);
                }
            }
        }

        /// <summary>Subscribes to the source item and its value, or drops the subscriptions.</summary>
        /// <param name="observes">Whether the source is observed.</param>
        private void SyncSubscriptions(bool observes)
        {
            var owner = observes ? _source.SourceItem as INotifyDataErrorInfo : null;
            var value = observes ? _source.Value as INotifyDataErrorInfo : null;
            if (ReferenceEquals(owner, value))
            {
                value = null;
            }

            ExpressionErrorsSubscription.Replace(_host, ref _errorOwnerSubscription, owner, _source.SourcePropertyName ?? string.Empty);
            ExpressionErrorsSubscription.Replace(_host, ref _errorValueSubscription, value, string.Empty);
        }

        /// <summary>Retires the error subscriptions.</summary>
        private void ReleaseNotifyErrors()
        {
            var owner = _errorOwnerSubscription;
            var value = _errorValueSubscription;
            _errorOwnerSubscription = null;
            _errorValueSubscription = null;
            try
            {
                owner?.Dispose();
            }
            finally
            {
                value?.Dispose();
            }
        }

        /// <summary>Runs one coalesced cross-thread refresh on the target dispatcher.</summary>
        private void RefreshQueuedErrors()
        {
            System.Threading.Volatile.Write(ref _errorsChangePending, 0);
            RefreshNotifyErrors();
        }

        /// <summary>Resolves the direction of this child, where Default follows the metadata of the target property.</summary>
        /// <returns>The resolved mode.</returns>
        private BindingMode ResolveChildMode()
    {
        if (_binding.Mode != BindingMode.Default)
        {
            return _binding.Mode;
        }

        var metadata = _host.TargetProperty?.GetMetadata(_host.Target.GetType()) as FrameworkPropertyMetadata;
        return metadata?.BindsTwoWayByDefault == true ? BindingMode.TwoWay : BindingMode.OneWay;
    }

        /// <summary>Collects the errors of the property of the source and of its value.</summary>
        /// <param name="observes">Whether the source is observed, as the caller decided once.</param>
        /// <param name="errors">The error contents, or null when no source reports errors.</param>
        /// <returns>Whether every query of the source succeeded; otherwise the earlier errors stay.</returns>
        private bool TryCollectErrors(bool observes, out List<object?>? errors)
        {
            errors = null;
            try
            {
                if (!observes)
                {
                    if (_source.SourceItem is INotifyDataErrorInfo source)
                    {
                        errors = [];
                        ExpressionErrorsSubscription.ReadErrors(source, _source.SourcePropertyName ?? string.Empty, errors);
                    }

                    return true;
                }

                if (_errorOwnerSubscription is { } owner)
                {
                    errors = [];
                    ExpressionErrorsSubscription.ReadErrors(owner.Source, owner.PropertyName, errors);
                    if (ReferenceEquals(owner.Source, _source.Value))
                    {
                        ExpressionErrorsSubscription.ReadErrors(owner.Source, string.Empty, errors);
                    }
                }

                if (_errorValueSubscription is { } value)
                {
                    errors ??= [];
                    ExpressionErrorsSubscription.ReadErrors(value.Source, value.PropertyName, errors);
                }

                return true;
            }
            catch (Exception exception) when (!BindingExpression.IsCriticalException(exception))
            {
                return false;
            }
        }
    }
}
