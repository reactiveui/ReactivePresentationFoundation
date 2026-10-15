// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Specifies the case of manually entered TextBox characters.</summary>
public enum CharacterCasing
{
    /// <summary>Preserves the entered characters.</summary>
    Normal = 0,

    /// <summary>Converts entered characters to lowercase.</summary>
    Lower = 1,

    /// <summary>Converts entered characters to uppercase.</summary>
    Upper = 2,
}
