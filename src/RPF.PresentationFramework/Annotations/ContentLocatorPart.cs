// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Xml;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;

namespace System.Windows.Annotations;

/// <summary>Holds one part of a content locator: its type and the name-value pairs that describe it.</summary>
public sealed class ContentLocatorPart : INotifyPropertyChanged, IOwnedObject
{
    /// <summary>The name-value pairs that describe the part.</summary>
    private readonly ObservableDictionary _nameValues = new();

    /// <summary>Whether a collection owns the object.</summary>
    private readonly OwnedState _ownedState = new();

    /// <summary>The handlers of the property changed event.</summary>
    private PropertyChangedEventHandler? _propertyChanged;

    /// <summary>Initializes a new instance of the <see cref="ContentLocatorPart"/> class with a part type.</summary>
    /// <param name="partType">The part type.</param>
    public ContentLocatorPart(XmlQualifiedName partType)
    {
        ArgumentNullException.ThrowIfNull(partType);
        ArgumentException.ThrowIfNullOrEmpty(partType.Name);
        ArgumentException.ThrowIfNullOrEmpty(partType.Namespace);

        PartType = partType;
        _nameValues.PropertyChanged += OnPropertyChanged;
    }

    /// <summary>Raised when a property of the part changes.</summary>
    event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
    {
        add => _propertyChanged += value;
        remove => _propertyChanged -= value;
    }

    /// <summary>Gets the name-value pairs that describe the part.</summary>
    public IDictionary<string, string> NameValuePairs => _nameValues;

    /// <summary>Gets the type of the part.</summary>
    public XmlQualifiedName PartType { get; }

    /// <summary>Gets or sets a value indicating whether a collection owns the part.</summary>
    bool IOwnedObject.Owned
    {
        get => _ownedState.Owned;
        set => _ownedState.Owned = value;
    }

    /// <summary>Creates a deep copy of the part.</summary>
    /// <returns>The copy, which is a <see cref="ContentLocatorPart"/>.</returns>
    public object Clone()
    {
        ContentLocatorPart newPart = new(PartType);
        foreach (var pair in _nameValues)
        {
            newPart.NameValuePairs.Add(pair.Key, pair.Value);
        }

        return newPart;
    }

