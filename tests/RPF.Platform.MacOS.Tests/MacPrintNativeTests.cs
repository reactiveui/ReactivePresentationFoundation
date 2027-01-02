// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Printing;
using System.Printing.Spooling.Ipp;
using System.Windows.Controls;
using System.Windows.Documents;
using RPF.Printing.Tests;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks that the ticket of an accepted print panel reaches a job of the print server that CUPS_SERVER names.</summary>
[NotInParallel]
public sealed class MacPrintNativeTests
{
    /// <summary>The name of the printer.</summary>
    private const string Printer = "Office";

    /// <summary>The environment variable with the address of the print server.</summary>
    private const string ServerVariable = "CUPS_SERVER";

    /// <summary>A document printed after the panel was accepted becomes one job with the copies, the orientation and the pages of the ticket.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedTicketReachesThePrintJob()
    {
        const int Copies = 3;
        const int Landscape = 4;
        const int MaxCopies = 99;
        var result = await AppKitThread.RunAsync(static () =>
        {
            _ = WpfSession.Application;
            var cups = new FakeCupsServer { DefaultPrinter = Printer };
            _ = cups.AddPrinter(Printer).Add("copies-supported", IppTag.Range, (1, MaxCopies)).Add("document-format-supported", IppTag.MimeType, "application/pdf");
            using var http = new TinyHttpServer(new IPEndPoint(IPAddress.Loopback, 0), request => Answer(cups, request));
            var previous = Environment.GetEnvironmentVariable(ServerVariable);
            Environment.SetEnvironmentVariable(ServerVariable, $"127.0.0.1:{http.Port}");
            try
            {
                var dialog = new PrintDialog();
                dialog.PrintTicket.CopyCount = Copies;
                dialog.PrintTicket.PageOrientation = PageOrientation.Landscape;
                using var timer = NativeDialogTests.RespondToModalWindow(1);
                var accepted = dialog.ShowDialog();
                var document = new FlowDocument(new Paragraph(new Run("Printed on macOS")));
                dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator, "Mac report");
                var job = cups.Jobs.Count == 0 ? null : cups.Jobs[0];
                return (accepted, cups.Jobs.Count, job?.Printer, Name: job?.Attributes.Find("job-name")?.Text, Copies: job?.Attributes.Find("copies")?.Number,
                    Orientation: job?.Attributes.Find("orientation-requested")?.Number, IsPdf: job?.Document?.AsSpan().StartsWith("%PDF"u8));
            }
            finally
            {
                Environment.SetEnvironmentVariable(ServerVariable, previous);
            }
        });

        await Assert.That(result.accepted).IsTrue();
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Printer).IsEqualTo(Printer);
        await Assert.That(result.Name).IsEqualTo("Mac report");
        await Assert.That(result.Copies).IsEqualTo(Copies);
        await Assert.That(result.Orientation).IsEqualTo(Landscape);
        await Assert.That(result.IsPdf).IsTrue();
    }

    /// <summary>Lets the print server answer an HTTP request.</summary>
    /// <param name="cups">The print server.</param>
    /// <param name="request">The HTTP request.</param>
    /// <returns>The HTTP response.</returns>
    private static TinyHttpServer.Response Answer(FakeCupsServer cups, TinyHttpServer.Request request)
    {
        const int Ok = 200;
        using var body = new MemoryStream(request.Body);
        var response = cups.Send(request.Path, IppCodec.Read(body), body);
        using var encoded = new MemoryStream();
        IppCodec.Write(encoded, response);
        return new(Ok, encoded.ToArray(), new() { ["Content-Type"] = "application/ipp" });
    }
}
