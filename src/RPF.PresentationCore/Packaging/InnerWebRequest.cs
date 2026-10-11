// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;

namespace System.IO.Packaging;

/// <summary>Holds the settings that the inner requests of a pack request share, and the asynchronous pattern over their synchronous read.</summary>
/// <remarks>The inner requests replace HttpWebRequest and FileWebRequest, which come from the obsolete WebRequest.Create.</remarks>
internal abstract class InnerWebRequest : WebRequest, IDisposable
{
    /// <summary>The timeout that a new request starts with, in milliseconds.</summary>
    private const int DefaultTimeoutMilliseconds = 100_000;

    /// <summary>The length that a request without a body reports.</summary>
    private const long NoContentLength = -1;

    /// <summary>Initializes a new instance of the <see cref="InnerWebRequest"/> class.</summary>
    /// <param name="requestUri">The URI of the request.</param>
    protected InnerWebRequest(Uri requestUri) => RequestUri = requestUri;

    /// <summary>Gets or sets the cache policy, which the inner request stores.</summary>
    public override RequestCachePolicy? CachePolicy { get; set; }

    /// <summary>Gets or sets the name of the connection group, which the inner request stores.</summary>
    public override string? ConnectionGroupName { get; set; } = string.Empty;

    /// <summary>Gets or sets the length of the request body, which the inner request never sends.</summary>
    /// <exception cref="NotSupportedException">The value is set.</exception>
    public override long ContentLength
    {
        get => NoContentLength;
        set => throw new NotSupportedException();
    }

    /// <summary>Gets or sets the content type of the request.</summary>
    public override string? ContentType { get; set; }

    /// <summary>Gets or sets the credentials.</summary>
    public override ICredentials? Credentials { get; set; }

    /// <summary>Gets or sets the request headers.</summary>
    public override WebHeaderCollection Headers
    {
        get => field ??= [];
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    }

    /// <summary>Gets or sets the request method.</summary>
    public override string Method
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = WebRequestMethods.Http.Get;

    /// <summary>Gets or sets whether the request authenticates before it is challenged, which the inner request stores.</summary>
    public override bool PreAuthenticate { get; set; }

    /// <summary>Gets or sets the proxy, which the inner request stores.</summary>
    public override IWebProxy? Proxy { get; set; }

    /// <summary>Gets the URI of the request.</summary>
    public sealed override Uri RequestUri { get; }

    /// <summary>Gets or sets the time to wait for the response, in milliseconds.</summary>
    public override int Timeout
    {
        get;
        set
        {
            if (value != System.Threading.Timeout.Infinite)
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
            }

            field = value;
        }
    } = DefaultTimeoutMilliseconds;

    /// <summary>Gets or sets whether the default credentials are used, which the inner request stores.</summary>
    public override bool UseDefaultCredentials { get; set; }

    /// <summary>Gets the source that <see cref="Abort"/> cancels.</summary>
    protected CancellationTokenSource AbortSource { get; } = new();

    /// <summary>Cancels the request.</summary>
    public override void Abort() => AbortSource.Cancel();

    /// <summary>Releases the source that cancels the request.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Reads the response.</summary>
    /// <returns>The response.</returns>
    public abstract override WebResponse GetResponse();

    /// <summary>Starts reading the response and calls back when it is ready.</summary>
    /// <param name="callback">The method to call when the response is ready, or null.</param>
    /// <param name="state">The object that is passed to the callback.</param>
    /// <returns>The asynchronous result.</returns>
    public override IAsyncResult BeginGetResponse(AsyncCallback? callback, object? state)
    {
        var completion = new TaskCompletionSource<WebResponse>(state, TaskCreationOptions.RunContinuationsAsynchronously);
        _ = GetResponseAsync().ContinueWith(
            static (task, captured) =>
            {
                var (source, notify) = ((TaskCompletionSource<WebResponse>, AsyncCallback?))captured!;
                if (task.IsFaulted)
                {
                    source.SetException(task.Exception!.InnerExceptions);
                }
                else if (task.IsCanceled)
                {
                    source.SetCanceled();
                }
                else
                {
                    source.SetResult(task.Result);
                }

                notify?.Invoke(source.Task);
            },
            (completion, callback),
            TaskScheduler.Default);
        return completion.Task;
    }

    /// <summary>Waits for the response that <see cref="BeginGetResponse"/> started.</summary>
    /// <param name="asyncResult">The asynchronous result.</param>
    /// <returns>The response.</returns>
    public override WebResponse EndGetResponse(IAsyncResult asyncResult)
    {
        ArgumentNullException.ThrowIfNull(asyncResult);
        return ((Task<WebResponse>)asyncResult).GetAwaiter().GetResult();
    }

    /// <summary>Reads the response on a thread-pool thread.</summary>
    /// <returns>The task of the response.</returns>
    public override Task<WebResponse> GetResponseAsync() => Task.Run(GetResponse);

    /// <summary>Gets a stream to write the request body to, which the inner request does not accept.</summary>
    /// <returns>Never returns.</returns>
    /// <exception cref="NotSupportedException">Always thrown, because the inner request only reads.</exception>
    public override Stream GetRequestStream() => throw new NotSupportedException();

    /// <summary>Releases the source that cancels the request.</summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        AbortSource.Dispose();
    }
}
