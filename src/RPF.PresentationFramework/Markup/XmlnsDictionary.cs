// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation MIT-licensed WPF XmlnsDictionary.
#nullable disable
using System.Diagnostics.CodeAnalysis;
using System.Xaml;

namespace System.Windows.Markup;

/// <summary>Stores XML prefix mappings with nested declaration scopes.</summary>
public class XmlnsDictionary : IDictionary, IXamlNamespaceResolver
{
    /// <summary>The growth factor for declaration storage.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The declaration storage, including a trailing scope marker.</summary>
    private Declaration[] _declarations;

    /// <summary>The index of the trailing scope marker.</summary>
    private int _last;

    /// <summary>The historical declaration count maintained by dictionary operations.</summary>
    private int _count;

    /// <summary>Whether mutations are prohibited.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="XmlnsDictionary"/> class.</summary>
    public XmlnsDictionary()
    {
        _declarations = new Declaration[8];
        _declarations[0].Prefix = string.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="XmlnsDictionary"/> class by copying declarations and scopes.</summary>
    /// <param name="xmlnsDictionary">The dictionary to copy. Its sealed state is not copied.</param>
    public XmlnsDictionary(XmlnsDictionary xmlnsDictionary)
        : this()
    {
        ArgumentNullException.ThrowIfNull(xmlnsDictionary);
        if (xmlnsDictionary.Count <= 0)
        {
            return;
        }

        _last = xmlnsDictionary._last;
        _declarations = new Declaration[_last + 1];
        Array.Copy(xmlnsDictionary._declarations, _declarations, _last + 1);
        for (int i = 0; i <= _last; i++)
        {
            if (_declarations[i].Uri is not null)
            {
                _count++;
            }
        }
    }

    /// <summary>Gets the declaration count maintained by additions and removals.</summary>
    public int Count => _count;

    /// <summary>Gets a value indicating whether the dictionary has a fixed size.</summary>
    public bool IsFixedSize => false;

    /// <summary>Gets a value indicating whether mutations are prohibited.</summary>
    public bool IsReadOnly => _sealed;

    /// <summary>Gets a value indicating whether access is synchronized.</summary>
    public bool IsSynchronized => _declarations.IsSynchronized;

    /// <summary>Gets a snapshot of distinct prefixes in declaration order.</summary>
    public ICollection Keys => CreateKeys();

    /// <summary>Gets a value indicating whether the dictionary is sealed.</summary>
    public bool Sealed => _sealed;

    /// <summary>Gets the synchronization root of the current declaration storage.</summary>
    public object SyncRoot => _declarations.SyncRoot;

    /// <summary>Gets a snapshot of resolved values.</summary>
    public ICollection Values => CreateTable(_last + 1).Values;

    /// <summary>Gets or sets a mapping using an object prefix.</summary>
    /// <param name="prefix">The string prefix.</param>
    /// <returns>The resolved namespace, or null.</returns>
    public object this[object prefix]
    {
        get
        {
            if (prefix is not string text)
            {
                throw StringsRequired();
            }

            return LookupNamespace(text);
        }

        set => Add(prefix, value);
    }

    /// <summary>Gets or sets the namespace for a prefix in the current scope.</summary>
    /// <param name="prefix">The XML prefix.</param>
    /// <returns>The resolved namespace, or null.</returns>
    public string this[string prefix]
    {
        get => LookupNamespace(prefix);
        set => AddNamespace(prefix, value);
    }

    /// <summary>Adds or replaces a mapping in the current scope.</summary>
    /// <param name="prefix">The string prefix.</param>
    /// <param name="xmlNamespace">The string namespace.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF parameter names are required for binary metadata parity.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF parameter names are required for binary metadata parity.")]
    public void Add(object prefix, object xmlNamespace)
    {
        if (prefix is not string text || xmlNamespace is not string uri)
        {
            throw StringsRequired();
        }

        AddNamespace(text, uri);
    }

    /// <summary>Adds or replaces a mapping in the current scope.</summary>
    /// <param name="prefix">The XML prefix.</param>
    /// <param name="xmlNamespace">The namespace URI.</param>
    public void Add(string prefix, string xmlNamespace) => AddNamespace(prefix, xmlNamespace);

    /// <summary>Clears the active declarations and declaration count.</summary>
    public void Clear()
    {
        CheckSealed();
        _last = 0;
        _count = 0;
    }

    /// <summary>Determines whether a prefix has an active declaration.</summary>
    /// <param name="key">The string prefix to find.</param>
    /// <returns>Whether a nonempty mapping exists for the prefix.</returns>
    public bool Contains(object key)
    {
        string prefix = (string)key;
        for (int i = _last - 1; i >= 0; i--)
        {
            if (_declarations[i].Prefix == prefix && _declarations[i].Uri is not null)
            {
                return prefix.Length > 0 || _declarations[i].Uri.Length > 0;
            }
        }

        return false;
    }

    /// <summary>Copies the resolved namespace entries to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination starting index.</param>
    public void CopyTo(Array array, int index)
    {
        var table = new HybridDictionary(_last + 1);
        for (int i = 0; i < _last; i++)
        {
            string prefix = _declarations[i].Prefix;
            string uri = _declarations[i].Uri;
            if (uri.Length > 0 || prefix.Length > 0)
            {
                table[prefix] = uri;
            }
            else
            {
                table.Remove(prefix);
            }
        }

        table.CopyTo(array, index);
    }

    /// <summary>Copies the resolved namespace entries to an entry array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The destination starting index.</param>
    public void CopyTo(DictionaryEntry[] array, int index) => CopyTo((Array)array, index);

    /// <summary>Gets the default namespace, or an empty string.</summary>
    /// <returns>The default namespace.</returns>
    public string DefaultNamespace() => LookupNamespace(string.Empty) ?? string.Empty;

    /// <summary>Gets the namespace associated with a prefix.</summary>
    /// <param name="prefix">The prefix to resolve.</param>
    /// <returns>The namespace, or null.</returns>
    public string GetNamespace(string prefix) => LookupNamespace(prefix);

    /// <summary>Enumerates declarations from the innermost to the outermost scope.</summary>
    /// <returns>The declarations, including shadowed and removed entries.</returns>
    public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes() => EnumerateNamespacePrefixes();

    /// <summary>Looks up the most recent nonempty namespace for a prefix.</summary>
    /// <param name="prefix">The XML prefix.</param>
    /// <returns>The resolved namespace, or null.</returns>
    public string LookupNamespace(string prefix)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        for (int i = _last - 1; i >= 0; i--)
        {
            if (_declarations[i].Prefix == prefix && !string.IsNullOrEmpty(_declarations[i].Uri))
            {
                return _declarations[i].Uri;
            }
        }

        return null;
    }

