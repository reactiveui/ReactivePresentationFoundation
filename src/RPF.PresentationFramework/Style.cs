// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines dependency-property defaults for compatible elements.</summary>
public sealed class Style
{
    /// <summary>Initializes a new instance of the <see cref="Style"/> class.</summary>
    public Style()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Style"/> class.</summary>
    /// <param name="targetType">The supported element type.</param>
    public Style(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        TargetType = targetType;
    }

    /// <summary>Initializes a new instance of the <see cref="Style"/> class.</summary>
    /// <param name="targetType">The supported element type.</param>
    /// <param name="basedOn">The inherited style.</param>
    public Style(Type targetType, Style basedOn)
        : this(targetType) => BasedOn = basedOn;

    /// <summary>Gets or sets the supported element type.</summary>
    public Type? TargetType { get; set; }

    /// <summary>Gets or sets the inherited style.</summary>
    public Style? BasedOn { get; set; }

    /// <summary>Gets property setters in application order.</summary>
    public Collection<Setter> Setters { get; } = [];

    /// <summary>Collects inherited and local setters with cycle and target validation.</summary>
    /// <param name="elementType">The element type.</param>
    /// <param name="visited">The current inheritance path.</param>
    /// <param name="values">The effective setter values.</param>
    internal void CollectValues(Type elementType, HashSet<Style> visited, Dictionary<DependencyProperty, object?> values)
    {
        if (!visited.Add(this))
        {
            throw new InvalidOperationException("Style inheritance contains a cycle.");
        }

        if (TargetType?.IsAssignableFrom(elementType) == false)
        {
            throw new InvalidOperationException("The style target type is incompatible with the element.");
        }

        if (BasedOn?.TargetType is { } baseType && TargetType is { } targetType && !baseType.IsAssignableFrom(targetType))
        {
            throw new InvalidOperationException("The base style target type is incompatible with the derived style.");
        }

        BasedOn?.CollectValues(elementType, visited, values);
        foreach (var setter in Setters)
        {
            AddSetterValue(setter, values);
        }

        _ = visited.Remove(this);
    }

    /// <summary>Validates and collects one setter.</summary>
    /// <param name="setter">The setter.</param>
    /// <param name="values">The effective setter values.</param>
    private static void AddSetterValue(Setter setter, Dictionary<DependencyProperty, object?> values)
    {
        var property = setter.Property ?? throw new InvalidOperationException("A setter requires a dependency property.");
        if (setter.Value is not null && !property.PropertyType.IsInstanceOfType(setter.Value))
        {
            throw new ArgumentException("A setter value does not match the dependency property type.");
        }

        values[property] = setter.Value;
    }
}
