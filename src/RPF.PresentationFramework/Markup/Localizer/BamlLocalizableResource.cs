// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Contains the value and localization settings of a BAML resource.</summary>
public class BamlLocalizableResource
{
    /// <summary>Stores the resource category.</summary>
    private LocalizationCategory _category;

    /// <summary>Stores the localization comments.</summary>
    private string _comments;

    /// <summary>Stores the localizable content.</summary>
    private string _content;

    /// <summary>Stores whether the resource can be modified.</summary>
    private bool _modifiable;

    /// <summary>Stores whether the resource can be read.</summary>
    private bool _readable;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizableResource"/> class.</summary>
    public BamlLocalizableResource()
        : this(null, null, LocalizationCategory.None, true, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizableResource"/> class with resource values.</summary>
    /// <param name="content">The localizable content.</param>
    /// <param name="comments">The localization comments.</param>
    /// <param name="category">The category of the resource.</param>
    /// <param name="modifiable">Whether the resource can be modified.</param>
    /// <param name="readable">Whether the resource can be read.</param>
    public BamlLocalizableResource(string content, string comments, LocalizationCategory category, bool modifiable, bool readable)
    {
        Content = content;
        Comments = comments;
        Category = category;
        Modifiable = modifiable;
        Readable = readable;
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizableResource"/> class as a copy of another resource.</summary>
    /// <param name="other">The resource to copy.</param>
    internal BamlLocalizableResource(BamlLocalizableResource other)
        : this(other.Content, other.Comments, other.Category, other.Modifiable, other.Readable)
    {
    }

    /// <summary>Gets or sets the resource category.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public LocalizationCategory Category
    {
        get => _category;
        set => _category = value;
    }

    /// <summary>Gets or sets the localization comments.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public string Comments
    {
        get => _comments;
        set => _comments = value;
    }

    /// <summary>Gets or sets the localizable content.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public string Content
    {
        get => _content;
        set => _content = value;
    }

    /// <summary>Gets or sets a value indicating whether the resource can be modified.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public bool Modifiable
    {
        get => _modifiable;
        set => _modifiable = value;
    }

    /// <summary>Gets or sets a value indicating whether the resource can be read.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical WPF public metadata without CompilerGeneratedAttribute.")]
    public bool Readable
    {
        get => _readable;
        set => _readable = value;
    }

    /// <summary>Determines whether an object contains the same resource values and settings.</summary>
    /// <param name="other">The object to compare.</param>
    /// <returns>Whether all resource values and settings match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF override names its parameter other.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "The canonical WPF override names its parameter other.")]
    public override bool Equals(object other) => other is BamlLocalizableResource resource
        && Content == resource.Content
        && Comments == resource.Comments
        && Category == resource.Category
        && Modifiable == resource.Modifiable
        && Readable == resource.Readable;

    /// <summary>Returns a hash code for the resource values and settings.</summary>
    /// <returns>The combined hash code.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "Canonical WPF hashes the mutable resource values and flags.")]
    public override int GetHashCode() => (Content?.GetHashCode() ?? 0)
        ^ (Comments?.GetHashCode() ?? 0)
        ^ (int)Category
        ^ (Modifiable ? 2 : 0)
        ^ (Readable ? 1 : 0);
}

#nullable restore annotations
