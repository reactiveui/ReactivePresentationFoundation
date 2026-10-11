// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Provides exception classification and wrapping for presentation XAML.</summary>
internal static class PresentationXamlErrors
{
    /// <summary>Determines whether an exception represents a critical failure.</summary>
    /// <param name="exception">The exception to classify.</param>
    /// <returns><see langword="true"/> when the unwrapped exception is critical.</returns>
    internal static bool IsCritical(Exception exception)
    {
        while (exception is TargetInvocationException { InnerException: not null } invocation)
        {
            exception = invocation.InnerException;
        }

        return exception is NullReferenceException
            or StackOverflowException
            or OutOfMemoryException
            or ThreadAbortException
            or SEHException
            or SecurityException;
    }

    /// <summary>Determines whether an exception should be wrapped with the supplied base URI.</summary>
    /// <param name="exception">The exception to inspect.</param>
    /// <param name="baseUri">The base URI for the XAML source.</param>
    /// <returns><see langword="true"/> when a presentation parse exception should be created.</returns>
    internal static bool ShouldRewrap(Exception exception, Uri baseUri)
    {
        return exception is not XamlParseException parseException || (parseException.BaseUri is null && baseUri is not null);
    }

    /// <summary>Wraps a parsing exception in the presentation XAML exception type.</summary>
    /// <param name="exception">The exception to wrap.</param>
    /// <param name="lineInfo">Optional line information from the active XAML reader.</param>
    /// <param name="baseUri">The base URI for the XAML source.</param>
    /// <returns>The presentation parse exception.</returns>
    internal static XamlParseException Wrap(Exception exception, IXamlLineInfo lineInfo, Uri baseUri)
    {
        Exception innerException = exception.InnerException ?? exception;
        if (innerException is XamlParseException existingException)
        {
            existingException.BaseUri ??= baseUri;
            if (lineInfo is not null && existingException.LineNumber == 0 && existingException.LinePosition == 0)
            {
                existingException.LineNumber = lineInfo.LineNumber;
                existingException.LinePosition = lineInfo.LinePosition;
            }

            return existingException;
        }

        if (exception is XamlException xamlException)
        {
            return new(xamlException.Message, xamlException.LineNumber, xamlException.LinePosition, innerException)
            {
                BaseUri = baseUri
            };
        }

        if (exception is XmlException xmlException)
        {
            return new(xmlException.Message, xmlException.LineNumber, xmlException.LinePosition, innerException)
            {
                BaseUri = baseUri
            };
        }

        return lineInfo is not null
            ? new(exception.Message, lineInfo.LineNumber, lineInfo.LinePosition, innerException)
            {
                BaseUri = baseUri
            }
            : new(exception.Message, innerException);
    }
}
