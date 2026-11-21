// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Whether a line may break at a position.</summary>
internal enum BreakDecision
{
    /// <summary>The line may not break here.</summary>
    No,

    /// <summary>The line may break here.</summary>
    Yes,

    /// <summary>The line must break here.</summary>
    Forced,
}
