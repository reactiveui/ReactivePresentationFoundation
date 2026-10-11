// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/RowCache.cs.
namespace MS.Internal.Documents;

/// <summary>The changes of one change of the row cache.</summary>
/// <param name="changes">The changed ranges of rows.</param>
internal sealed class RowCacheChangedEventArgs(List<RowCacheChange> changes) : EventArgs
{
    /// <summary>Gets the changed ranges of rows.</summary>
    internal List<RowCacheChange> Changes { get; } = changes;
}
