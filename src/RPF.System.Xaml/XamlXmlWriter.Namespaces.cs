// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Resolves lexical namespaces without querying the output's private state.</summary>
public partial class XamlXmlWriter
{
    /// <summary>Queues a declaration for the next object in the current scope.</summary>
    /// <param name="namespaceDeclaration">The prefix and namespace to declare.</param>
    public override void WriteNamespace(NamespaceDeclaration namespaceDeclaration)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(namespaceDeclaration);
        if (namespaceDeclaration.Prefix == "xml")
        {
            throw new ArgumentException("The prefix 'xml' is reserved.", nameof(namespaceDeclaration));
        }

        if (_rootStarted && _objects.Count == 0)
        {
            throw InvalidState(nameof(WriteNamespace));
        }

        if (_objects.Count != 0 && _objects.Peek().Member is not null)
        {
            StartMemberContent(_objects.Peek());
        }

        if (_namespaces.TryAdd(namespaceDeclaration.Prefix, namespaceDeclaration.Namespace))
        {
            return;
        }

        throw new XamlXmlWriterException($"The prefix '{namespaceDeclaration.Prefix}' is already defined in current scope.");
    }

    /// <summary>Resolves a new object's type namespace and local declarations.</summary>
    /// <param name="type">The incoming type descriptor.</param>
    /// <returns>The object scope before its first XML callback.</returns>
    private XmlObjectFrame CreateObject(XamlType type)
    {
        IList<string> candidates = type.GetXamlNamespaces();
        var scope = _objects.Count == 0
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(_objects.Peek().Scope, StringComparer.Ordinal);
        var declarations = new SortedDictionary<string, string>(_namespaces, StringComparer.Ordinal);
        foreach (KeyValuePair<string, string> declaration in declarations)
        {
            scope[declaration.Key] = declaration.Value;
        }

        string ns = candidates[0];
        string prefix = SelectPrefix(ns, scope, _objects.Count == 0);
        if (!scope.TryGetValue(prefix, out string existing) || existing != ns)
        {
            scope[prefix] = ns;
            declarations[prefix] = ns;
        }

        return new(type, ns, prefix, scope, declarations);
    }

    /// <summary>Finds a matching prefix or asks the public schema callback for one.</summary>
    /// <param name="ns">The requested namespace.</param>
    /// <param name="scope">The visible bindings.</param>
    /// <param name="root">Whether the default prefix may be established for the root.</param>
    /// <returns>A usable prefix.</returns>
    private string SelectPrefix(string ns, Dictionary<string, string> scope, bool root)
    {
        foreach (KeyValuePair<string, string> binding in scope)
        {
            if (binding.Value == ns)
            {
                return binding.Key;
            }
        }

        if (root && !scope.ContainsKey(string.Empty))
        {
            return string.Empty;
        }

        string preferred = _schemaContext.GetPreferredPrefix(ns);
        string prefix = preferred;
        int suffix = 0;
        while (scope.ContainsKey(prefix))
        {
            suffix++;
            prefix = preferred + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return prefix;
    }

    /// <summary>Writes pending namespaces before the object's first content node.</summary>
    /// <param name="frame">The object whose attribute section is ending.</param>
    private void StartObjectContent(XmlObjectFrame frame)
    {
        if (frame.ContentStarted)
        {
            return;
        }

        foreach (KeyValuePair<string, string> declaration in frame.Declarations)
        {
            WriteDeclaration(declaration.Key, declaration.Value);
        }

        frame.ContentStarted = true;
    }

    /// <summary>Writes one namespace declaration using the public XML writer methods.</summary>
    /// <param name="prefix">The namespace prefix, including the empty default prefix.</param>
    /// <param name="ns">The namespace URI.</param>
    private void WriteDeclaration(string prefix, string ns)
    {
        _output.WriteStartAttribute("xmlns", prefix, null);
        _output.WriteString(ns);
        _output.WriteEndAttribute();
    }
}
