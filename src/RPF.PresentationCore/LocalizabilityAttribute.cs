// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes localization metadata for a public type or member.</summary>
/// <param name="category">The category of localizable content.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class LocalizabilityAttribute(LocalizationCategory category) : Attribute
{
    /// <summary>Gets the localization category.</summary>
    public LocalizationCategory Category { get; } = category;

    /// <summary>Gets or sets whether localization tools can read this value.</summary>
    public Readability Readability { get; set; } = Readability.Inherit;

    /// <summary>Gets or sets whether localization tools can modify this value.</summary>
    public Modifiability Modifiability { get; set; } = Modifiability.Inherit;
}
