// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace HttpResourceDictionarySourceOracle;

/// <summary>Serves dictionary test responses on an ephemeral IPv4 loopback port.</summary>
internal sealed class DictionaryServer : IAsyncDisposable
{
    /// <summary>The presentation namespace declaration.</summary>
    private const string Presentation = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The XAML namespace declaration.</summary>
    private const string Xaml = "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    /// <summary>The resource dictionary type name.</summary>
    private const string DictionaryName = "ResourceDictionary";

    /// <summary>The HTTP header reader buffer size.</summary>
    private const int ReaderBufferSize = 1024;

    /// <summary>The listener for this test.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>The listener lifetime.</summary>
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>The response worker.</summary>
    private readonly Task _worker;

    /// <summary>Initializes a new instance of the <see cref="DictionaryServer"/> class.</summary>
    internal DictionaryServer()
    {
        _listener.Start();
        BaseUri = new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");
        _worker = Task.Run(ServeAsync);
    }

    /// <summary>Gets the origin of this server.</summary>
    internal Uri BaseUri { get; }

    /// <summary>Gets received paths in arrival order.</summary>
    internal ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>Gets or sets the root type served for document entry points.</summary>
    internal string RootMode { get; set; } = "normal";

    /// <summary>Gets or sets the resource source used by the root markup.</summary>
    internal string RootSource { get; set; } = "../dict/ok.bin";

    /// <summary>Gets equivalent root markup for this test's entry point.</summary>
    internal string RootMarkup
    {
        get
        {
            string root = RootMode switch { "document" => "FixedDocument", "page" => "FixedPage", _ => DictionaryName };
            string property = root == DictionaryName ? "MergedDictionaries" : "Resources";
            string resource = $"<ResourceDictionary Source='{RootSource}'/>";
            if (root != DictionaryName)
            {
                resource = $"<ResourceDictionary><ResourceDictionary.MergedDictionaries>{resource}</ResourceDictionary.MergedDictionaries></ResourceDictionary>";
            }

            return $"<{root} {Presentation}><{root}.{property}>{resource}</{root}.{property}></{root}>";
        }
    }

    /// <summary>Stops this test's server.</summary>
    /// <returns>The disposal task.</returns>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        _listener.Dispose();
        try
        {
            await _worker;
        }
        catch (OperationCanceledException)
        {
        }

        _cancellation.Dispose();
    }

    /// <summary>Accepts deterministic one-request connections.</summary>
    /// <returns>The server lifetime task.</returns>
    private async Task ServeAsync()
    {
        while (!_cancellation.IsCancellationRequested)
        {
            using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, ReaderBufferSize, true);
            string path = (await reader.ReadLineAsync(_cancellation.Token))!.Split(' ')[1];
            Requests.Enqueue(path);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the request before returning a response.
            }

            (string status, string mime, string body, string extra) = Response(path);
            byte[] payload = Encoding.UTF8.GetBytes(body);
            string mimeHeader = path.StartsWith("/dict/no-type.", StringComparison.Ordinal) ? string.Empty : $"Content-Type: {mime}\r\n";
            byte[] headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{mimeHeader}Content-Length: {payload.Length}\r\n{extra}Connection: close\r\n\r\n");
            await stream.WriteAsync(headers, _cancellation.Token);
            await stream.WriteAsync(payload, _cancellation.Token);
        }
    }

    /// <summary>Maps test routes to exact HTTP response data.</summary>
    /// <param name="path">The request path.</param>
    /// <returns>Status, MIME type, body and extra headers.</returns>
    private (string Status, string Mime, string Body, string Extra) Response(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        string mime = name switch
        {
            "upper" => "APPLICATION/XAML+XML",
            "charset" => "application/xaml+xml; charset=utf-8",
            "mixed" => "Application/Xaml+Xml; Charset=UTF-8",
            "plain" => "text/plain",
            "plain-charset" => "text/plain; charset=utf-8",
            "octet" => "application/octet-stream",
            "json" => "application/json",
            "xps" => "application/vnd.ms-package.xps-resourcedictionary+xml",
            "xps-charset" => "application/vnd.ms-package.xps-resourcedictionary+xml; charset=utf-8",
            "baml" => "application/baml+xml",
            "no-type" or "empty-type" => string.Empty,
            _ => "application/xaml+xml",
        };
        string status = name switch
        {
            "missing" => "404 Not Found", "failure" => "500 Internal Server Error", "empty" => "204 No Content", "redirect" => "302 Found", _ => "200 OK",
        };
        string extra = name == "redirect" ? "Location: /target/final.xaml\r\n" : string.Empty;
        string custom = name == "policy"
            ? "<local:PolicyProbe x:Key='custom' xmlns:local='clr-namespace:HttpResourceDictionarySourceOracle;assembly=HttpResourceDictionarySourceOracle'/>"
            : string.Empty;
        string body = $"<ResourceDictionary {Presentation} {Xaml}><SolidColorBrush x:Key='loaded' Color='Red'/>{custom}</ResourceDictionary>";
        if (name is "final" or "policy-parent")
        {
            string nestedSource = name == "final" ? "child.xaml" : "policy.xaml";
            string nested = $"<ResourceDictionary Source='{nestedSource}'/>";
            body = $"<ResourceDictionary {Presentation}><ResourceDictionary.MergedDictionaries>{nested}</ResourceDictionary.MergedDictionaries></ResourceDictionary>";
        }

        body = name switch
        {
            "root" => RootMarkup,
            "navigation-policy" => $"<ResourceDictionary {Presentation} {Xaml}><Grid x:Key='navigation'><MediaElement/></Grid></ResourceDictionary>",
            "empty" => string.Empty,
            "wrong-root" => $"<FixedPage {Presentation}/>",
            "malformed" => "<ResourceDictionary",
            _ => body,
        };
        return (status, mime, body, extra);
    }
}
