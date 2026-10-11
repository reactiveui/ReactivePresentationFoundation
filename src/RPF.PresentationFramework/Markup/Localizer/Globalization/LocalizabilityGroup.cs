// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/LocalizationComments.cs.
namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The parts of a localizability attribute that a localization comment overrides.</summary>
internal sealed class LocalizabilityGroup
{
    /// <summary>The value of a part that the comment does not override.</summary>
    private const int InvalidValue = -1;

    /// <summary>Initializes a new instance of the <see cref="LocalizabilityGroup"/> class that overrides nothing.</summary>
    internal LocalizabilityGroup()
    {
        Modifiability = (Modifiability)InvalidValue;
        Readability = (Readability)InvalidValue;
        Category = (LocalizationCategory)InvalidValue;
    }

    /// <summary>Gets or sets the modifiability, or an invalid value when the comment does not override it.</summary>
    internal Modifiability Modifiability { get; set; }

    /// <summary>Gets or sets the readability, or an invalid value when the comment does not override it.</summary>
    internal Readability Readability { get; set; }

    /// <summary>Gets or sets the category, or an invalid value when the comment does not override it.</summary>
    internal LocalizationCategory Category { get; set; }

    /// <summary>Applies the parts that the comment overrides to a localizability attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The attribute, or a new attribute when a part was overridden.</returns>
    internal LocalizabilityAttribute Override(LocalizabilityAttribute attribute)
    {
        var modifiability = attribute.Modifiability;
        var readability = attribute.Readability;
        var category = attribute.Category;
        var overridden = false;
        if ((int)Modifiability != InvalidValue)
        {
            modifiability = Modifiability;
            overridden = true;
        }

        if ((int)Readability != InvalidValue)
        {
            readability = Readability;
            overridden = true;
        }

        if ((int)Category != InvalidValue)
        {
            category = Category;
            overridden = true;
        }

        return overridden ? new LocalizabilityAttribute(category) { Modifiability = modifiability, Readability = readability } : attribute;
    }
}

#nullable restore annotations
