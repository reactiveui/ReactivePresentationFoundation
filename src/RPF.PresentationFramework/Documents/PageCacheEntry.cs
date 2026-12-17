// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
using System.Windows;

namespace MS.Internal.Documents;

/// <summary>What the page cache knows about one page.</summary>
/// <param name="PageSize">The size of the page, or the default size while the size is not known.</param>
/// <param name="Dirty">Whether the size is a guess that a loaded page did not confirm.</param>
internal readonly record struct PageCacheEntry(Size PageSize, bool Dirty);
