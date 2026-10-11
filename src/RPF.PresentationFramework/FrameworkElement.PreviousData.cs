// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace System.Windows;

/// <summary>Publishes data context changes to attached previous-data bindings.</summary>
public partial class FrameworkElement
{
    /// <summary>Stores bindings that selected this element as their previous-data context.</summary>
    private EventHandler? _previousDataContextChanged;

    /// <summary>Notifies bindings observing this element as a previous-data context.</summary>
    internal event EventHandler? PreviousDataContextChanged
    {
        add
        {
            VerifyAccess();
            InitializeInheritedObservationStorage(DataContextProperty);
            _previousDataContextChanged += value;
        }

        remove
        {
            VerifyAccess();
            _previousDataContextChanged -= value;
        }
    }

    /// <summary>Notifies previous-data observers and other data context dependents.</summary>
    /// <param name="args">The committed old and new effective values.</param>
    private void NotifyDataContextChanged(DependencyPropertyChangedEventArgs args)
    {
        ExceptionDispatchInfo? failure = null;
        NotifyPreviousDataContextChanged(ref failure);
        try
        {
            if (!ReferenceEquals(args.NewValue, Controls.ContentControl.DisconnectedItem))
            {
                _dataContextChanged?.Invoke(this, args);
            }

            RefreshDataContextDependents();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Delivers the committed context to all attached bindings before surfacing a callback exception.</summary>
    /// <param name="failure">The first observer failure.</param>
    private void NotifyPreviousDataContextChanged(ref ExceptionDispatchInfo? failure)
    {
        foreach (var observer in Delegate.EnumerateInvocationList(_previousDataContextChanged))
        {
            try
            {
                observer(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
    }
}
