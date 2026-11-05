// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace HttpResourceDictionaryRpf;

/// <summary>Serves finite HTTP responses on a test-owned ephemeral IPv4 loopback port.</summary>
internal sealed class DictionaryServer : IAsyncDisposable
{
    /// <summary>The presentation XML namespace.</summary>
    internal const string Presentation = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The key XML namespace.</summary>
    private const string Xaml = "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    /// <summary>The dictionary element name.</summary>
    private const string DictionaryName = "ResourceDictionary";

    /// <summary>The bounded header reader's buffer size.</summary>
    private const int ReaderBufferSize = 1024;

    /// <summary>The maximum request-header count.</summary>
    private const int MaximumHeaderCount = 64;

    /// <summary>The listener owned by this fixture.</summary>
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    /// <summary>The listener and request timeout.</summary>
    private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(30));

    /// <summary>The response worker, awaited during cleanup.</summary>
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

    /// <summary>Gets paths received in arrival order.</summary>
    internal ConcurrentQueue<string> Requests { get; } = new();

    /// <summary>Gets or sets the public load entry point being exercised.</summary>
    internal string RootMode { get; set; } = "normal";

    /// <summary>Gets or sets the relative source declared by the root markup.</summary>
    internal string RootSource { get; set; } = "../dict/ok.bin";

    /// <summary>Gets equivalent markup for dictionary, document and page entry points.</summary>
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

    /// <summary>Stops accepts and reads and observes the response worker before releasing its token source.</summary>
    /// <returns>The disposal task.</returns>
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        _listener.Dispose();
        try
        {
            await _worker;
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
        {
        }

        _cancellation.Dispose();
    }

    /// <summary>Creates a dictionary declaring one relative merged source.</summary>
    /// <param name="source">The child source.</param>
    /// <returns>The root dictionary markup.</returns>
    private static string NestedDictionary(string source) =>
        $"<ResourceDictionary {Presentation}><ResourceDictionary.MergedDictionaries>" +
        $"<ResourceDictionary Source='{source}'/></ResourceDictionary.MergedDictionaries></ResourceDictionary>";

    /// <summary>Accepts one request per connection and closes every response stream.</summary>
    /// <returns>The server lifetime task.</returns>
    private async Task ServeAsync()
    {
        while (!_cancellation.IsCancellationRequested)
        {
            using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, ReaderBufferSize, true);
            string request = await reader.ReadLineAsync(_cancellation.Token) ?? throw new IOException("Missing HTTP request line.");
            string path = request.Split(' ')[1];
            Requests.Enqueue(path);
            for (int count = 0; count <= MaximumHeaderCount; count++)
            {
                if (count >= MaximumHeaderCount)
                {
                    throw new IOException("The HTTP request exceeded the bounded header count.");
                }

                if (string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
                {
                    break;
                }
            }

            (string status, string mime, string body, string extra) = Response(path);
            byte[] payload = Encoding.UTF8.GetBytes(body);
            string mimeHeader = mime.Length == 0 ? string.Empty : $"Content-Type: {mime}\r\n";
            byte[] headers = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\n{mimeHeader}Content-Length: {payload.Length.ToString(CultureInfo.InvariantCulture)}\r\n{extra}Connection: close\r\n\r\n");
            await stream.WriteAsync(headers, _cancellation.Token);
            await stream.WriteAsync(payload, _cancellation.Token);
        }
    }

    /// <summary>Maps routes to exact status, media type, body and redirect headers.</summary>
    /// <param name="path">The requested path.</param>
    /// <returns>The HTTP response data.</returns>
    private (string Status, string Mime, string Body, string Extra) Response(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        string mime = name switch
        {
            "upper" => "APPLICATION/XAML+XML",
            "charset" => "application/xaml+xml; charset=utf-8",
            "mixed" => "Application/Xaml+Xml; Charset=UTF-8",
            "plain" or "plain-final" => "text/plain",
            "plain-charset" => "text/plain; charset=utf-8",
            "octet" => "application/octet-stream",
            "json" => "application/json",
            "xps" => "application/vnd.ms-package.xps-resourcedictionary+xml",
            "xps-charset" => "application/vnd.ms-package.xps-resourcedictionary+xml; charset=utf-8",
            "baml" => "application/baml+xml",
            "absent" => string.Empty,
            _ => "application/xaml+xml",
        };
        string status = name switch
        {
            "missing" => "404 Not Found",
            "failure" => "500 Internal Server Error",
            "empty" => "204 No Content",
            "redirect" or "plain-redirect" or "plain-redirect-reject" => "302 Found",
            _ => "200 OK",
        };
        string extra = name switch
        {
            "redirect" => "Location: /target/final.xaml\r\n",
            "plain-redirect" => "Location: /target/plain-final.xaml\r\n",
            "plain-redirect-reject" => "Location: /target/plain-final.bin\r\n",
            _ => string.Empty,
        };
        string custom = name switch
        {
            "policy" => "<local:PolicyProbe x:Key='custom' xmlns:local='clr-namespace:HttpResourceDictionaryRpf;assembly=HttpResourceDictionaryRpf'/>",
            "crash" => "<local:NavigationPolicySetterProbe x:Key='custom' Trigger='go' xmlns:local='clr-namespace:System.Windows;assembly=HttpResourceDictionaryRpf'/>",
            _ => string.Empty,
        };
        string body = $"<ResourceDictionary {Presentation} {Xaml}><SolidColorBrush x:Key='loaded' Color='Red'/>{custom}</ResourceDictionary>";
        body = name switch
        {
            "root" => RootMarkup,
            "final" or "plain-final" => NestedDictionary("child.xaml"),
            "policy-parent" => NestedDictionary("policy.xaml"),
            "navigation-policy" => $"<ResourceDictionary {Presentation} {Xaml}><Grid x:Key='navigation'><MediaElement/></Grid></ResourceDictionary>",
            "empty" => string.Empty,
            "wrong-root" => $"<FixedPage {Presentation}/>",
            "malformed" => "<ResourceDictionary",
            _ => body,
        };
        return (status, mime, body, extra);
    }
}
