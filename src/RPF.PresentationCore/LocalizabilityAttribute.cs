// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from dotnet/wpf, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Describes localization metadata for a public type or member.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class LocalizabilityAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="LocalizabilityAttribute"/> class.</summary>
    /// <param name="category">The category of localizable content.</param>
    /// <exception cref="InvalidEnumArgumentException">The category is outside the defined range.</exception>
    public LocalizabilityAttribute(LocalizationCategory category)
    {
        if (category is < LocalizationCategory.None or > LocalizationCategory.NeverLocalize)
        {
            throw new InvalidEnumArgumentException(nameof(category), (int)category, typeof(LocalizationCategory));
        }

        Category = category;
    }

    /// <summary>Gets the localization category.</summary>
    public LocalizationCategory Category { get; }

    /// <summary>Gets or sets whether localization tools can read this value.</summary>
    /// <exception cref="InvalidEnumArgumentException">The value is not a defined readability.</exception>
    public Readability Readability
    {
        get;
        set
        {
            if (value is not (Readability.Unreadable or Readability.Readable or Readability.Inherit))
            {
                throw new InvalidEnumArgumentException(nameof(Readability), (int)value, typeof(Readability));
            }

            field = value;
        }
    } = Readability.Readable;

    /// <summary>Gets or sets whether localization tools can modify this value.</summary>
    /// <exception cref="InvalidEnumArgumentException">The value is not a defined modifiability.</exception>
    public Modifiability Modifiability
    {
        get;
        set
        {
            if (value is not (Modifiability.Unmodifiable or Modifiability.Modifiable or Modifiability.Inherit))
            {
                throw new InvalidEnumArgumentException(nameof(Modifiability), (int)value, typeof(Modifiability));
            }

            field = value;
        }
    } = Modifiability.Modifiable;
}
