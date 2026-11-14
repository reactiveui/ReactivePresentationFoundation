// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using System.Printing;
using System.Printing.Spooling;
using System.Printing.Spooling.Ipp;

namespace RPF.Printing.Tests;

/// <summary>Tests the HTTP transport of the print system for CUPS against a small HTTP server inside the test process.</summary>
public sealed class HttpIppTransportTests
{
    /// <summary>The name of the printer of the fake CUPS server.</summary>
    private const string Office = "Office";

    /// <summary>The HTTP status for success.</summary>
    private const int Ok = 200;

    /// <summary>The HTTP status that asks for authentication.</summary>
    private const int Unauthorized = 401;

    /// <summary>The HTTP status for a refused caller.</summary>
    private const int Forbidden = 403;

    /// <summary>The HTTP status for an unknown resource.</summary>
    private const int NotFound = 404;

    /// <summary>The HTTP status for a server failure.</summary>
    private const int ServerError = 500;

    /// <summary>The port of IPP.</summary>
    private const int IppPort = 631;

    /// <summary>Another port.</summary>
    private const int OtherPort = 8631;

    /// <summary>A small PDF document.</summary>
    private static readonly byte[] Pdf = "%PDF-1.7\n%%EOF\n"u8.ToArray();

    /// <summary>A body that is no IPP message.</summary>
    private static readonly byte[] Garbage = [1, 2, 3];

