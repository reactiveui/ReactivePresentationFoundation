// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Finishes independent committed-content notifications before rethrowing the first failure.</summary>
public partial class TextBlock
{
    /// <summary>Runs one notification without preventing later committed-content phases from executing.</summary>
    /// <param name="notification">The next notification phase.</param>
    /// <param name="failure">The first original notification failure.</param>
    private static void InvokeInlineNotification(Action notification, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            notification();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
