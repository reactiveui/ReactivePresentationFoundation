// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Engine;

/// <summary>Implements the native Servo adapter state.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Executes the LoadRequest operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "url">The url argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <param name = "headers">The headers argument.</param>
    /// <param name = "headers_length">The headers_length argument.</param>
    /// <param name = "body">The body argument.</param>
    /// <param name = "body_length">The body_length argument.</param>
    /// <returns>The native operation status.</returns>
    internal static int LoadRequest(
        ulong handle,
        byte* url,
        nuint length,
        byte* headers,
        nuint headers_length,
        byte* body,
        nuint body_length) => Boundary(() => WithSession(
        handle,
        s =>
    {
        var address = String(url, length);
        if (headers_length > HeaderBufferLimit || body_length > (nuint)nint.MaxValue || (headers is null && headers_length != 0) || (body is null && body_length != 0))
        {
            throw Fail(ExtensionInvalidArgument, "Invalid navigation buffers");
        }

        _ = Extension(s.Api.LoadRequest, "rpf_servo_engine_load_request");
        var request = new PendingRequest
        {
            Url = address,
            Headers = CopyBytes(headers, headers_length),
            Body = CopyBytes(body, body_length),
            BodyPresent = true
        };
        s.SetPendingUrl(null);
        s.SetPendingHeaders(null);
        if (!s.Inbox.InitialReady)
        {
            s.PendingNavigation = request;
            return 0;
        }

        s.PendingNavigation = null;
        SubmitRequest(s, request);
        return 0;
    }));

    /// <summary>Copies and submits a correlated browsing-context navigation.</summary>
    /// <param name="handle">The owner-thread session.</param>
    /// <param name="input">The borrowed request buffers.</param>
    /// <returns>The bridge operation status.</returns>
    internal static int LoadTargetNavigation(ulong handle, TargetNavigationInput input) => Boundary(() => WithSession(handle, s =>
    {
        var url = input.Url;
        var url_length = input.UrlLength;
        var target = input.Target;
        var target_length = input.TargetLength;
        var headers = input.Headers;
        var headers_length = input.HeadersLength;
        var body = input.Body;
        var body_length = input.BodyLength;
        var body_present = input.BodyPresent;
        var request_id = input.RequestId;
        var address = String(url, url_length);
        var destination = String(target, target_length);
        if (request_id == 0
            || body_present > 1
            || (body_present == 0 && body_length != 0)
            || headers_length > HeaderBufferLimit
            || body_length > (nuint)nint.MaxValue
            || (headers is null && headers_length != 0)
            || (body is null && body_length != 0))
        {
            throw Fail(ExtensionInvalidArgument, "Invalid target navigation buffers or request identifier");
        }

        _ = Extension(s.Api.LoadTargetNavigation, "rpf_servo_engine_load_target_navigation");
        var request = new PendingRequest
        {
            Url = address,
            Target = destination,
            Headers = CopyBytes(headers, headers_length),
            Body = CopyBytes(body, body_length),
            BodyPresent = body_present != 0,
            RequestId = request_id
        };
        s.SetPendingUrl(null);
        s.SetPendingHeaders(null);
        if (!s.Inbox.InitialReady)
        {
            s.PendingNavigation = request;
            return 0;
        }

        s.PendingNavigation = null;
        SubmitRequest(s, request);
        return 0;
    }));

    /// <summary>Executes the LoadHeaders operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "url">The url argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <param name = "headers">The headers argument.</param>
    /// <param name = "headers_length">The headers_length argument.</param>
    /// <returns>The native operation status.</returns>
    internal static int LoadHeaders(
        ulong handle,
        byte* url,
        nuint length,
        byte* headers,
        nuint headers_length) => Boundary(() => WithSession(
        handle,
        s =>
    {
        var address = String(url, length);
        s.PendingNavigation = null;
        if (headers_length > HeaderBufferLimit || (headers is null && headers_length != 0))
        {
            throw Fail(ExtensionInvalidArgument, "Invalid header buffer");
        }

        var call = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, byte*, nuint, int>)Extension(s.Api.LoadHeaders, "rpf_servo_engine_load_headers");
        if (!s.Inbox.InitialReady)
        {
            s.SetPendingUrl(address);
            s.SetPendingHeaders(CopyBytes(headers, headers_length));
            return 0;
        }

        s.SetPendingUrl(null);
        s.SetPendingHeaders(null);
        fixed (byte* u = address)
        {
            EngineStatus(
                call(
                s.View,
                u,
                (nuint)address.Length - 1,
                headers,
                headers_length),
                "header navigation");
        }

        return 0;
    }));

    /// <summary>Executes the ReloadNoCache operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <returns>The native operation status.</returns>
    internal static int ReloadNoCache(ulong handle) => Boundary(() => WithSession(
        handle,
        static s =>
    {
        if (s.Api.ReloadNavigation != 0)
        {
            EngineStatus(((delegate* unmanaged[Cdecl]<nint, uint, int>)s.Api.ReloadNavigation)(s.View, 1), "cache bypass reload");
            return 0;
        }

        var call = (delegate* unmanaged[Cdecl]<nint, int>)Extension(s.Api.ReloadNoCache, "rpf_servo_engine_reload_no_cache");
        EngineStatus(call(s.View), "cache bypass reload");
        return 0;
    }));

    /// <summary>Executes the SubmitRequest operation.</summary>
    /// <param name = "s">The s argument.</param>
    /// <param name = "request">The request argument.</param>
    private static void SubmitRequest(Session s, PendingRequest request)
    {
        if (request.Target is { } target)
        {
            var call = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, byte*, nuint, byte*, nuint, byte*, nuint, uint, ulong, int>)
                Extension(s.Api.LoadTargetNavigation, "rpf_servo_engine_load_target_navigation");
            fixed (byte* u = request.Url, t = target, h = request.Headers, b = request.Body)
            {
                EngineStatus(
                    call(
                    s.View,
                    u,
                    (nuint)request.Url.Length - 1,
                    t,
                    (nuint)target.Length - 1,
                    h,
                    (nuint)request.Headers.Length,
                    b,
                    (nuint)request.Body.Length,
                    request.BodyPresent ? 1U : 0U,
                    request.RequestId),
                    "target navigation");
            }

            return;
        }

        var post = (delegate* unmanaged[Cdecl]<nint, byte*, nuint, byte*, nuint, byte*, nuint, int>)Extension(s.Api.LoadRequest, "rpf_servo_engine_load_request");
        fixed (byte* u = request.Url, h = request.Headers, b = request.Body)
        {
            EngineStatus(
                post(
                s.View,
                u,
                (nuint)request.Url.Length - 1,
                h,
                (nuint)request.Headers.Length,
                b,
                (nuint)request.Body.Length),
                "POST navigation");
        }
    }

    /// <summary>Executes the CopyBytes operation.</summary>
    /// <param name = "bytes">The bytes argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    private static byte[] CopyBytes(byte* bytes, nuint length)
    {
        if (length == 0)
        {
            return[];
        }

        if (length > (nuint)Array.MaxLength)
        {
            throw new InvalidOperationException("Navigation buffer exceeds managed storage capacity");
        }

        return new ReadOnlySpan<byte>(bytes, checked((int)length)).ToArray();
    }

    /// <summary>Implements the native PendingRequest adapter state.</summary>
    internal sealed class PendingRequest
    {
        /// <summary>Gets or sets the Url value.</summary>
        internal required byte[] Url { get; init; }

        /// <summary>Gets or sets the Headers value.</summary>
        internal required byte[] Headers { get; init; }

        /// <summary>Gets or sets the Body value.</summary>
        internal required byte[] Body { get; init; }

        /// <summary>Gets or sets the Target value.</summary>
        internal byte[]? Target { get; init; }

        /// <summary>Gets or sets the BodyPresent value.</summary>
        internal bool BodyPresent { get; init; }

        /// <summary>Gets or sets the RequestId value.</summary>
        internal ulong RequestId { get; init; }
    }
}