    /// <summary>Verifies the print system lists printers and prints a job through HTTP over TCP.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RequestsTravelOverTcp()
    {
        var observed = Run();

        await Assert.That(observed.Names).IsEquivalentTo([Office]);
        await Assert.That(observed.Document).IsEquivalentTo(Pdf);
        await Assert.That(observed.ContentTypes).DoesNotContain(false);
        await Assert.That(observed.Paths).Contains("/printers/Office");

        // The print objects belong to one thread, so the print work runs without awaits.
        static (List<string> Names, byte[]? Document, List<bool> ContentTypes, List<string> Paths) Run()
        {
            var cups = new FakeCupsServer();
            _ = cups.AddPrinter(Office);
            List<bool> contentTypes = [];
            List<string> paths = [];
            using var http = new TinyHttpServer(new IPEndPoint(IPAddress.Loopback, 0), request =>
            {
                contentTypes.Add(request.Headers.GetValueOrDefault("Content-Type") == "application/ipp");
                paths.Add(request.Path);
                return Answer(cups, request);
            });
            using var transport = new HttpIppTransport(new(new($"http://127.0.0.1:{http.Port}/"), null));
            using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(transport, PrintSystemProbe.Machine));
            using var queues = server.GetPrintQueues();
            List<string> names = [];
            foreach (var queue in queues)
            {
                names.Add(queue.Name);
            }

            using var printer = server.GetPrintQueue(Office);
            using var job = printer.AddJob("Report");
            WriteAndClose(job);
            return (names, cups.Jobs[0].Document, contentTypes, paths);
        }
    }

    /// <summary>Verifies requests travel through a Unix domain socket and answer the challenge of CUPS with the name of the user.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RequestsTravelThroughASocketWithPeerCredentials()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var observed = Run();

        await Assert.That(observed.Paused).IsTrue();
        await Assert.That(observed.Authorizations).IsEquivalentTo([string.Empty, $"PeerCred {Environment.UserName}"]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (bool Paused, List<string> Authorizations) Run()
        {
            var cups = new FakeCupsServer();
            _ = cups.AddPrinter(Office);
            var socketPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            List<string> authorizations = [];
            try
            {
                using var http = new TinyHttpServer(new UnixDomainSocketEndPoint(socketPath), request =>
                {
                    if (request.Path != IppClient.AdminPath)
                    {
                        return Answer(cups, request);
                    }

                    var authorization = request.Headers.GetValueOrDefault("Authorization") ?? string.Empty;
                    authorizations.Add(authorization);
                    return authorization.Length == 0 ? new(Unauthorized, [], new() { ["WWW-Authenticate"] = "PeerCred" }) : Answer(cups, request);
                });
                using var transport = new HttpIppTransport(new(new("http://localhost/"), socketPath));
                using var server = PrintSystemProbe.OpenServer(new IppPrintSpooler(transport, PrintSystemProbe.Machine));
                using var queue = server.GetPrintQueue(Office);
                queue.Pause();
                queue.Refresh();
                return (queue.IsPaused, authorizations);
            }
            finally
            {
                File.Delete(socketPath);
            }
        }
    }

    /// <summary>Verifies HTTP failures and a server that cannot be reached become the Win32 codes of the print system.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HttpFailuresBecomePrintSystemCodes()
    {
        var status = Ok;
        using var http = new TinyHttpServer(new IPEndPoint(IPAddress.Loopback, 0), _ => new(status, Garbage, []));
        using var transport = new HttpIppTransport(new(new($"http://127.0.0.1:{http.Port}/"), null));
        var client = new IppClient(transport, "localhost");
        var request = client.Create(IppOperation.CupsGetPrinters, null).Request;
        List<int> codes = [];
        foreach (var next in (int[])[Forbidden, Unauthorized, NotFound, ServerError, Ok])
        {
            status = next;
            codes.Add(PrintSystemProbe.Catch<Win32Exception>(() => client.Send(IppClient.ServerPath, request))?.NativeErrorCode ?? 0);
        }

        using var closedPort = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        closedPort.Bind(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)closedPort.LocalEndPoint!).Port;
        using var unreachable = new HttpIppTransport(new(new($"http://127.0.0.1:{port}/"), null));
        var refused = PrintSystemProbe.Catch<Win32Exception>(() => unreachable.Send(IppClient.ServerPath, request, null));

        await Assert.That(codes).IsEquivalentTo(
        [
            PrintSpoolerError.AccessDenied,
            PrintSpoolerError.AccessDenied,
            PrintSpoolerError.InvalidPrinterName,
            PrintSpoolerError.ServerUnavailable,
            PrintSpoolerError.ServerUnavailable,
        ]);
        await Assert.That(refused!.NativeErrorCode).IsEqualTo(PrintSpoolerError.ServerUnavailable);
    }

    /// <summary>Verifies the CUPS server of a machine is found from the CUPS_SERVER variable or from the socket CUPS creates.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CupsServerIsFound()
    {
        var socket = IppEndpoint.FindCups("/tmp/cups.sock", static _ => false);
        var host = IppEndpoint.FindCups("print.example", static _ => false);
        var hostWithPort = IppEndpoint.FindCups($"print.example:{OtherPort}", static _ => false);
        var linux = IppEndpoint.FindCups(null, static path => path == "/run/cups/cups.sock");
        var mac = IppEndpoint.FindCups(string.Empty, static path => path == "/private/var/run/cupsd");
        var none = IppEndpoint.FindCups(null, static _ => false);
        var bad = IppEndpoint.FindCups("not a host", static _ => false);

        await Assert.That(socket!.SocketPath).IsEqualTo("/tmp/cups.sock");
        await Assert.That(socket.Address.Host).IsEqualTo("localhost");
        await Assert.That(host!.SocketPath).IsNull();
        await Assert.That(host.Address.Port).IsEqualTo(IppPort);
        await Assert.That(hostWithPort!.Address.Port).IsEqualTo(OtherPort);
        await Assert.That(linux!.SocketPath).IsEqualTo("/run/cups/cups.sock");
        await Assert.That(mac!.SocketPath).IsEqualTo("/private/var/run/cupsd");
        await Assert.That(none).IsNull();
        await Assert.That(bad).IsNull();
        await Assert.That(PrintSpooler.Current).IsTypeOf<MemoryPrintSpooler>();
    }

    /// <summary>Lets the fake CUPS server answer an HTTP request.</summary>
    /// <param name="cups">The fake CUPS server.</param>
    /// <param name="request">The HTTP request.</param>
    /// <returns>The HTTP response with the IPP response.</returns>
    private static TinyHttpServer.Response Answer(FakeCupsServer cups, TinyHttpServer.Request request)
    {
        using var body = new MemoryStream(request.Body);
        var response = cups.Send(request.Path, IppCodec.Read(body), body);
        using var encoded = new MemoryStream();
        IppCodec.Write(encoded, response);
        return new(Ok, encoded.ToArray(), new() { ["Content-Type"] = "application/ipp" });
    }

    /// <summary>Writes the document of a job and closes its stream. The print objects belong to one thread, so the write is not awaited.</summary>
    /// <param name="job">The job.</param>
    private static void WriteAndClose(PrintSystemJobInfo job)
    {
        job.JobStream.Write(Pdf, 0, Pdf.Length);
        job.JobStream.Close();
    }
}
