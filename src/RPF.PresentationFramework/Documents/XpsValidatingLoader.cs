// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/XPSS0ValidatingLoader.cs.
namespace System.Windows.Documents;

/// <summary>The document mode of the XPS loader: once an XPS document is in use, fixed pages that are created from then on do not inherit property values.</summary>
internal static class XpsValidatingLoader
{
    /// <summary>Whether the process switched to document mode.</summary>
    private static bool _documentMode;

    /// <summary>Gets a value indicating whether the process is in document mode.</summary>
    internal static bool DocumentMode => _documentMode;

    /// <summary>Switches to document mode; the process stays in it.</summary>
    internal static void AssertDocumentMode() => _documentMode = true;
}
