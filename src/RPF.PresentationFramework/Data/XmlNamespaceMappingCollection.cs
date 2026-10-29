// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xml;

namespace System.Windows.Data;

/// <summary>Stores XML namespace mappings for data binding and markup.</summary>
[Localizability(LocalizationCategory.NeverLocalize)]
public class XmlNamespaceMappingCollection : XmlNamespaceManager, ICollection<XmlNamespaceMapping>, IAddChildInternal
{
    /// <summary>Initializes a new instance of the <see cref="XmlNamespaceMappingCollection"/> class.</summary>
    public XmlNamespaceMappingCollection()
        : base(new NameTable())
    {
    }

    /// <summary>Gets the number of visible namespace mappings.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2225", Justification = "WPF counts through its virtual nongeneric enumerator, including mapping casts.")]
    public int Count
    {
        get
        {
            int count = 0;
            foreach (XmlNamespaceMapping mapping in this)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>Gets a value indicating whether the collection is read-only.</summary>
    public bool IsReadOnly => false;

#nullable disable annotations
    /// <summary>Adds or replaces a namespace mapping.</summary>
    /// <param name="mapping">The namespace mapping to add.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF names the ICollection parameter mapping rather than item.")]
    public void Add(XmlNamespaceMapping mapping)
    {
        ValidateMapping(mapping);
        AddNamespace(mapping.Prefix, mapping.Uri.OriginalString);
    }

    /// <summary>Removes namespace mappings from the current scope.</summary>
    public void Clear()
    {
        var count = Count;
        var mappings = new XmlNamespaceMapping[count];
        CopyTo(mappings, 0);
        for (var i = 0; i < count; i++)
        {
            _ = Remove(mappings[i]);
        }
    }

    /// <summary>Determines whether a matching mapping is visible.</summary>
    /// <param name="mapping">The namespace mapping to find.</param>
    /// <returns>Whether the prefix resolves to the mapping's URI.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF names the ICollection parameter mapping rather than item.")]
    public bool Contains(XmlNamespaceMapping mapping)
    {
        ValidateMapping(mapping);
        return LookupNamespace(mapping.Prefix) == mapping.Uri.OriginalString;
    }

    /// <summary>Copies visible namespace mappings into an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The first destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2225", Justification = "WPF traverses its virtual nongeneric enumerator when copying mappings.")]
    public void CopyTo(XmlNamespaceMapping[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        foreach (XmlNamespaceMapping mapping in this)
        {
            if (arrayIndex >= array.Length)
            {
                throw new ArgumentException("The number of elements in this collection is greater than the available space from 'arrayIndex' to the end of destination 'array'.");
            }

            array[arrayIndex] = mapping;
            arrayIndex++;
        }
    }

    /// <summary>Gets an enumerator over the visible namespace mappings.</summary>
    /// <returns>An enumerator over namespace mappings.</returns>
    public override IEnumerator GetEnumerator() => ProtectedGetEnumerator();

    /// <summary>Removes a matching mapping from the current scope.</summary>
    /// <param name="mapping">The namespace mapping to remove.</param>
    /// <returns>Whether the mapping matched a visible namespace binding.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF names the ICollection parameter mapping rather than item.")]
    public bool Remove(XmlNamespaceMapping mapping)
    {
        if (!Contains(mapping))
        {
            return false;
        }

        RemoveNamespace(mapping.Prefix, mapping.Uri.OriginalString);
        return true;
    }

    /// <summary>Adds a child namespace mapping from markup.</summary>
    /// <param name="value">The namespace mapping to add.</param>
    protected virtual void AddChild(object value)
    {
        if (value is not XmlNamespaceMapping mapping)
        {
            throw new ArgumentException($"XmlDataNamespaceMappingCollection child does not have type XmlNamespaceMapping '{value.GetType()}'.", nameof(value));
        }

        Add(mapping);
    }

    /// <summary>Accepts whitespace between markup children.</summary>
    /// <param name="text">The text to process.</param>
    protected virtual void AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Gets a typed enumerator over the visible namespace mappings.</summary>
    /// <returns>A typed namespace mapping enumerator.</returns>
    protected IEnumerator<XmlNamespaceMapping> ProtectedGetEnumerator() => EnumerateMappings();

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2318", Justification = "WPF generic enumeration bypasses public GetEnumerator overrides.")]
    IEnumerator<XmlNamespaceMapping> IEnumerable<XmlNamespaceMapping>.GetEnumerator() => ProtectedGetEnumerator();

    void IAddChild.AddChild(object value) => AddChild(value);

    void IAddChild.AddText(string text) => AddText(text);

    /// <summary>Checks that a namespace mapping has a URI.</summary>
    /// <param name="mapping">The namespace mapping to validate.</param>
    private static void ValidateMapping(XmlNamespaceMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);
        if (mapping.Uri is not null)
        {
            return;
        }

        throw new ArgumentException("XmlDataNamespaceMappingCollection cannot use XmlNamespaceMapping that has null URI.", nameof(mapping));
    }

    /// <summary>Enumerates visible mappings while omitting built-in bindings.</summary>
    /// <returns>A namespace mapping enumerator.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1467", Justification = "Calling the base IEnumerator avoids recursive collection enumeration.")]
    private IEnumerator<XmlNamespaceMapping> EnumerateMappings()
    {
        var prefixes = base.GetEnumerator();
        while (prefixes.MoveNext())
        {
            string prefix = (string)prefixes.Current;
            if (prefix == "xml" || prefix == "xmlns")
            {
                continue;
            }

            string uri = LookupNamespace(prefix)!;
            if (prefix.Length != 0 || uri.Length != 0)
            {
                yield return new XmlNamespaceMapping(prefix, new Uri(uri, UriKind.RelativeOrAbsolute));
            }
        }
    }

#nullable restore annotations
}
