// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes when target edits update the source.</summary>
public enum UpdateSourceTrigger
{
    /// <summary>Uses the target property's default behavior.</summary>
    Default,
    /// <summary>Updates immediately when the target changes.</summary>
    PropertyChanged,
    /// <summary>Updates when the target loses focus.</summary>
    LostFocus,
    /// <summary>Updates only when explicitly requested.</summary>
    Explicit
}