    /// <summary>Determines whether another object is a part of the same type with the same name-value pairs.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>True when the parts are equal.</returns>
    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(obj, this))
        {
            return true;
        }

        if (obj is not ContentLocatorPart part || !PartType.Equals(part.PartType) || part.NameValuePairs.Count != _nameValues.Count)
        {
            return false;
        }

        foreach (var pair in _nameValues)
        {
            if (!part._nameValues.TryGetValue(pair.Key, out var otherValue) || pair.Value != otherValue)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets the identity hash code of the part, as WPF does: equal parts do not share a hash code.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

    /// <summary>Determines whether a part satisfies this part as a query: equal, or when this part includes overlaps, overlapping its range.</summary>
    /// <param name="part">The part of a stored locator.</param>
    /// <returns>True when the part matches.</returns>
    internal bool Matches(ContentLocatorPart? part)
    {
        if (!IncludesOverlaps())
        {
            return Equals(part);
        }

        if (ReferenceEquals(part, this))
        {
            return true;
        }

        if (part is null || !PartType.Equals(part.PartType))
        {
            return false;
        }

        return OverlapsRangeOf(part);
    }

    /// <summary>Gets the XPath step that selects the elements of the stored XML that match this part when it is used as a query.</summary>
    /// <param name="namespaceManager">The manager that knows the prefixes of the annotation namespaces.</param>
    /// <returns>The XPath fragment.</returns>
    internal string GetQueryFragment(XmlNamespaceManager namespaceManager) =>
        IncludesOverlaps() ? GetOverlapQueryFragment(namespaceManager) : GetExactQueryFragment(namespaceManager);

    /// <summary>Gets the text that puts a prefix in front of a name.</summary>
    /// <param name="prefix">The prefix, or null for a name without namespace.</param>
    /// <returns>The prefix and a colon, or nothing.</returns>
    private static string PrefixText(string? prefix) => prefix is null ? string.Empty : $"{prefix}:";

    /// <summary>Determines whether the character range of a part is the character range of this part or overlaps it.</summary>
    /// <param name="part">The part of a stored locator.</param>
    /// <returns>True when the ranges overlap.</returns>
    private bool OverlapsRangeOf(ContentLocatorPart part)
    {
        TextSelectionProcessor.GetMaxMinLocatorPartValues(this, out var desiredStartOffset, out var desiredEndOffset);
        TextSelectionProcessor.GetMaxMinLocatorPartValues(part, out var startOffset, out var endOffset);
        if (desiredStartOffset == startOffset && desiredEndOffset == endOffset)
        {
            return true;
        }

        if (desiredStartOffset == int.MinValue)
        {
            return false;
        }

        return (startOffset >= desiredStartOffset && startOffset <= desiredEndOffset) || (startOffset < desiredStartOffset && endOffset >= desiredStartOffset);
    }

    /// <summary>Determines whether the part asks to match every part that overlaps its range.</summary>
    /// <returns>True when the overlap flag is set.</returns>
    private bool IncludesOverlaps() =>
        _nameValues.TryGetValue(TextSelectionProcessor.IncludeOverlaps, out var overlapsString) && bool.TryParse(overlapsString, out var overlaps) && overlaps;

    /// <summary>Builds the step that selects character range parts whose first segment starts in, or ends after the start of, the range of this part.</summary>
    /// <param name="namespaceManager">The namespace manager.</param>
    /// <returns>The XPath fragment.</returns>
    private string GetOverlapQueryFragment(XmlNamespaceManager namespaceManager)
    {
        var corePrefix = namespaceManager.LookupPrefix(AnnotationXml.CoreNamespace);
        var prefix = namespaceManager.LookupPrefix(PartType.Namespace);
        TextSelectionProcessor.GetMaxMinLocatorPartValues(this, out var startOffset, out var endOffset);
        var start = startOffset.ToString(NumberFormatInfo.InvariantInfo);
        var end = endOffset.ToString(NumberFormatInfo.InvariantInfo);
        const string itemName = $"@{AnnotationXml.NameAttribute}";
        const string first = $"substring-before(@{AnnotationXml.ValueAttribute},\",\")";
        const string second = $"substring-after(@{AnnotationXml.ValueAttribute},\",\")";
        var step = $"{TextSelectionProcessor.CharacterRangeElementName.Name}/{corePrefix}:{AnnotationXml.ItemElement}";
        var range = $"(({first} >= {start} and {first} <= {end}) or   ({first} < {start} and {second} >= {start}))";
        var condition = $"starts-with({itemName}, \"{TextSelectionProcessor.SegmentAttribute}\") and  {range}";
        return $"{PrefixText(prefix)}{step}[{condition}]";
    }

    /// <summary>Builds the step that selects the parts of this type that have all the name-value pairs of this part.</summary>
    /// <param name="namespaceManager">The namespace manager.</param>
    /// <returns>The XPath fragment.</returns>
    private string GetExactQueryFragment(XmlNamespaceManager namespaceManager)
    {
        var corePrefix = namespaceManager.LookupPrefix(AnnotationXml.CoreNamespace);
        var prefix = namespaceManager.LookupPrefix(PartType.Namespace);
        StringBuilder result = new();
        _ = result.Append(CultureInfo.InvariantCulture, $"{PrefixText(prefix)}{PartType.Name}");
        var and = false;
        foreach (var pair in _nameValues)
        {
            var condition = $"@{AnnotationXml.NameAttribute}=\"{pair.Key}\" and @{AnnotationXml.ValueAttribute}=\"{pair.Value}\"";
            _ = result.Append(CultureInfo.InvariantCulture, $"{(and ? "/parent::*" : string.Empty)}/{corePrefix}:{AnnotationXml.ItemElement}[{condition}]");
            and = true;
        }

        if (and)
        {
            _ = result.Append("/parent::*");
        }

        return result.ToString();
    }

    /// <summary>Reports a change of the name-value pairs.</summary>
    /// <param name="sender">The dictionary.</param>
    /// <param name="e">The change.</param>
    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) => _propertyChanged?.Invoke(this, new(nameof(NameValuePairs)));
}
