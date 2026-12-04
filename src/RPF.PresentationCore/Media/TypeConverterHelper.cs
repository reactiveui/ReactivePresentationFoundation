// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Media/TypeConverterHelper.cs.
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace System.Windows.Media;

/// <summary>Reads the base URI that a type converter context supplies for relative references.</summary>
internal static class TypeConverterHelper
{
    /// <summary>Reads a URI from text or a <see cref="Uri"/> and finds the base URI that its context supplies.</summary>
    /// <param name="context">The converter context, which may offer an <see cref="IUriContext"/> service.</param>
    /// <param name="input">The text or <see cref="Uri"/> to read.</param>
    /// <returns>The URI and, for a relative URI, its absolute base URI.</returns>
    internal static UriHolder GetUriFromUriContext(ITypeDescriptorContext? context, object input)
    {
        var original = input as string is { } text ? ReadUri(text) : (Uri)input;
        if (original.IsAbsoluteUri || context?.GetService(typeof(IUriContext)) is not IUriContext uriContext)
        {
            return new(null, original);
        }

        // An empty base resolves a relative URI against the base of the application.
        if (uriContext.BaseUri is not { } baseUri)
        {
            return new(BaseUriHelper.BaseUri, original);
        }

        return new(baseUri.IsAbsoluteUri ? baseUri : new Uri(BaseUriHelper.BaseUri, baseUri), original);
    }

    /// <summary>Reads text as a URI; RPF addition: on Unix an existing rooted file path is an absolute file URI, where .NET would call it relative.</summary>
    /// <param name="text">The text to read.</param>
    /// <returns>The URI.</returns>
    private static Uri ReadUri(string text) =>
        !OperatingSystem.IsWindows() && text.StartsWith('/') && File.Exists(text)
            ? new Uri(text, UriKind.Absolute)
            : new Uri(text, UriKind.RelativeOrAbsolute);
}
