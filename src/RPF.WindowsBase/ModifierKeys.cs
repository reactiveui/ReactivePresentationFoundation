// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Input;

/// <summary>Identifies held keyboard modifiers.</summary>
[TypeConverter(typeof(ModifierKeysConverter))]
[Flags]
[System.Windows.Markup.ValueSerializer(typeof(ModifierKeysValueSerializer))]
public enum ModifierKeys
{
    /// <summary>No modifiers.</summary>
    None = 0,
    /// <summary>The Alt modifier.</summary>
    Alt = 1,
    /// <summary>The Control modifier.</summary>
    Control = 2,
    /// <summary>The Shift modifier.</summary>
    Shift = 4,
    /// <summary>The Windows or Command modifier.</summary>
    Windows = 8,
}
