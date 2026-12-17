// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/PageCache.cs.
namespace MS.Internal.Documents;

/// <summary>The kinds of change of the page cache.</summary>
internal enum PageCacheChangeType
{
    /// <summary>Pages were added.</summary>
    Add = 0,

    /// <summary>Pages were removed.</summary>
    Remove,

    /// <summary>The size or the dirty state of pages changed.</summary>
    Update,
}
