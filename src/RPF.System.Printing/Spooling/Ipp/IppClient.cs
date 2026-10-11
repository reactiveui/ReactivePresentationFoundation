// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace System.Printing.Spooling.Ipp;

/// <summary>Builds the IPP requests of the print system, sends them and turns failures into the Win32 codes the print system reports.</summary>
internal sealed class IppClient
{
    /// <summary>The path of the server itself.</summary>
    internal const string ServerPath = "/";

    /// <summary>The path of the administrative operations of a CUPS server.</summary>
    internal const string AdminPath = "/admin/";

    /// <summary>The transport that carries the requests.</summary>
    private readonly IIppTransport _transport;

    /// <summary>The host the printer URIs name.</summary>
    private readonly string _host;

    /// <summary>Stores the number of the last request.</summary>
    private int _lastRequestId;

    /// <summary>Initializes a new instance of the <see cref="IppClient"/> class.</summary>
    /// <param name="transport">The transport that carries the requests.</param>
    /// <param name="host">The host the printer URIs name.</param>
    internal IppClient(IIppTransport transport, string host)
    {
        _transport = transport;
        _host = host;
    }

    /// <summary>Gets the path of a printer on the server.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <returns>The path.</returns>
    internal static string PrinterPath(string printerName) => $"/printers/{Uri.EscapeDataString(printerName)}";

    /// <summary>Gets the URI of a printer of the server.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <returns>The URI.</returns>
    internal string PrinterUri(string printerName) => $"ipp://{_host}/printers/{Uri.EscapeDataString(printerName)}";

    /// <summary>Creates a request with the operation attributes every request starts with.</summary>
    /// <param name="operation">The operation, one of <see cref="IppOperation"/>.</param>
    /// <param name="printerName">The printer the request is for; null for a request to the server.</param>
    /// <returns>The request and its operation attributes, to add more to.</returns>
    internal (IppMessage Request, IppGroup Operation) Create(int operation, string? printerName)
    {
        var request = new IppMessage(operation, Interlocked.Increment(ref _lastRequestId));
        var group = request.AddGroup(IppTag.OperationGroup)
            .Add("attributes-charset", IppTag.Charset, "utf-8")
            .Add("attributes-natural-language", IppTag.Language, "en");
        if (printerName is not null)
        {
            _ = group.Add("printer-uri", IppTag.Uri, PrinterUri(printerName));
        }

        _ = group.Add("requesting-user-name", IppTag.Name, Environment.UserName);
        return (request, group);
    }

    /// <summary>Sends a request and returns the response when the server reports success.</summary>
    /// <param name="path">The path of the resource on the server.</param>
    /// <param name="request">The request.</param>
    /// <param name="document">The document data that follows the request; null for none.</param>
    /// <returns>The response.</returns>
    /// <exception cref="Win32Exception">The server cannot be reached or reports a failure; the code tells which.</exception>
    internal IppMessage Send(string path, IppMessage request, Stream? document = null)
    {
        IppMessage response;
        try
        {
            response = _transport.Send(path, request, document);
        }
        catch (InvalidDataException)
        {
            throw new Win32Exception(PrintSpoolerError.ServerUnavailable);
        }

        return response.IsSuccessful ? response : throw new Win32Exception(ToWin32(response.Code));
    }

    /// <summary>Maps an IPP error status to the Win32 code the print system reports.</summary>
    /// <param name="status">The status code of the response.</param>
    /// <returns>The Win32 code.</returns>
    private static int ToWin32(int status) => status switch
    {
        IppStatus.Forbidden or IppStatus.NotAuthenticated or IppStatus.NotAuthorized => PrintSpoolerError.AccessDenied,
        IppStatus.NotFound => PrintSpoolerError.InvalidPrinterName,
        IppStatus.OperationNotSupported => PrintSpoolerError.NotSupported,
        _ => PrintSpoolerError.InvalidParameter,
    };
}
