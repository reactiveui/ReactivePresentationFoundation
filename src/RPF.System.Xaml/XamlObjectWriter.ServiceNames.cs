// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Provides name, namespace and qualified type resolution to value operations.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Resolves names and types using the captured writer context.</summary>
    private sealed partial class WriterServiceProvider
    {
        /// <inheritdoc/>
        public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => _writer._nameScope.Entries;

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names) => GetFixupToken(names, false);

        /// <inheritdoc/>
        public object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly)
        {
            ArgumentNullException.ThrowIfNull(names);
            return new NameFixup(names, canAssignDirectly);
        }

        /// <inheritdoc/>
        public object Resolve(string name) => Resolve(name, out _);

        /// <inheritdoc/>
        public object Resolve(string name, out bool isFullyInitialized)
        {
            ArgumentNullException.ThrowIfNull(name);
            return _writer.ResolveName(name, false, out isFullyInitialized);
        }

        /// <inheritdoc/>
        public string GetNamespace(string prefix)
        {
            ArgumentNullException.ThrowIfNull(prefix);
            return _writer._namespaces.TryGetValue(prefix, out var value) ? value : null;
        }

        /// <inheritdoc/>
        public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes()
        {
            foreach (var pair in _writer._namespaces)
            {
                yield return new NamespaceDeclaration(pair.Value, pair.Key);
            }
        }

        /// <inheritdoc/>
        Type System.Windows.Markup.IXamlTypeResolver.Resolve(string qualifiedTypeName)
        {
            ArgumentNullException.ThrowIfNull(qualifiedTypeName);
            var name = XamlTypeName.Parse(qualifiedTypeName, this);
            var type = _writer._schemaContext.GetXamlType(name);
            return type?.UnderlyingType ?? throw new XamlObjectWriterException($"Cannot resolve type '{qualifiedTypeName}'.");
        }
    }
}
