// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes a property binding.</summary>
public class Binding : BindingBase
{
    /// <summary>Marks a transfer that leaves the receiving property unchanged.</summary>
    public static readonly object DoNothing = new();

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    public Binding()
        : this(string.Empty)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Binding"/> class.</summary>
    /// <param name="path">The source property path, or an empty string or dot to bind the source object itself.</param>
    public Binding(string path) => Path = new(path);

    /// <summary>Gets or sets the source property path. An empty path or dot selects the source object itself.</summary>
    public PropertyPath Path { get; set; }

    /// <summary>Gets or sets the relative source.</summary>
    public RelativeSource? RelativeSource { get; set; }

    /// <summary>Gets or sets the source.</summary>
    public object? Source { get; set; }

    /// <summary>Gets or sets the source name resolved in the target's nearest name scope.</summary>
    public string? ElementName { get; set; }

    /// <summary>Gets or sets the synchronization direction.</summary>
    public BindingMode Mode { get; set; } = BindingMode.Default;

    /// <summary>Gets or sets when edits update the source.</summary>
    public UpdateSourceTrigger UpdateSourceTrigger { get; set; }

    /// <summary>Gets or sets the value converter.</summary>
    public IValueConverter? Converter { get; set; }

    /// <summary>Gets or sets the converter parameter.</summary>
    public object? ConverterParameter { get; set; }

    /// <summary>Gets or sets the converter culture.</summary>
    public Globalization.CultureInfo? ConverterCulture { get; set; }

    /// <inheritdoc/>
    internal override BindingExpression CreateExpression(FrameworkElement target, DependencyProperty property, bool template) => new(target, property, this, template);
}
