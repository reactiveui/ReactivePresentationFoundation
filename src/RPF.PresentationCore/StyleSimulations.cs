// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the StyleSimulations text and font values.</summary>
[Flags]
public enum StyleSimulations
{
    /// <summary>Identifies None.</summary>
    None = 0,

    /// <summary>Identifies BoldSimulation.</summary>
    BoldSimulation = 1,

    /// <summary>Identifies ItalicSimulation.</summary>
    ItalicSimulation = 2,

    /// <summary>Identifies BoldItalicSimulation.</summary>
    BoldItalicSimulation = BoldSimulation | ItalicSimulation,
}
