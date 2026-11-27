// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Text;

namespace System.IO.Packaging;

/// <summary>Reads an http or https location with <see cref="HttpClient"/>, as the inner request of a pack request.</summary>
/// <remarks>
/// The method, the headers and the basic credentials are sent. The proxy, the cache policy and the default credentials are stored
/// only, because the shared client has no per-request equivalent.
/// </remarks>
internal sealed class HttpClientWebRequest : InnerWebRequest
{
    /// <summary>The client that every request shares.</summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler { UseCookies = false });

    /// <summary>Initializes a new instance of the <see cref="HttpClientWebRequest"/> class.</summary>
    /// <param name="requestUri">The http or https URI.</param>
    internal HttpClientWebRequest(Uri requestUri)
        : base(requestUri)
    {
    }

    /// <summary>Reads the response, and waits for the headers only.</summary>
    /// <returns>The response.</returns>
    /// <exception cref="WebException">The server answered with an error status, did not answer, or the request was aborted.</exception>
    public override WebResponse GetResponse()
    {
        using var source = CreateSource();
        try
        {
            using var message = CreateMessage();
            return Check(Client.Send(message, HttpCompletionOption.ResponseHeadersRead, source.Token));
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            throw Translate(exception);
        }
    }

    /// <summary>Reads the response without blocking, and waits for the headers only.</summary>
    /// <returns>The task of the response.</returns>
    /// <exception cref="WebException">The server answered with an error status, did not answer, or the request was aborted.</exception>
    public override async Task<WebResponse> GetResponseAsync()
    {
        using var source = CreateSource();
        try
        {
            using var message = CreateMessage();
            return Check(await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, source.Token).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            throw Translate(exception);
        }
    }

    /// <summary>Creates the source that is cancelled by <see cref="InnerWebRequest.Abort"/> or when the timeout ends.</summary>
    /// <returns>The source.</returns>
    private CancellationTokenSource CreateSource()
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(AbortSource.Token);
        if (Timeout != System.Threading.Timeout.Infinite)
        {
            source.CancelAfter(Timeout);
        }

        return source;
    }

    /// <summary>Creates the message with the method, the headers and the basic credentials.</summary>
    /// <returns>The message.</returns>
    private HttpRequestMessage CreateMessage()
    {
        var message = new HttpRequestMessage(new(Method), RequestUri);
        var headers = Headers;
        for (var index = 0; index < headers.Count; index++)
        {
            _ = message.Headers.TryAddWithoutValidation(headers.GetKey(index), headers.GetValues(index) ?? []);
        }

        if (Credentials?.GetCredential(RequestUri, "Basic") is { UserName.Length: > 0 } credential)
        {
            var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{credential.UserName}:{credential.Password}"));
            message.Headers.Authorization = new("Basic", token);
        }

        return message;
    }

    /// <summary>Wraps the response, and fails for an error status as WPF callers see it.</summary>
    /// <param name="response">The response of the client.</param>
    /// <returns>The wrapped response.</returns>
    /// <exception cref="WebException">The status is not a success.</exception>
    private HttpClientWebResponse Check(HttpResponseMessage response)
    {
        var wrapped = new HttpClientWebResponse(response, RequestUri);
        if (response.IsSuccessStatusCode)
        {
            return wrapped;
        }

        throw new WebException(
            $"The remote server returned an error: ({(int)response.StatusCode}) {response.ReasonPhrase}.",
            null,
            WebExceptionStatus.ProtocolError,
            wrapped);
    }

    /// <summary>Maps a failure of the client to the web exception that WPF callers see.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The web exception.</returns>
    private WebException Translate(Exception exception)
    {
        if (exception is not OperationCanceledException)
        {
            return new(exception.Message, exception, WebExceptionStatus.ConnectFailure, null);
        }

        var status = AbortSource.IsCancellationRequested ? WebExceptionStatus.RequestCanceled : WebExceptionStatus.Timeout;
        return new(exception.Message, exception, status, null);
    }
}
