// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Creates a fresh visual tree for a data item.</summary>
public sealed class DataTemplate
{
    /// <summary>Initializes a new instance of the <see cref="DataTemplate"/> class.</summary>
    public DataTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DataTemplate"/> class.</summary>
    /// <param name="dataType">The data type described by this template.</param>
    public DataTemplate(object dataType) => DataType = dataType;

    /// <summary>Gets or sets the data type described by this template.</summary>
    public object? DataType { get; set; }

    /// <summary>Gets or sets the visual factory.</summary>
    public Func<object?, FrameworkElement>? Factory { get; set; }

    /// <summary>Creates a visual tree without a data item.</summary>
    /// <returns>The new visual tree.</returns>
    public object LoadContent() => CreateContent(null);

    /// <summary>Creates and initializes the visual tree for an item.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>The new visual tree.</returns>
    internal FrameworkElement CreateContent(object? item)
    {
        var element = Factory?.Invoke(item) ?? throw new InvalidOperationException("A data template requires a visual factory.");
        element.DataContext = item;
        return element;
    }
}
