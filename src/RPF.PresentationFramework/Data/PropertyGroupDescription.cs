// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Xml;

namespace System.Windows.Data;

/// <summary>Groups items by a property value, optionally transformed by a converter.</summary>
#nullable disable annotations
public class PropertyGroupDescription : GroupDescription
{
    /// <summary>Identifies application exceptions that must escape property access.</summary>
    private static readonly HashSet<Type> CriticalExceptionTypes =
    [
        typeof(StackOverflowException),
        typeof(OutOfMemoryException),
        typeof(ThreadAbortException),
        typeof(System.Security.SecurityException),
    ];

    /// <summary>Stores the shared ascending name comparer.</summary>
    private static readonly IComparer AscendingNameComparer = new NameComparer(false);

    /// <summary>Stores the shared descending name comparer.</summary>
    private static readonly IComparer DescendingNameComparer = new NameComparer(true);

    /// <summary>Stores the selected property path.</summary>
    private string _propertyName;

    /// <summary>Stores the optional group-value converter.</summary>
    private IValueConverter _converter;

    /// <summary>Stores the comparison used for string names.</summary>
    private StringComparison _stringComparison = StringComparison.Ordinal;

    /// <summary>Initializes a new instance of the <see cref="PropertyGroupDescription"/> class.</summary>
    public PropertyGroupDescription()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyGroupDescription"/> class.</summary>
    /// <param name="propertyName">The property path used to obtain the group name.</param>
    public PropertyGroupDescription(string propertyName) => _propertyName = propertyName;

    /// <summary>Initializes a new instance of the <see cref="PropertyGroupDescription"/> class.</summary>
    /// <param name="propertyName">The property path used to obtain the group name.</param>
    /// <param name="converter">The converter applied to the resolved value.</param>
    public PropertyGroupDescription(string propertyName, IValueConverter converter)
    {
        _propertyName = propertyName;
        _converter = converter;
    }

    /// <summary>Initializes a new instance of the <see cref="PropertyGroupDescription"/> class.</summary>
    /// <param name="propertyName">The property path used to obtain the group name.</param>
    /// <param name="converter">The converter applied to the resolved value.</param>
    /// <param name="stringComparison">The comparison used for string group names.</param>
    public PropertyGroupDescription(string propertyName, IValueConverter converter, StringComparison stringComparison)
        : this(propertyName, converter) => _stringComparison = stringComparison;

    /// <summary>Gets the comparer that orders groups by ascending name.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "The canonical public getter has no CompilerGeneratedAttribute.")]
    public static IComparer CompareNameAscending => AscendingNameComparer;

    /// <summary>Gets the comparer that orders groups by descending name.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "The canonical public getter has no CompilerGeneratedAttribute.")]
    public static IComparer CompareNameDescending => DescendingNameComparer;

    /// <summary>Gets or sets the property path, or null to use the item itself.</summary>
    [DefaultValue(null)]
    public string PropertyName
    {
        get => _propertyName;
        set
        {
            _propertyName = value;
            OnPropertyChanged(new(nameof(PropertyName)));
        }
    }

    /// <summary>Gets or sets the converter applied to each resolved value.</summary>
    [DefaultValue(null)]
    public IValueConverter Converter
    {
        get => _converter;
        set
        {
            _converter = value;
            OnPropertyChanged(new(nameof(Converter)));
        }
    }

    /// <summary>Gets or sets the comparison used when both group names are strings.</summary>
    [DefaultValue(StringComparison.Ordinal)]
    public StringComparison StringComparison
    {
        get => _stringComparison;
        set
        {
            _stringComparison = value;
            OnPropertyChanged(new(nameof(StringComparison)));
        }
    }

    /// <summary>Obtains the property value and applies the configured converter.</summary>
    /// <param name="item">The item to classify.</param>
    /// <param name="level">The group level passed to the converter.</param>
    /// <param name="culture">The culture passed to the converter.</param>
    /// <returns>The group name or collection of group names.</returns>
    public override object GroupNameFromItem(object item, int level, CultureInfo culture)
    {
        var value = item;
        if (!string.IsNullOrEmpty(PropertyName) && item is not null)
        {
            value = item is XmlNode node ? ReadXml(node, PropertyName) : ReadPath(item, PropertyName);
        }

        return Converter is null ? value : Converter.Convert(value, typeof(object), level, culture);
    }

    /// <summary>Compares strings using the configured comparison and other names using object equality.</summary>
    /// <param name="groupName">The existing group name.</param>
    /// <param name="itemName">The candidate item name.</param>
    /// <returns>Whether the names match.</returns>
    public override bool NamesMatch(object groupName, object itemName)
        => groupName is string left && itemName is string right
            ? string.Equals(left, right, StringComparison)
            : Equals(groupName, itemName);

