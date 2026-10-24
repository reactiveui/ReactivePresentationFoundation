// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Browser.Servo.Engine.Tests;

/// <summary>Checks native navigation headers and policy with the real browser engine.</summary>
public sealed class ServoNavigationPolicyEngineTests
{
    /// <summary>The bounded native fixture duration.</summary>
    private const int NavigationTimeoutSeconds = 30;

    /// <summary>The request header reader buffer capacity.</summary>
    private const int RequestBufferSize = 1024;

    /// <summary>The fixture function identifying its committed document.</summary>
    private const string ScriptFunction = "identify";

    /// <summary>Verifies headers reach the HTTP server and completion refers to the loaded document.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeHeadersReachServerAndInitialBlankDoesNotComplete(CancellationToken cancellationToken)
    {
        var result = await CaptureHeaders(cancellationToken);
        var loaded = result.Loaded;
        var request = result.Request;
        await Assert.That(request.Contains("X-Rpf-Native: first", StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(request.Contains("X-Rpf-Native: second", StringComparison.OrdinalIgnoreCase)).IsTrue();
        await Assert.That(loaded.Uri).IsEqualTo(result.Destination);
        await Assert.That(loaded.Value).IsEqualTo("native-response");
        await Assert.That(loaded.Completions).IsEqualTo(1);
    }

    /// <summary>Verifies host cancellation leaves the existing engine document intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HostNavigationCancellationKeepsCommittedDocument()
    {
        var result = await ServoEngineThread.InvokeAsync(() =>
        {
            var backend = CreateBackend();
            using var browser = new System.Windows.Controls.WebBrowser();
            browser.AttachBackend(backend);
            var completed = false;
            var policyCalls = 0;
            var cancel = false;
            browser.Navigating += (_, args) =>
            {
                ++policyCalls;
                args.Cancel = cancel;
            };
            browser.LoadCompleted += (_, _) => completed = true;
            browser.NavigateToString("<!doctype html><script>function identify(){return 'kept'}</script>");
            PumpUntil(backend, () => completed);
            var original = backend.Source;
            cancel = true;
            browser.NavigateToString("<!doctype html><script>function identify(){return 'replaced'}</script>");
            backend.Pump();
            return (Value: backend.InvokeScript(ScriptFunction, []), Unchanged: Equals(original, backend.Source), PolicyCalls: policyCalls);
        });
        await Assert.That(result.Value).IsEqualTo("kept");
        await Assert.That(result.Unchanged).IsTrue();
        const int ExpectedPolicyCalls = 2;
        await Assert.That(result.PolicyCalls).IsEqualTo(ExpectedPolicyCalls);
    }

    /// <summary>Verifies page navigation is held by the engine and denied after pumping.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageNavigationCancellationKeepsCommittedDocument()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-native-policy-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var firstPath = Path.Combine(directory, "first.html");
        var secondPath = Path.Combine(directory, "second.html");
        try
        {
            var firstUri = new Uri(firstPath);
            var secondUri = new Uri(secondPath);
            var target = System.Text.Json.JsonSerializer.Serialize(secondUri.AbsoluteUri);
            await File.WriteAllTextAsync(firstPath, $"<!doctype html><script>function identify(){{return 'kept'}}function go(){{location.href={target};return true}}</script>");
            await File.WriteAllTextAsync(secondPath, "<!doctype html><script>function identify(){return 'replaced'}</script>");
            var result = await ServoEngineThread.InvokeAsync(() =>
            {
                using var backend = CreateBackend();
                var completed = false;
                backend.LoadCompleted += (_, _) => completed = true;
                backend.Navigate(new(firstUri, null, null, null));
                PumpUntil(backend, () => completed);
                Uri? proposed = null;
                backend.Navigating += (_, args) =>
                {
                    proposed = args.Uri;
                    args.Cancel = true;
                };
                _ = backend.InvokeScript("go", []);
                PumpUntil(backend, () => proposed is not null);
                backend.Pump();
                return (Proposed: proposed, Current: backend.Source, Value: backend.InvokeScript(ScriptFunction, []));
            });
            await Assert.That(result.Proposed).IsEqualTo(secondUri);
            await Assert.That(result.Current).IsEqualTo(firstUri);
            await Assert.That(result.Value).IsEqualTo("kept");
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
            Directory.Delete(directory);
        }
    }

    /// <summary>Owns the HTTP listener until its capture task finishes on every exit path.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The loaded document and captured HTTP request.</returns>
    private static async Task<((Uri? Uri, object? Value, int Completions) Loaded, string Request, Uri Destination)> CaptureHeaders(CancellationToken cancellationToken)
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var uri = new Uri($"http://127.0.0.1:{port}/native-headers");
        var navigation = ServoEngineThread.InvokeAsync(() => LoadHeaderPage(uri));
        string request;
        try
        {
            request = await CaptureRequest(listener, cancellationToken);
        }
        catch (Exception requestFailure)
        {
            try
            {
                _ = await navigation;
            }
            catch (Exception navigationFailure)
            {
                throw new AggregateException("The HTTP fixture and native navigation both failed.", requestFailure, navigationFailure);
            }

            throw;
        }

        return (await navigation, request, uri);
    }

