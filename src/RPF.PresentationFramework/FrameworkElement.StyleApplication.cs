// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <content>Preserves style application failure and request authority through restoration.</content>
public partial class FrameworkElement
{
    /// <summary>Restores only the current failed request while preserving its original failure.</summary>
    /// <param name="previous">The previous style.</param>
    /// <param name="wasLocal">Whether the previous style was local.</param>
    /// <param name="request">The failed request revision.</param>
    /// <param name="failure">The original or first failure.</param>
    private void RestoreFailedStyle(object? previous, bool wasLocal, ulong request, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            if (request == _styleRequest)
            {
                RestoreStyle(previous, wasLocal, request);
            }
            else
            {
                RefreshResources();
            }
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Separates admitted style retirement failures from rejected application failures.</summary>
    private sealed class StyleApplication
    {
        /// <summary>Gets or sets the first error from releasing the previous style's observations.</summary>
        internal Runtime.ExceptionServices.ExceptionDispatchInfo? RetirementFailure { get; set; }
    }
}
