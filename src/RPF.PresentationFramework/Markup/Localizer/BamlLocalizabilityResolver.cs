// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Provides localization metadata and formatting type resolution to BAML localization tools.</summary>
public abstract class BamlLocalizabilityResolver
{
    /// <summary>Initializes a new instance of the <see cref="BamlLocalizabilityResolver"/> class.</summary>
    protected BamlLocalizabilityResolver()
    {
    }

    /// <summary>Gets the localization settings for an element type.</summary>
    /// <param name="assembly">The assembly containing the type.</param>
    /// <param name="className">The full name of the type.</param>
    /// <returns>The localization settings for the element.</returns>
    public abstract ElementLocalizability GetElementLocalizability(string assembly, string className);

    /// <summary>Gets the localization settings for a property.</summary>
    /// <param name="assembly">The assembly containing the type.</param>
    /// <param name="className">The full name of the type.</param>
    /// <param name="property">The name of the property.</param>
    /// <returns>The localization metadata for the property.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "The canonical WPF abstract member names its parameter property.")]
    public abstract LocalizabilityAttribute GetPropertyLocalizability(string assembly, string className, string property);

    /// <summary>Resolves the assembly containing a class.</summary>
    /// <param name="className">The full name of the class.</param>
    /// <returns>The full name of the assembly.</returns>
    public abstract string ResolveAssemblyFromClass(string className);

    /// <summary>Resolves a formatting tag to its class.</summary>
    /// <param name="formattingTag">The inline formatting tag.</param>
    /// <returns>The full name of the class.</returns>
    public abstract string ResolveFormattingTagToClass(string formattingTag);
}

#nullable restore annotations
