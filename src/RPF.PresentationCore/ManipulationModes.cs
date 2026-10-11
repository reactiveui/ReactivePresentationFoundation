// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Defines the canonical ManipulationModes input values.</summary>
[Flags]
public enum ManipulationModes
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies TranslateX.</summary>
    TranslateX = 1,

    /// <summary>Identifies TranslateY.</summary>
    TranslateY = 2,

    /// <summary>Identifies Translate.</summary>
    Translate = TranslateX | TranslateY,

    /// <summary>Identifies Rotate.</summary>
    Rotate = 4,

    /// <summary>Identifies Scale.</summary>
    Scale = 8,

    /// <summary>Identifies All.</summary>
    All = Translate | Rotate | Scale,
}
