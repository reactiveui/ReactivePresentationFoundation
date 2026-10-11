// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Associates an XML namespace prefix with its namespace URI.</summary>
public class XmlNamespaceMapping : ISupportInitialize
{
    /// <summary>Stores the namespace prefix.</summary>
    private string? _prefix;

    /// <summary>Stores the namespace URI.</summary>
    private Uri? _uri;

    /// <summary>Indicates that property assignments are permitted.</summary>
    private bool _initializing;

    /// <summary>Initializes a new instance of the <see cref="XmlNamespaceMapping"/> class.</summary>
    public XmlNamespaceMapping() { }

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="XmlNamespaceMapping"/> class with a prefix and URI.</summary>
    /// <param name="prefix">The XML namespace prefix.</param>
    /// <param name="uri">The XML namespace URI.</param>
    public XmlNamespaceMapping(string prefix, Uri uri)
    {
        _prefix = prefix;
        _uri = uri;
    }

    /// <summary>Gets or sets the XML namespace prefix during initialization.</summary>
    public string Prefix
    {
        get => _prefix;
        set
        {
            VerifyInitializing(nameof(Prefix));
            if (_prefix is not null && _prefix != value)
            {
                throw new InvalidOperationException($"The 'Prefix' property of the '{GetType().Name}' type cannot be changed after it has been set.");
            }

            _prefix = value;
        }
    }

    /// <summary>Gets or sets the XML namespace URI during initialization.</summary>
    public Uri Uri
    {
        get => _uri;
        set
        {
            VerifyInitializing(nameof(Uri));
            if (_uri is not null && _uri != value)
            {
                throw new InvalidOperationException($"The 'Uri' property of the '{GetType().Name}' type cannot be changed after it has been set.");
            }

            _uri = value;
        }
    }

    /// <summary>Determines whether two namespace mappings have equal prefixes and URIs.</summary>
    /// <param name="mappingA">The first mapping.</param>
    /// <param name="mappingB">The second mapping.</param>
    /// <returns>Whether the mappings are equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2464", Justification = "WPF namespace mappings expose value equality while allowing reinitialization.")]
    public static bool operator ==(XmlNamespaceMapping mappingA, XmlNamespaceMapping mappingB) =>
        ReferenceEquals(mappingA, mappingB) ||
        (mappingA is not null && mappingB is not null && mappingA._prefix == mappingB._prefix && mappingA._uri == mappingB._uri);

    /// <summary>Determines whether two namespace mappings have different prefixes or URIs.</summary>
    /// <param name="mappingA">The first mapping.</param>
    /// <param name="mappingB">The second mapping.</param>
    /// <returns>Whether the mappings differ.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1172", Justification = "The inequality operator must negate equality without recursively invoking itself.")]
    public static bool operator !=(XmlNamespaceMapping mappingA, XmlNamespaceMapping mappingB) => !(mappingA == mappingB);

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is XmlNamespaceMapping mapping && this == mapping;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1482", Justification = "WPF namespace mapping hashing uses its current prefix and URI, including during reinitialization.")]
    public override int GetHashCode() => unchecked((_prefix?.GetHashCode() ?? 0) + (_uri?.GetHashCode() ?? 0));
#nullable restore annotations

    void ISupportInitialize.BeginInit() => _initializing = true;

    void ISupportInitialize.EndInit()
    {
        if (_prefix is null)
        {
            throw new InvalidOperationException($"The 'Prefix' property of the '{GetType().Name}' type must be set during initialization.");
        }

        if (_uri is null)
        {
            throw new InvalidOperationException($"The 'Uri' property of the '{GetType().Name}' type must be set during initialization.");
        }

        _initializing = false;
    }

    /// <summary>Ensures that a property can be assigned.</summary>
    /// <param name="propertyName">The property being assigned.</param>
    private void VerifyInitializing(string propertyName)
    {
        if (_initializing)
        {
            return;
        }

        throw new InvalidOperationException($"The '{propertyName}' property of the '{GetType().Name}' type can be set only during initialization.");
    }
}
