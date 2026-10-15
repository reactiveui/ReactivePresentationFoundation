// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace NameCompatibilityFixture;

/// <summary>Exercises unchanged instructions compiled against Microsoft WPF reference assemblies.</summary>
public static class Entry
{
    /// <summary>The completion marker returned only after every actual property check.</summary>
    private const int Success = 31;

    /// <summary>The direct value used by the property probe.</summary>
    private const string DirectName = "DirectName";

    /// <summary>Requires the genuine public static NameProperty field, wrapper and property layers.</summary>
    /// <returns>The completion marker.</returns>
    public static int ProbeProperty()
    {
        var property = FrameworkElement.NameProperty;
        var element = new Border();
        Require(property.Name == nameof(FrameworkElement.Name) && property.PropertyType == typeof(string));
        Require(Equals(property.DefaultMetadata.DefaultValue, string.Empty));
        element.SetValue(property, DirectName);
        Require(element.Name == DirectName && Equals(element.ReadLocalValue(property), DirectName));
        element.ClearValue(property);
        Require(element.Name.Length == 0 && ReferenceEquals(element.ReadLocalValue(property), DependencyProperty.UnsetValue));
        var root = new StackPanel();
        root.RegisterName("OriginalAlias", element);
        element.Name = "RenamedElement";
        Require(ReferenceEquals(root.FindName("OriginalAlias"), element));
        return Success;
    }

    /// <summary>Requires the public metadata inheritance and documented animation-prohibition flag.</summary>
    /// <returns>The completion marker.</returns>
    public static int ProbeMetadata()
    {
        var metadata = (FrameworkPropertyMetadata)FrameworkElement.NameProperty.GetMetadata(typeof(Border));
        Require(metadata is UIPropertyMetadata { IsAnimationProhibited: true });
        Require(!metadata.AffectsMeasure && !metadata.AffectsArrange && !metadata.AffectsRender && !metadata.Inherits);
        return Success;
    }

    /// <summary>Stops the fixture at the first observable contract mismatch.</summary>
    /// <param name="condition">The observed condition.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The genuine WPF Name fixture observed a contract mismatch.");
    }
}