    /// <summary>Looks up the most recently declared prefix for a namespace.</summary>
    /// <param name="xmlNamespace">The namespace URI.</param>
    /// <returns>The prefix, or null.</returns>
    public string LookupPrefix(string xmlNamespace)
    {
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        for (int i = _last - 1; i >= 0; i--)
        {
            if (_declarations[i].Uri == xmlNamespace)
            {
                return _declarations[i].Prefix;
            }
        }

        return null;
    }

    /// <summary>Discards the declarations at the current scope.</summary>
    public void PopScope()
    {
        CheckSealed();
        int scope = _declarations[_last].Scope;
        int marker = _last;
        while (marker > 0 && _declarations[marker - 1].Scope == scope)
        {
            marker--;
        }

        if (_declarations[marker].Scope > 0)
        {
            _declarations[marker].Scope--;
            _declarations[marker].Prefix = string.Empty;
            _declarations[marker].Uri = null;
        }

        _last = marker;
    }

    /// <summary>Begins a nested namespace scope.</summary>
    public void PushScope()
    {
        CheckSealed();
        _declarations[_last].Scope++;
    }

    /// <summary>Removes a matching declaration in the most recent declaration scope.</summary>
    /// <param name="prefix">The string prefix.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF parameter names are required for binary metadata parity.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF parameter names are required for binary metadata parity.")]
    public void Remove(object prefix) => Remove((string)prefix);

    /// <summary>Removes a matching declaration in the most recent declaration scope.</summary>
    /// <param name="prefix">The XML prefix.</param>
    public void Remove(string prefix)
    {
        string xmlNamespace = LookupNamespace(prefix);
        CheckSealed();
        if (_last <= 0)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(xmlNamespace);
        int scope = _declarations[_last - 1].Scope;
        for (int i = _last - 1; i >= 0 && _declarations[i].Scope == scope; i--)
        {
            if (_declarations[i].Prefix == prefix && _declarations[i].Uri == xmlNamespace)
            {
                _declarations[i].Uri = null;
                _count--;
            }
        }
    }

