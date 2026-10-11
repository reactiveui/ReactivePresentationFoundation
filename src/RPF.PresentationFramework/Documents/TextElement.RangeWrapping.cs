// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains inherited formatting values before a range changes inline ownership.</summary>
public abstract partial class TextElement
{
    /// <summary>Copies writable local properties to a runtime editing shell without copying run content.</summary>
    /// <param name="target">The newly constructed shell.</param>
    internal void CopyLocalEditingValuesTo(TextElement target)
    {
        var values = GetLocalValueEnumerator();
        while (values.MoveNext())
        {
            var property = values.Current.Property;
            if (!property.ReadOnly && property != Run.TextProperty)
            {
                target.SetValue(property, GetValue(property));
            }
        }
    }

    /// <summary>Captures the previous effective formatting throughout a connected range subtree.</summary>
    internal void PrepareRangeReparenting()
    {
        foreach (var property in FormattingProperties)
        {
            if (property.GetMetadata(GetType()) is FrameworkPropertyMetadata { Inherits: true })
            {
                InitializeInheritedObservationStorage(property);
            }
        }

        foreach (var child in Children)
        {
            child.PrepareRangeReparenting();
        }
    }
}
