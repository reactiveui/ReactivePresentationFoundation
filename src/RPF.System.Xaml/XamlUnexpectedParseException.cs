// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Xaml.Parser;

/// <summary>Identifies a token that cannot occur in the current XML-to-XAML grammar rule.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "SST1488",
    Justification = "This internal grammar helper is instantiated only with a parser diagnostic message; unused standard constructors would add unreachable paths.")]
internal sealed class XamlUnexpectedParseException : System.Xaml.XamlParseException
{
    /// <summary>Initializes a new instance of the <see cref="XamlUnexpectedParseException"/> class.</summary>
    /// <param name="message">The parser grammar error.</param>
    internal XamlUnexpectedParseException(string message)
        : base(message)
    {
    }
}