    /// <summary>Prevents subsequent dictionary mutations.</summary>
    public void Seal() => _sealed = true;

    /// <summary>Creates a snapshot enumerator over the resolved namespace entries.</summary>
    /// <returns>The dictionary enumerator.</returns>
    protected IDictionaryEnumerator GetDictionaryEnumerator() => CreateTable(_last).GetEnumerator();

    /// <summary>Creates a snapshot enumerator over the distinct prefixes.</summary>
    /// <returns>The prefix enumerator.</returns>
    protected IEnumerator GetEnumerator() => Keys.GetEnumerator();

    /// <inheritdoc/>
    IDictionaryEnumerator IDictionary.GetEnumerator() => GetDictionaryEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Creates the exception for object arguments that are not strings.</summary>
    /// <returns>The argument exception.</returns>
    private static ArgumentException StringsRequired() => new("Keys and values in XmlnsDictionary must be strings.");

    /// <summary>Enumerates active declaration slots at the time enumeration starts.</summary>
    /// <returns>The declarations in reverse insertion order.</returns>
    private IEnumerable<NamespaceDeclaration> EnumerateNamespacePrefixes()
    {
        for (int i = _last - 1; i >= 0; i--)
        {
            yield return new NamespaceDeclaration(_declarations[i].Uri, _declarations[i].Prefix);
        }
    }

    /// <summary>Creates a snapshot of distinct active prefixes.</summary>
    /// <returns>The prefix snapshot.</returns>
    private ArrayList CreateKeys()
    {
        var prefixes = new ArrayList(_last + 1);
        for (int i = 0; i < _last; i++)
        {
            if (_declarations[i].Uri is null || prefixes.Contains(_declarations[i].Prefix))
            {
                continue;
            }

            _ = prefixes.Add(_declarations[i].Prefix);
        }

        return prefixes;
    }

    /// <summary>Creates a resolved namespace snapshot using the requested initial capacity.</summary>
    /// <param name="capacity">The initial dictionary capacity.</param>
    /// <returns>The resolved table.</returns>
    private HybridDictionary CreateTable(int capacity)
    {
        var table = new HybridDictionary(capacity);
        for (int i = 0; i < _last; i++)
        {
            if (_declarations[i].Uri is not null)
            {
                table[_declarations[i].Prefix] = _declarations[i].Uri;
            }
        }

        return table;
    }

    /// <summary>Adds a declaration while retaining the trailing scope marker.</summary>
    /// <param name="prefix">The XML prefix.</param>
    /// <param name="xmlNamespace">The namespace URI.</param>
    private void AddNamespace(string prefix, string xmlNamespace)
    {
        CheckSealed();
        ArgumentNullException.ThrowIfNull(xmlNamespace);
        ArgumentNullException.ThrowIfNull(prefix);
        int scope = _declarations[_last].Scope;
        if (_last > 0)
        {
            for (int i = _last - 1; i >= 0 && _declarations[i].Scope == scope; i--)
            {
                if (string.Equals(_declarations[i].Prefix, prefix, StringComparison.Ordinal))
                {
                    _declarations[i].Uri = xmlNamespace;
                    return;
                }
            }

            if (_last == _declarations.Length - 1)
            {
                Array.Resize(ref _declarations, _declarations.Length * GrowthFactor);
            }
        }

        _count++;
        _declarations[_last].Prefix = prefix;
        _declarations[_last].Uri = xmlNamespace;
        _last++;
        _declarations[_last].Scope = scope;
    }

    /// <summary>Rejects mutations of a sealed dictionary.</summary>
    private void CheckSealed()
    {
        if (!IsReadOnly)
        {
            return;
        }

        throw new InvalidOperationException("Cannot modify data in sealed XmlnsDictionary.");
    }

    /// <summary>A stored namespace declaration and its scope depth.</summary>
    private struct Declaration
    {
        /// <summary>Gets or sets the namespace prefix.</summary>
        public string Prefix { get; set; }

        /// <summary>Gets or sets the namespace URI, or null for a removed declaration.</summary>
        public string Uri { get; set; }

        /// <summary>Gets or sets the declaration scope depth.</summary>
        public int Scope { get; set; }
    }
}
