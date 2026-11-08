// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>Loads color profiles from HTTP responses.</summary>
public partial class ColorContext
{
    /// <summary>The shared HTTP transport without automatic cookie storage.</summary>
    private static readonly HttpClient s_httpClient = new(new SocketsHttpHandler { UseCookies = false });

    /// <summary>Downloads and snapshots an HTTP color profile.</summary>
    /// <param name="uri">The original absolute profile URI.</param>
    /// <returns>The profile bytes exposed by WPF.</returns>
    private static byte[] LoadHttpProfile(Uri uri)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        HttpResponseMessage response;
        try
        {
            response = s_httpClient.Send(request, HttpCompletionOption.ResponseHeadersRead);
        }
        catch (HttpRequestException)
        {
            throw new FileNotFoundException($"Cannot find file '{uri.AbsolutePath}'.", uri.AbsolutePath);
        }

        using (response)
        {
            return ReadHttpResponse(response, uri);
        }
    }

    /// <summary>Reads the profile named by a successful HTTP response.</summary>
    /// <param name="response">The HTTP response.</param>
    /// <param name="uri">The original profile URI.</param>
    /// <returns>The profile bytes exposed by WPF.</returns>
    private static byte[] ReadHttpResponse(HttpResponseMessage response, Uri uri)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new FileNotFoundException($"Cannot find file '{uri.AbsolutePath}'.", uri.AbsolutePath);
        }

        using var stream = response.Content.ReadAsStream();
        return ReadStreamProfile(stream);
    }

    /// <summary>Reads the declared profile bytes without retaining trailing data.</summary>
    /// <param name="stream">The profile stream.</param>
    /// <returns>The profile snapshot.</returns>
    private static byte[] ReadStreamProfile(Stream stream)
    {
        const int EmptyProfileSize = 132;
        const int VersionOffset = 11;
        const byte EmptyVersion = 2;
        const int InvalidProfileHresult = unchecked((int)0x80070000);
        int first = stream.ReadByte();
        if (first < 0)
        {
            var empty = new byte[EmptyProfileSize];
            BinaryPrimitives.WriteUInt32BigEndian(empty, EmptyProfileSize);
            empty[VersionOffset] = EmptyVersion;
            BinaryPrimitives.WriteUInt32BigEndian(empty.AsSpan(SignatureOffset), ProfileSignature);
            return empty;
        }

        var header = new byte[HeaderSize];
        header[0] = (byte)first;
        try
        {
            stream.ReadExactly(header.AsSpan(1));
        }
        catch (EndOfStreamException)
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        if (BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(SignatureOffset)) != ProfileSignature)
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        uint declared = BinaryPrimitives.ReadUInt32BigEndian(header);
        if (declared < HeaderSize)
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        if (declared > MaximumProfileBytes)
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        var profile = new byte[(int)declared];
        header.CopyTo(profile, 0);
        try
        {
            stream.ReadExactly(profile.AsSpan(HeaderSize));
        }
        catch (EndOfStreamException)
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        const int TagCountSize = 4;
        const int TagEntrySize = 12;
        if (profile.Length < HeaderSize + TagCountSize ||
            BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(HeaderSize)) > (uint)((profile.Length - HeaderSize - TagCountSize) / TagEntrySize))
        {
            Marshal.ThrowExceptionForHR(InvalidProfileHresult);
        }

        return profile;
    }
}
