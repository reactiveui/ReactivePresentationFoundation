// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.AttributeTextFixtures;

/// <summary>Provides a nested child for root and child attribute normalization tests.</summary>
public sealed class AttributeTextRoot
{
    /// <summary>Gets or sets the nested attribute fixture.</summary>
    public AttributeTextChild Child { get; set; } = new();
}
