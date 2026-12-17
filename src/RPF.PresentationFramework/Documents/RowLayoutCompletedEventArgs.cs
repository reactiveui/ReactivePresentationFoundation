// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/RowCache.cs.
namespace MS.Internal.Documents;

/// <summary>Reports a new row layout.</summary>
/// <param name="pivotRowIndex">The index of the row that the grid keeps in view.</param>
internal sealed class RowLayoutCompletedEventArgs(int pivotRowIndex) : EventArgs
{
    /// <summary>Gets the index of the row that the grid keeps in view.</summary>
    internal int PivotRowIndex { get; } = pivotRowIndex;
}
