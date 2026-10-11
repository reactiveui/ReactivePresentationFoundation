// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.IO.Packaging;

/// <summary>Reads a file or UNC location with <see cref="FileStream"/>, as the inner request of a pack request.</summary>
internal sealed class FileStreamWebRequest : InnerWebRequest
{
    /// <summary>Initializes a new instance of the <see cref="FileStreamWebRequest"/> class.</summary>
    /// <param name="requestUri">The file URI.</param>
    internal FileStreamWebRequest(Uri requestUri)
        : base(requestUri)
    {
    }

    /// <summary>Opens the file for reading.</summary>
    /// <returns>The response that holds the file stream.</returns>
    /// <exception cref="WebException">The request was aborted, the file cannot be opened, or the method is not GET.</exception>
    public override WebResponse GetResponse()
    {
        if (AbortSource.IsCancellationRequested)
        {
            throw new WebException("The request was aborted.", WebExceptionStatus.RequestCanceled);
        }

        if (!string.Equals(Method, WebRequestMethods.Http.Get, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("File locations can only be read with GET.");
        }

        try
        {
            return new FileStreamWebResponse(RequestUri, File.OpenRead(RequestUri.LocalPath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new WebException(exception.Message, exception);
        }
    }
}
