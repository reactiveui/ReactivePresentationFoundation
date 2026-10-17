// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Constructs typed writer errors with the captured source coordinates.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Creates a writer exception without changing its inner error.</summary>
    /// <param name="message">The diagnostic text.</param>
    /// <param name="inner">The underlying failure, if any.</param>
    /// <returns>The exception carrying the current source coordinates.</returns>
    private XamlObjectWriterException WriterError(string message, Exception inner = null)
    {
        var error = new XamlObjectWriterException(message, inner);
        SetExceptionCoordinates(error);
        return error;
    }

    /// <summary>Attaches the caller's current source coordinates to an exception.</summary>
    /// <param name="error">The typed XAML exception to update.</param>
    private void SetExceptionCoordinates(XamlException error)
    {
        error.SetLineInfo(_lineNumber, _linePosition);
    }
}
