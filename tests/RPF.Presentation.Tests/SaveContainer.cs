// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>A custom type with a content property, a collection, a ShouldSerialize method, a default value and hidden members.</summary>
[ContentProperty(nameof(Items))]
public sealed class SaveContainer
{
    /// <summary>The default value of <see cref="Count"/>.</summary>
    private const int DefaultCount = 5;

    /// <summary>Gets or sets the title, which has no default.</summary>
    [DefaultValue(null)]
    public string? Title { get; set; }

    /// <summary>Gets or sets the count, which has a default value.</summary>
    [DefaultValue(DefaultCount)]
    public int Count { get; set; } = DefaultCount;

    /// <summary>Gets or sets a value that is only written when <see cref="WriteExtra"/> is true.</summary>
    public string? Extra { get; set; }

    /// <summary>Gets or sets a value that is never written.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Secret { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="Extra"/> is written.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool WriteExtra { get; set; }

    /// <summary>Gets or sets an object property.</summary>
    [DefaultValue(null)]
    public object? Payload { get; set; }

    /// <summary>Gets the items, which are the content of the container.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<SaveItem> Items { get; } = [];

    /// <summary>Gets a value indicating whether <see cref="Extra"/> is written.</summary>
    /// <returns>True when <see cref="WriteExtra"/> is set.</returns>
    public bool ShouldSerializeExtra() => WriteExtra;
}
