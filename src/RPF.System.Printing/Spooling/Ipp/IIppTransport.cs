// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.IO;

namespace System.Printing.Spooling.Ipp;

/// <summary>Carries IPP requests to a print server and brings the responses back.</summary>
internal interface IIppTransport
{
    /// <summary>Sends a request and waits for the response.</summary>
    /// <param name="path">The path of the resource on the server, such as /printers/name.</param>
    /// <param name="request">The request.</param>
    /// <param name="document">The document data that follows the request; null for none.</param>
    /// <returns>The response.</returns>
    /// <exception cref="Win32Exception">The server cannot be reached, or it refuses the caller before it reads the request.</exception>
    IppMessage Send(string path, IppMessage request, Stream? document);
}
