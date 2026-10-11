// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.AttributeTextFixtures;

/// <summary>Supplies a name-matched fake Glyphs owner for scanner compatibility tests.</summary>
public class Glyphs
{
    /// <summary>Gets or sets the Unicode string attribute.</summary>
    public string UnicodeString { get; set; } = string.Empty;

    /// <summary>Gets or sets an ordinary string attribute.</summary>
    public string Other { get; set; } = string.Empty;
}
