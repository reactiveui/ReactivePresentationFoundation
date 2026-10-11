// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace RPF.Media.Decoder.Tests;

/// <summary>Serves one file over loopback http, optionally with range requests, a stall in the middle of the body, or no answer at all.</summary>
internal sealed class ClipServer : IDisposable
{
    /// <summary>The bytes sent before a stall.</summary>
    private const int BytesBeforeStall = 1000;

    /// <summary>The longest an unanswered request is held, in seconds.</summary>
    private const int HoldSeconds = 60;

    /// <summary>The start of the byte range in a Range header.</summary>
    private const string RangePrefix = "bytes=";

    /// <summary>The listener.</summary>
    private readonly HttpListener _listener = new();

    /// <summary>The file served.</summary>
    private readonly byte[] _content;

    /// <summary>The Range headers received, in order; an empty text stands for a request without one.</summary>
    private readonly ConcurrentQueue<string> _ranges = new();

    /// <summary>Ends held requests when the server stops.</summary>
    private readonly CancellationTokenSource _stop = new();

    /// <summary>The accept loop.</summary>
    private readonly Task _loop;

    /// <summary>Initializes a new instance of the <see cref="ClipServer"/> class.</summary>
    /// <param name="path">The file to serve.</param>
    /// <param name="acceptRanges">Whether the server honors range requests.</param>
    /// <param name="stallMilliseconds">The pause after the first bytes of every body, or zero.</param>
    /// <param name="holdRequests">Whether requests are accepted but never answered.</param>
    internal ClipServer(string path, bool acceptRanges, int stallMilliseconds = 0, bool holdRequests = false)
    {
        _content = File.ReadAllBytes(path);
        AcceptRanges = acceptRanges;
        StallMilliseconds = stallMilliseconds;
        HoldRequests = holdRequests;
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        Address = new($"http://127.0.0.1:{port}/clip");
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _listener.Start();
        _loop = Task.Run(Serve);
    }

    /// <summary>Gets the address of the file.</summary>
    internal Uri Address { get; }

    /// <summary>Gets the length of the file served.</summary>
    internal int Length => _content.Length;

    /// <summary>Gets the Range headers received so far.</summary>
    internal string[] Ranges => [.. _ranges];

    /// <summary>Gets a value indicating whether the server honors range requests.</summary>
    private bool AcceptRanges { get; }

    /// <summary>Gets the pause after the first bytes of every body.</summary>
    private int StallMilliseconds { get; }

    /// <summary>Gets a value indicating whether requests are never answered.</summary>
    private bool HoldRequests { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _stop.Cancel();
        _listener.Close();
        try
        {
            _ = _loop.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException)
        {
            // Closing the listener faults the accept loop.
        }

        _stop.Dispose();
    }

    /// <summary>Accepts requests until the listener closes.</summary>
    /// <returns>Completion of the loop.</returns>
    private async Task Serve()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception error) when (error is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => Answer(context));
        }
    }

    /// <summary>Answers one request.</summary>
    /// <param name="context">The request.</param>
    /// <returns>Completion of the answer.</returns>
    private async Task Answer(HttpListenerContext context)
    {
        try
        {
            if (context.Request.Url!.AbsolutePath != "/clip")
            {
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                context.Response.Close();
                return;
            }

            var header = context.Request.Headers.Get(nameof(HttpRequestHeader.Range)) ?? string.Empty;
            _ranges.Enqueue(header);
            if (HoldRequests)
            {
                await Task.Delay(TimeSpan.FromSeconds(HoldSeconds), _stop.Token);
                return;
            }

            await Send(context.Response, header);
        }
        catch (Exception error) when (error is HttpListenerException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The client went away or the server stopped.
        }
    }

    /// <summary>Writes the file or the requested part of it.</summary>
    /// <param name="response">The response.</param>
    /// <param name="header">The Range header, or empty.</param>
    /// <returns>Completion of the write.</returns>
    private async Task Send(HttpListenerResponse response, string header)
    {
        var start = 0;
        if (AcceptRanges)
        {
            response.AddHeader("Accept-Ranges", "bytes");
            if (header.StartsWith(RangePrefix, StringComparison.Ordinal))
            {
                start = int.Parse(header[RangePrefix.Length..].TrimEnd('-'), System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        if (start >= _content.Length)
        {
            response.StatusCode = (int)HttpStatusCode.RequestedRangeNotSatisfiable;
            response.Close();
            return;
        }

        var count = _content.Length - start;
        response.ContentLength64 = count;
        if (AcceptRanges && header.Length != 0)
        {
            response.StatusCode = (int)HttpStatusCode.PartialContent;
            response.AddHeader("Content-Range", $"bytes {start}-{_content.Length - 1}/{_content.Length}");
        }

        var first = StallMilliseconds > 0 ? Math.Min(BytesBeforeStall, count) : count;
        await response.OutputStream.WriteAsync(_content.AsMemory(start, first), _stop.Token);
        if (first < count)
        {
            await response.OutputStream.FlushAsync(_stop.Token);
            await Task.Delay(StallMilliseconds, _stop.Token);
            await response.OutputStream.WriteAsync(_content.AsMemory(start + first, count - first), _stop.Token);
        }

        response.Close();
    }
}
