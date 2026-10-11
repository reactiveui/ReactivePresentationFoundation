// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
namespace MS.Internal.Documents;

/// <summary>Describes how the page cache changed.</summary>
/// <param name="changes">The changed ranges of pages.</param>
internal sealed class PageCacheChangedEventArgs(List<PageCacheChange> changes) : EventArgs
{
    /// <summary>Gets the changed ranges of pages.</summary>
    internal List<PageCacheChange> Changes { get; } = changes;
}
