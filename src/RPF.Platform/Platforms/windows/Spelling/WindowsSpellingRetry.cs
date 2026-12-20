// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/MsSpellCheckLib/Utils/RetryHelper.cs.
namespace RPF.Platform.Windows.Spelling;

/// <summary>
/// The retry policy WPF puts around the calls of the Windows spell checking service (<c>RetryHelper</c>): a call is tried up to three times, and before each further attempt
/// the object that failed is created again. Only the failures that the runtime would raise as <see cref="COMException"/> or <see cref="UnauthorizedAccessException"/> are
/// retried; any other failure ends the call at once. RPF calls the service through function pointers, so the <c>HRESULT</c> is classified instead of an exception.
/// </summary>
internal static class WindowsSpellingRetry
{
    /// <summary>The number of times a call is tried (the default <c>retries</c> of <c>RetryHelper</c>).</summary>
    internal const int Attempts = 3;

    /// <summary>The <c>HRESULT</c> that reports a missing interface (<c>E_NOINTERFACE</c>), which the runtime raises as <see cref="InvalidCastException"/>.</summary>
    internal const int NoInterface = unchecked((int)0x80004002);

    /// <summary>The error information argument that makes the runtime ignore the <c>IErrorInfo</c> of the thread, so that the classification leaves it for others.</summary>
    private const nint IgnoreErrorInfo = -1;

    /// <summary>Checks whether a failed call is one that WPF retries: one that the runtime raises as <see cref="COMException"/> or <see cref="UnauthorizedAccessException"/>.</summary>
    /// <param name="hresult">The <c>HRESULT</c> of the call.</param>
    /// <returns>Whether the call failed with a transient failure.</returns>
    /// <remarks>
    /// The runtime maps the <c>HRESULT</c> to the exception that the runtime callable wrapper of WPF would throw; the exception is only made for a failed call, so a call that
    /// succeeds allocates nothing.
    /// </remarks>
    internal static bool IsTransient(int hresult) =>
        hresult < 0 && Marshal.GetExceptionForHR(hresult, IgnoreErrorInfo) is COMException or UnauthorizedAccessException;
}
