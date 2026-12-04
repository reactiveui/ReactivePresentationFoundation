// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/Errors.cs.

using System.Runtime.InteropServices;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Maps the result codes of the AD RMS client to <see cref="RightsManagementException"/>.</summary>
internal static class DrmErrors
{
    /// <summary>Throws the exception for a failed result code and returns for a success code.</summary>
    /// <param name="hr">The result code. Negative values are failures.</param>
    /// <exception cref="RightsManagementException">The code is negative. The exception carries the failure code and, for codes that the enumeration defines, its message.</exception>
    internal static void ThrowOnErrorCode(int hr)
    {
        if (hr >= 0)
        {
            return;
        }

        var failureCode = (RightsManagementFailureCode)hr;
        var message = RightsManagementMessages.ForFailureCode(failureCode);
        if (message is not null)
        {
            throw new RightsManagementException(failureCode, message);
        }

        var inner = Marshal.GetExceptionForHR(hr) ?? new InvalidOperationException(RightsManagementMessages.GenericMessage) { HResult = hr };
        throw new RightsManagementException(RightsManagementMessages.GenericMessage, inner);
    }

    /// <summary>Tests whether a result code reports that an enumeration has no further entry.</summary>
    /// <param name="hr">The result code.</param>
    /// <returns><see langword="true"/> for <c>NoMoreData</c> and <c>QueryReportsNoResults</c>.</returns>
    internal static bool IsEndOfData(int hr) =>
        hr is (int)RightsManagementFailureCode.NoMoreData or (int)RightsManagementFailureCode.QueryReportsNoResults;
}