    /// <summary>Extracts the immediate text nodes of the first XPath result.</summary>
    /// <param name="node">The XML item.</param>
    /// <param name="path">The XPath expression.</param>
    /// <returns>The string value of the selected node, or an empty string when no node matches.</returns>
    private static string ReadXml(XmlNode node, string path)
    {
        var selected = node.SelectSingleNode(path);
        if (selected is null)
        {
            return string.Empty;
        }

        if (selected.NodeType != XmlNodeType.Element)
        {
            return selected.Value;
        }

        var result = new System.Text.StringBuilder();
        foreach (XmlNode child in selected.ChildNodes)
        {
            if (child.NodeType == XmlNodeType.Text)
            {
                _ = result.Append(child.Value);
            }
        }

        return result.ToString();
    }

    /// <summary>Resolves CLR properties and indexers without retaining the item.</summary>
    /// <param name="item">The root item.</param>
    /// <param name="path">The property path.</param>
    /// <returns>The resolved value, or the unset sentinel when resolution fails.</returns>
    private static object ReadPath(object item, string path)
    {
        var value = item;
        var offset = 0;
        while (offset < path.Length)
        {
            if (value is null || ReferenceEquals(value, DependencyProperty.UnsetValue))
            {
                return DependencyProperty.UnsetValue;
            }

            if (path[offset] == '.')
            {
                offset++;
                continue;
            }

            try
            {
                value = ReadStep(value, path, ref offset);
            }
            catch (Exception exception) when (!IsCritical(exception))
            {
                return DependencyProperty.UnsetValue;
            }
        }

        return value;
    }

    /// <summary>Reads one property or indexer and advances the path position.</summary>
    /// <param name="value">The current object.</param>
    /// <param name="path">The property path.</param>
    /// <param name="offset">The current path position.</param>
    /// <returns>The next value.</returns>
    private static object ReadStep(object value, string path, ref int offset)
    {
        if (path[offset] == '[')
        {
            var closingBracket = path.IndexOf(']', offset + 1);
            if (closingBracket < 0)
            {
                return DependencyProperty.UnsetValue;
            }

            var indexed = ReadIndex(value, path[(offset + 1)..closingBracket].Trim());
            offset = closingBracket + 1;
            return indexed;
        }

        var end = path.IndexOfAny(['.', '['], offset);
        if (end < 0)
        {
            end = path.Length;
        }

        var property = RPF.RuntimeTypeRegistry.GetPropertiesForInstance(value)[path[offset..end].Trim()];
        offset = end;
        return property is null ? DependencyProperty.UnsetValue : property.GetValue(value);
    }

    /// <summary>Reads a single integer or converted CLR indexer argument.</summary>
    /// <param name="value">The object to index.</param>
    /// <param name="index">The index text.</param>
    /// <returns>The indexed value, or the unset sentinel when the index is unavailable.</returns>
    private static object ReadIndex(object value, string index)
    {
        if (value is IList list && int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out var position))
        {
            return position >= 0 && position < list.Count ? list[position] : DependencyProperty.UnsetValue;
        }

        PropertyInfo property = null;
        foreach (var candidate in RPF.RuntimeTypeRegistry.GetBindingIndexerCandidates(value.GetType(), null))
        {
            if (candidate.GetIndexParameters().Length == 1)
            {
                property = candidate;
                break;
            }
        }

        if (property is null)
        {
            return DependencyProperty.UnsetValue;
        }

        var indexType = property.GetIndexParameters()[0].ParameterType;
        var key = PropertyPathValueConversion.ConvertGroupIndex(indexType, index);
        return property.GetValue(value, [key]);
    }

    /// <summary>Unwraps reflection invocation failures before checking application-critical exceptions.</summary>
    /// <param name="exception">The property access exception.</param>
    /// <returns>Whether the exception must propagate to the caller.</returns>
    private static bool IsCritical(Exception exception)
    {
        while (exception is TargetInvocationException && exception.InnerException is not null)
        {
            exception = exception.InnerException;
        }

        for (var type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (CriticalExceptionTypes.Contains(type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Compares group names or standalone values with the invariant comparer.</summary>
    /// <param name="descending">Whether to reverse the comparison result.</param>
    private sealed class NameComparer(bool descending) : IComparer
    {
        /// <inheritdoc/>
        public int Compare(object x, object y)
        {
            var left = (x as CollectionViewGroup)?.Name ?? x;
            var right = (y as CollectionViewGroup)?.Name ?? y;
            var result = Comparer.DefaultInvariant.Compare(left, right);
            return descending ? -result : result;
        }
    }
}
#nullable restore annotations
