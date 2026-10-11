// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Preserves ordered callback failures for an embedded inline visual.</summary>
public partial class InlineUIContainer
{
    /// <summary>Runs a publication phase while retaining the first exact exception.</summary>
    /// <param name="action">The callback phase.</param>
    /// <param name="failure">The first failure from any committed phase.</param>
    private static void CaptureFailure(Action action, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
