// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the WinInet and urlmon calls that read the Internet settings of the user; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Reads the cookies that apply to an address.</summary>
    /// <param name="url">The address.</param>
    /// <param name="name">The name of one cookie, or null for all of them.</param>
    /// <param name="data">Receives the cookie data as UTF-16, or null to ask for the size.</param>
    /// <param name="size">The size of the buffer in characters on input, the size needed or used on output.</param>
    /// <param name="flags">The <c>INTERNET_COOKIE_*</c> flags.</param>
    /// <param name="reserved">Reserved; zero.</param>
    /// <returns>Nonzero on success; on failure the last error says why.</returns>
    [LibraryImport("wininet.dll", EntryPoint = "InternetGetCookieExW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int InternetGetCookieEx(string url, string? name, char* data, uint* size, uint flags, nint reserved);

    /// <summary>Stores a cookie for an address.</summary>
    /// <param name="url">The address.</param>
    /// <param name="name">The name of the cookie, or null when the data holds name and value.</param>
    /// <param name="data">The cookie data.</param>
    /// <param name="flags">The <c>INTERNET_COOKIE_*</c> flags.</param>
    /// <param name="policyHeader">The P3P header of the response, or null.</param>
    /// <returns>The <c>COOKIE_STATE_*</c> value, or zero on failure, in which case the last error says why.</returns>
    [LibraryImport("wininet.dll", EntryPoint = "InternetSetCookieExW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint InternetSetCookieEx(string url, string? name, string data, uint flags, string? policyHeader);

    /// <summary>Gets the user agent string that Internet Explorer and the system send.</summary>
    /// <param name="option">The <c>UAS_*</c> option; zero is the default.</param>
    /// <param name="userAgent">Receives the string as ANSI, or null to ask for the size.</param>
    /// <param name="size">The size of the buffer in bytes on input, the size needed or used on output.</param>
    /// <returns>An HRESULT; <c>E_OUTOFMEMORY</c> when the buffer is too small.</returns>
    [LibraryImport("urlmon.dll", EntryPoint = "ObtainUserAgentString")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ObtainUserAgentString(uint option, byte* userAgent, uint* size);
}
