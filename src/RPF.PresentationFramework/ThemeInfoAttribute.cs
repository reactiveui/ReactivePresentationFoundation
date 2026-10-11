// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Declares where an assembly's theme and generic resource dictionaries reside.</summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ThemeInfoAttribute : Attribute
{
    /// <summary>Stores the declared theme dictionary location.</summary>
    private readonly ResourceDictionaryLocation _themeDictionaryLocation;

    /// <summary>Stores the declared generic dictionary location.</summary>
    private readonly ResourceDictionaryLocation _genericDictionaryLocation;

    /// <summary>Initializes a new instance of the <see cref="ThemeInfoAttribute"/> class.</summary>
    /// <param name="themeDictionaryLocation">The location declared for theme dictionaries.</param>
    /// <param name="genericDictionaryLocation">The location declared for generic dictionaries.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public ThemeInfoAttribute(ResourceDictionaryLocation themeDictionaryLocation, ResourceDictionaryLocation genericDictionaryLocation)
    {
        _themeDictionaryLocation = themeDictionaryLocation;
        _genericDictionaryLocation = genericDictionaryLocation;
    }

    /// <summary>Gets the declared theme dictionary location.</summary>
    public ResourceDictionaryLocation ThemeDictionaryLocation => _themeDictionaryLocation;

    /// <summary>Gets the declared generic dictionary location.</summary>
    public ResourceDictionaryLocation GenericDictionaryLocation => _genericDictionaryLocation;
}
