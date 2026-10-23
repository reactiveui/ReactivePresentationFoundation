// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.AttributeTextFixtures;

/// <summary>Provides a UnicodeString member under a non-Glyphs declaring type.</summary>
public sealed class AttributeTextOtherOwner
{
    /// <summary>Gets or sets a Unicode string named member owned by this fixture.</summary>
    public string UnicodeString { get; set; } = string.Empty;
}
