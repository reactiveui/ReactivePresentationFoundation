// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.Reflection;
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Applies the root base URI directive and initializes URI-aware instances.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Recognizes exceptions that System.Xaml must not wrap during a URI context callback.</summary>
    /// <param name="error">The callback error.</param>
    /// <returns>Whether the error is critical.</returns>
    private static bool IsCriticalUriContextError(Exception error)
    {
        while (error is TargetInvocationException { InnerException: { } inner })
        {
            error = inner;
        }

        return error is NullReferenceException or StackOverflowException or OutOfMemoryException
            or Threading.ThreadAbortException or Runtime.InteropServices.SEHException or Security.SecurityException;
    }

    /// <summary>Assigns the one permitted absolute root base URI.</summary>
    /// <param name="frame">The object receiving the directive.</param>
    /// <param name="value">The URI text supplied by the directive.</param>
    private void AssignBaseUri(ObjectFrame frame, object value)
    {
        if (_baseUri is not null || _frames.Count > 1)
        {
            throw WriterError("The base URI can be assigned only once on the root object.");
        }

        _baseUri = new((string)value);
        SetInstanceBaseUri(frame);
    }

    /// <summary>Initializes an existing URI context before its construction callback or after a late base directive.</summary>
    /// <param name="frame">The initialized object.</param>
    private void SetInstanceBaseUri(ObjectFrame frame)
    {
        if (_baseUri is null || frame.Instance is not IUriContext context)
        {
            return;
        }

        try
        {
            context.BaseUri = _baseUri;
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Setting the base URI on '{frame.Type}' threw an exception.", error);
        }
    }
}
