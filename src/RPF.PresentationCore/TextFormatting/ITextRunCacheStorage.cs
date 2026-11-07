// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Connects a formatter-owned cache to its public lifetime and change notifications.</summary>
internal interface ITextRunCacheStorage
{
    /// <summary>Invalidates cached runs affected by a text change.</summary>
    /// <param name="textSourceCharacterIndex">The index where the change begins.</param>
    /// <param name="addition">The number of characters added.</param>
    /// <param name="removal">The number of characters removed.</param>
    void Change(int textSourceCharacterIndex, int addition, int removal);
}
