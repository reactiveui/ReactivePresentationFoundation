// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
namespace MS.Internal.Documents;

/// <summary>A change of a range of pages of the page cache.</summary>
/// <param name="Start">The zero-based number of the first changed page.</param>
/// <param name="Count">The number of changed pages.</param>
/// <param name="Type">The kind of change.</param>
internal readonly record struct PageCacheChange(int Start, int Count, PageCacheChangeType Type);