    /// <summary>Loads the fixture through the engine request-header API.</summary>
    /// <param name="uri">The loopback fixture URI.</param>
    /// <returns>The completed URI, script value, and completion count.</returns>
    private static (Uri? Uri, object? Value, int Completions) LoadHeaderPage(Uri uri)
    {
        using var backend = CreateBackend();
        Uri? completedUri = null;
        var completions = 0;
        backend.LoadCompleted += (_, args) =>
        {
            completedUri = args.Uri;
            ++completions;
        };
        backend.Navigate(new(uri, "_self", null, "X-Rpf-Native: first\r\nX-Rpf-Native: second\r\n"));
        PumpUntil(backend, () => completions != 0);
        try
        {
            return (completedUri, backend.InvokeScript(ScriptFunction, []), completions);
        }
        catch (InvalidOperationException exception)
        {
            var document = backend.InvokeScript("eval", ["document.title+' '+document.body.innerText"]);
            throw new InvalidOperationException($"The completed engine document at {completedUri} did not expose its fixture script: {document}", exception);
        }
    }

    /// <summary>Creates an independently owned frontend browser backend.</summary>
    /// <returns>The backend owned by the engine test thread.</returns>
    private static IBrowserBackend CreateBackend()
    {
        var engine = Environment.GetEnvironmentVariable("RPF_SERVO_ENGINE_PATH");
        if (string.IsNullOrWhiteSpace(engine))
        {
            throw new InvalidOperationException("Set RPF_SERVO_ENGINE_PATH to the real Servo engine library.");
        }

        return new ServoBrowserBackendFactory(engine).CreateBackend();
    }

    /// <summary>Pumps until the fixture finishes or reports a bounded failure.</summary>
    /// <param name="backend">The browser being loaded.</param>
    /// <param name="done">The completion condition.</param>
    private static void PumpUntil(IBrowserBackend backend, Func<bool> done)
    {
        var started = Stopwatch.GetTimestamp();
        while (!done())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(NavigationTimeoutSeconds))
            {
                throw new TimeoutException("Native navigation fixture did not complete.");
            }

            backend.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Captures raw request headers and returns a real HTTP document.</summary>
    /// <param name="listener">The loopback HTTP listener.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The request header lines.</returns>
    private static async Task<string> CaptureRequest(System.Net.Sockets.TcpListener listener, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(NavigationTimeoutSeconds));
        using var client = await listener.AcceptTcpClientAsync(timeout.Token);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, System.Text.Encoding.ASCII, false, RequestBufferSize, true);
        var request = new System.Text.StringBuilder();
        while (true)
        {
            var line = await reader.ReadLineAsync(timeout.Token);
            if (string.IsNullOrEmpty(line))
            {
                break;
            }

            _ = request.AppendLine(line);
        }

        const string Body = "<!doctype html><script>function identify(){return 'native-response'}</script>";
        var bytes = System.Text.Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {Body.Length}\r\nConnection: close\r\n\r\n{Body}");
        await stream.WriteAsync(bytes, timeout.Token);
        return request.ToString();
    }
}
