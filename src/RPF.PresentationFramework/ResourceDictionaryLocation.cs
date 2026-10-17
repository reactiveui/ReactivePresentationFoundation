// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the locations where theme resource dictionaries are located.</summary>
public enum ResourceDictionaryLocation
{
    /// <summary>No theme dictionaries exist.</summary>
    None = 0,

    /// <summary>Theme dictionaries exist in the assembly that defines the types being themed.</summary>
    SourceAssembly = 1,

    /// <summary>Theme dictionaries exist in assemblies external to the one defining the types being themed. They are named based on the original assembly with the theme name appended
    /// to it; for example, PresentationFramework.Luna.dll. These dictionaries share the same version and key as the original assembly.</summary>
    ExternalAssembly = 2,
}
