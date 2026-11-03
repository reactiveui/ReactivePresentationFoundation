// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xml;

namespace System.Windows.Annotations;

/// <summary>Holds one part of a content locator: its type and the name-value pairs that describe it.</summary>
public sealed class ContentLocatorPart : INotifyPropertyChanged
{
    /// <summary>The handlers of the property changed event.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="ContentLocatorPart"/> class with a part type.</summary>
    /// <param name="partType">The part type.</param>
    public ContentLocatorPart(XmlQualifiedName partType)
    {
        ArgumentNullException.ThrowIfNull(partType);
        PartType = partType;
    }

    /// <summary>Raised when a property of the part changes.</summary>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets the name-value pairs that describe the part.</summary>
    public IDictionary<string, string> NameValuePairs { get; } = new Dictionary<string, string>();

    /// <summary>Gets the type of the part.</summary>
    public XmlQualifiedName PartType { get; }

    /// <summary>Creates a deep copy of the part, including its name-value pairs.</summary>
    /// <returns>The copy, which is a <see cref="ContentLocatorPart"/>.</returns>
    public object Clone()
    {
        var copy = new ContentLocatorPart(PartType);
        foreach (var pair in NameValuePairs)
        {
            copy.NameValuePairs.Add(pair.Key, pair.Value);
        }

        return copy;
    }

    /// <summary>Determines whether another object is a part of the same type with the same name-value pairs.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>True when the parts are equal.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is not ContentLocatorPart other ||
            !PartType.Equals(other.PartType) ||
            NameValuePairs.Count != other.NameValuePairs.Count)
        {
            return false;
        }

        foreach (var pair in NameValuePairs)
        {
            if (!other.NameValuePairs.TryGetValue(pair.Key, out var value) ||
                !string.Equals(value, pair.Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets a hash code for the part, based on its type.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => PartType.GetHashCode();
}
