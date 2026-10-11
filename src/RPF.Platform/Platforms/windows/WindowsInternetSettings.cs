// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AppModel/CookieHandler.cs and MS/internal/AppModel/DefaultCredentialsZonePolicy.cs.
using System.ComponentModel;
using RPF.Platform.Windows.Interop;
using RPF.Platform.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>Reads the user agent, the cookies and the security zones from the Internet settings of Windows: urlmon and WinInet, as WPF does.</summary>
internal sealed unsafe class WindowsInternetSettings : IInternetSettingsProvider
{
    /// <summary>The <c>INTERNET_COOKIE_EVALUATE_P3P</c> flag, which makes WinInet apply the privacy policy of the response.</summary>
    internal const uint EvaluateP3p = 0x40;

    /// <summary>The <c>COOKIE_STATE_REJECT</c> result of <c>InternetSetCookieEx</c>.</summary>
    internal const uint CookieStateReject = 5;

    /// <summary>The <c>ERROR_NO_MORE_ITEMS</c> error that <c>InternetGetCookieEx</c> sets when no cookie applies.</summary>
    internal const int ErrorNoMoreItems = 259;

    /// <summary>The <c>E_OUTOFMEMORY</c> HRESULT that <c>ObtainUserAgentString</c> returns for a buffer that is too small.</summary>
    internal const int OutOfMemory = unchecked((int)0x8007000E);

    /// <summary>The size of the first user agent buffer in bytes.</summary>
    private const int FirstUserAgentBytes = 256;

    /// <summary>The slot of <c>MapUrlToZone</c> in <c>IInternetSecurityManager</c>: after the three methods of <c>IUnknown</c>, <c>SetSecuritySite</c> and <c>GetSecuritySite</c>.</summary>
    private const int MapUrlToZoneSlot = 5;

    /// <summary>The zone that stands for an address that could not be mapped.</summary>
    private const int ZoneUnavailable = -1;

    /// <summary>The <c>CLSID_InternetSecurityManager</c> class.</summary>
    private static readonly Guid SecurityManagerClass = new("7b8a2d94-0ac9-11d1-896c-00c04fb6bfc4");

    /// <summary>The <c>IID_IInternetSecurityManager</c> interface.</summary>
    private static readonly Guid SecurityManagerInterface = new("79eac9ee-baf9-11ce-8c82-00aa004ba90b");

    /// <summary>Protects the lazily created user agent and security manager.</summary>
    private readonly Lock _gate = new();

    /// <summary>The user agent, read once.</summary>
    private string? _userAgent;

    /// <summary>Whether the user agent has been read.</summary>
    private bool _userAgentRead;

    /// <summary>The security manager, created on first use.</summary>
    private ComObject _securityManager;

    /// <summary>Whether creating the security manager has failed, so that it is not tried again.</summary>
    private bool _securityManagerFailed;

    /// <inheritdoc/>
    public string? UserAgent
    {
        get
        {
            lock (_gate)
            {
                if (!_userAgentRead)
                {
                    _userAgent = ReadUserAgent();
                    _userAgentRead = true;
                }

                return _userAgent;
            }
        }
    }

    /// <inheritdoc/>
    public string? GetCookie(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        uint size = 0;
        string url = uri.AbsoluteUri;
        if (UnsafeNativeMethods.InternetGetCookieEx(url, null, null, &size, 0, 0) == 0)
        {
            return NoCookieOrFailure(Marshal.GetLastPInvokeError());
        }

        var buffer = new char[checked((int)size + 1)];
        fixed (char* data = buffer)
        {
            size = (uint)buffer.Length;
            if (UnsafeNativeMethods.InternetGetCookieEx(url, null, data, &size, 0, 0) == 0)
            {
                return NoCookieOrFailure(Marshal.GetLastPInvokeError());
            }
        }

        return new string(buffer, 0, (int)Math.Min(size, (uint)buffer.Length)).TrimEnd('\0');
    }

    /// <inheritdoc/>
    public bool SetCookie(Uri uri, string cookieData, string? p3pHeader)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(cookieData);
        uint state = UnsafeNativeMethods.InternetSetCookieEx(uri.AbsoluteUri, null, cookieData, EvaluateP3p, p3pHeader);
        if (state == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return state != CookieStateReject;
    }

    /// <inheritdoc/>
    public int MapUrlToZone(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        lock (_gate)
        {
            if (_securityManager.IsNull && !_securityManagerFailed)
            {
                _securityManager = ShellCom.Create(SecurityManagerClass, SecurityManagerInterface);
                _securityManagerFailed = _securityManager.IsNull;
            }

            if (_securityManager.IsNull)
            {
                return ZoneUnavailable;
            }

            uint zone = 0;
            fixed (char* url = uri.AbsoluteUri)
            {
                int hr = ((delegate* unmanaged[MemberFunction]<nint, char*, uint*, uint, int>)_securityManager.Method(MapUrlToZoneSlot))(_securityManager.Handle, url, &zone, 0);
                return hr >= ComObject.Ok ? (int)zone : ZoneUnavailable;
            }
        }
    }

    /// <summary>Registers an instance of this provider for the web requests of the framework.</summary>
    internal static void Install() => InternetSettings.Provider = new WindowsInternetSettings();

    /// <summary>Converts the ANSI text that <c>ObtainUserAgentString</c> wrote.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="length">The number of bytes the call reported, including the terminator.</param>
    /// <returns>The text up to the terminator.</returns>
    internal static string DecodeUserAgent(ReadOnlySpan<byte> buffer, uint length)
    {
        var used = buffer[..(int)Math.Min(length, (uint)buffer.Length)];
        var end = used.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? used : used[..end]);
    }

    /// <summary>Turns the failure of a cookie read into a result, as <c>CookieHandler.GetCookie</c> does for a request.</summary>
    /// <param name="error">The last error of the call.</param>
    /// <returns>Null when no cookie applies.</returns>
    /// <exception cref="Win32Exception">The call failed for another reason.</exception>
    private static string? NoCookieOrFailure(int error) => error == ErrorNoMoreItems ? null : throw new Win32Exception(error);

    /// <summary>Asks urlmon for the user agent string, growing the buffer once if it was too small.</summary>
    /// <returns>The user agent, or null when urlmon has none.</returns>
    private static string? ReadUserAgent()
    {
        var buffer = new byte[FirstUserAgentBytes];
        uint size = (uint)buffer.Length;
        int hr;
        fixed (byte* data = buffer)
        {
            hr = UnsafeNativeMethods.ObtainUserAgentString(0, data, &size);
        }

        if (hr == OutOfMemory)
        {
            buffer = new byte[size];
            fixed (byte* data = buffer)
            {
                hr = UnsafeNativeMethods.ObtainUserAgentString(0, data, &size);
            }
        }

        return hr >= ComObject.Ok ? DecodeUserAgent(buffer, size) : null;
    }
}
