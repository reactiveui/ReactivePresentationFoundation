// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Completes asynchronous source access on the target dispatcher.</content>
public sealed partial class BindingExpression
{
    /// <summary>Completes an asynchronous read in its originally requested transfer direction.</summary>
    private void TransferAsyncSourceCompletion()
    {
        // WPF also transfers asynchronous initial reads forward for OneWayToSource.
        TransferTargetValue(allowSourceOnly: true);
    }

    /// <summary>Completes an asynchronous setter using the ordinary dispatcher validation pipeline.</summary>
    /// <param name="value">The converted source proposal.</param>
    /// <param name="exception">The worker setter failure.</param>
    /// <param name="retransfer">Whether to re-read the accepted source value.</param>
    private void CompleteAsyncSourceUpdate(object? value, Exception? exception, bool retransfer)
    {
        if (IsDetached)
        {
            return;
        }

        _isDirty = false;
        if (exception is not null)
        {
            if (IsCriticalException(exception))
            {
                Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
            }

            PublishExceptionValidationError(exception, sourceWrite: true);
            _transferStatus = BindingStatus.UpdateSourceError;
            return;
        }

        Binding.NotifyDataTransfer(ParentBindingBase, Target, TargetProperty, source: true);
        if (retransfer)
        {
            _ = RetransferAfterSourceUpdate(true);
        }

        if (!CompleteSourceValidation(value))
        {
            return;
        }

        UpdateValidationError(null);
    }
}
