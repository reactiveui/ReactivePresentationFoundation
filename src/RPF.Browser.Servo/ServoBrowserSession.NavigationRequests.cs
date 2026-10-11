// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides managed access to the optional native navigation and resize operations.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>Loads a native document with independently owned POST bytes.</summary>
    /// <param name="uri">The absolute destination URI.</param>
    /// <param name="postData">The request body bytes.</param>
    /// <param name="headers">The optional additional HTTP headers.</param>
    public unsafe void Load(Uri uri, ReadOnlyMemory<byte> postData, string? headers)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri || uri.OriginalString.Contains('\0'))
        {
            throw new ArgumentException("An absolute URI without NUL characters is required.", nameof(uri));
        }

        VerifyAvailable();
        var uriBytes = new UTF8Encoding(false, true).GetBytes(uri.AbsoluteUri);
        var headerBytes = new UTF8Encoding(false, true).GetBytes(headers ?? string.Empty);
        fixed (byte* uriPointer = uriBytes)
        {
            fixed (byte* headerPointer = headerBytes)
            {
                fixed (byte* bodyPointer = postData.Span)
                {
                    ThrowIfFailed(NativeMethods.LoadRequest(
                        _handle,
                        uriPointer,
                        (nuint)uriBytes.Length,
                        headerPointer,
                        (nuint)headerBytes.Length,
                        bodyPointer,
                        (nuint)postData.Length));
                }
            }
        }

        InvalidateScripts();
        _properties.SetValue(RequestedUriProperty, uri);
    }

    /// <summary>Loads a URI with additional native request headers.</summary>
    /// <param name="uri">The absolute destination URI.</param>
    /// <param name="headers">HTTP header lines separated by CRLF.</param>
    public unsafe void Load(Uri uri, string headers)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(headers);
        if (!uri.IsAbsoluteUri || uri.OriginalString.Contains('\0'))
        {
            throw new ArgumentException("An absolute URI without NUL characters is required.", nameof(uri));
        }

        VerifyAvailable();
        var uriBytes = new UTF8Encoding(false, true).GetBytes(uri.AbsoluteUri);
        var headerBytes = new UTF8Encoding(false, true).GetBytes(headers);
        fixed (byte* uriPointer = uriBytes)
        {
            fixed (byte* headerPointer = headerBytes)
            {
                ThrowIfFailed(NativeMethods.LoadHeaders(_handle, uriPointer, (nuint)uriBytes.Length, headerPointer, (nuint)headerBytes.Length));
            }
        }

        InvalidateScripts();
        _properties.SetValue(RequestedUriProperty, uri);
    }

    /// <summary>Reloads the current native document with an optional cache bypass.</summary>
    /// <param name="noCache">Whether to bypass cached network responses.</param>
    public void Reload(bool noCache)
    {
        if (!noCache)
        {
            Reload();
            return;
        }

        VerifyAvailable();
        ThrowIfFailed(NativeMethods.ReloadNoCache(_handle));
        InvalidateScripts();
    }

    /// <summary>Enables frontend policy handling when the engine supports it.</summary>
    internal void EnableNavigationPolicy()
    {
        VerifyAvailable();
        var status = NativeMethods.NavigationEnable(_handle);
        if (status == MissingExportStatus)
        {
            return;
        }

        ThrowIfFailed(status);
    }

    /// <summary>Drains engine notices after pumping; null indicates an older engine.</summary>
    /// <returns>The ordered notices, or null when the optional engine API is absent.</returns>
    internal unsafe List<(uint Kind, ulong Id, string Text)>? ReadNavigationNotices()
    {
        VerifyAvailable();
        var notices = new List<(uint Kind, ulong Id, string Text)>();
        while (true)
        {
            var status = NativeMethods.NavigationNext(_handle, out var kind, out var id, null, 0, out var required);
            if (status == MissingExportStatus)
            {
                return null;
            }

            ThrowIfFailed(status);
            if (kind == 0)
            {
                return notices;
            }

            if (required > MaximumErrorBytes)
            {
                throw new InvalidDataException("The native navigation notice exceeds the allowed size.");
            }

            var bytes = new byte[Math.Max((int)required, 1)];
            fixed (byte* pointer = bytes)
            {
                ThrowIfFailed(NativeMethods.NavigationNext(_handle, out var copiedKind, out var copiedId, pointer, (nuint)bytes.Length, out var copiedLength));
                if (copiedKind != kind || copiedId != id || copiedLength != required)
                {
                    throw new InvalidDataException("The native navigation notice changed while being copied.");
                }
            }

            notices.Add((kind, id, new UTF8Encoding(false, true).GetString(bytes, 0, (int)required)));
        }
    }

    /// <summary>Settles a native request after frontend policy handlers return.</summary>
    /// <param name="id">The held native request identifier.</param>
    /// <param name="allow">Whether the engine may navigate.</param>
    internal void RespondToNavigation(ulong id, bool allow)
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.NavigationRespond(_handle, id, allow ? 1U : 0U));
    }
}
