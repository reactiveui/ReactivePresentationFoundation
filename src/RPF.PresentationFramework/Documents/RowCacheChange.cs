// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/RowCache.cs.
namespace MS.Internal.Documents;

/// <summary>A change to a range of rows of the row cache.</summary>
/// <param name="Start">The index of the first row that changed.</param>
/// <param name="Count">The number of rows that changed.</param>
internal readonly record struct RowCacheChange(int Start, int Count);
