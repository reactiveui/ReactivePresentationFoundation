// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Implements object transitions and existing collection frames.</summary>
public partial class XamlXmlWriter
{
    /// <summary>Writes the beginning of an object.</summary>
    /// <param name="type">The object's XAML type.</param>
    public override void WriteStartObject(XamlType type)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(type);
        CheckObjectStart();
        if (_objects.Count != 0)
        {
            StartMemberContent(_objects.Peek());
        }

        XmlObjectFrame frame = CreateObject(type);
        string name = type.UnderlyingType == typeof(System.Windows.Markup.NullExtension) ? nameof(XamlLanguage.Null) : type.Name;
        _output.WriteStartElement(frame.Prefix, name, frame.Namespace);
        _objects.Push(frame);
        _namespaces.Clear();
        _rootStarted = true;
        WriteTypeArguments(frame);
    }

    /// <summary>Writes an existing collection object supplied by the current member.</summary>
    public override void WriteGetObject()
    {
        CheckDisposed();
        if (!_rootStarted)
        {
            throw new XamlXmlWriterException("Unable to call WriteObject with isObjectFromMember set to true in current state.");
        }

        if (_objects.Count == 0)
        {
            throw new InvalidOperationException("Stack empty.");
        }

        CheckObjectStart();
        XmlObjectFrame owner = _objects.Peek();
        StartMemberContent(owner);
        XamlType type = owner.Member.Type;
        if (!type.IsCollection && !type.IsDictionary)
        {
            throw new InvalidOperationException("The argument isObjectFromMember can only be set to true when the type is a collection.");
        }

        _objects.Push(new(type, owner.Namespace, owner.Prefix, owner.Scope, new(StringComparer.Ordinal), true));
        _namespaces.Clear();
    }

    /// <summary>Writes the end of the current object.</summary>
    public override void WriteEndObject()
    {
        CheckDisposed();
        if (_objects.Count == 0 || _objects.Peek().Member is not null)
        {
            throw InvalidState(nameof(WriteEndObject));
        }

        XmlObjectFrame frame = _objects.Peek();
        if (!frame.IsGetObject)
        {
            StartObjectContent(frame);
            _output.WriteEndElement();
        }

        _ = _objects.Pop();
        if (_objects.Count == 0)
        {
            Flush();
        }
        else
        {
            _objects.Peek().HasValue = true;
        }
    }

    /// <summary>Checks whether an object may begin at the current node position.</summary>
    private void CheckObjectStart()
    {
        if (_objects.Count == 0)
        {
            if (_rootStarted)
            {
                throw InvalidState("WriteObject");
            }
        }
        else if (_objects.Peek().Member is null)
        {
            throw InvalidState("WriteObject");
        }
    }

    /// <summary>Resolves generic argument names before writing their XAML directive.</summary>
    /// <param name="frame">The newly started generic object.</param>
    private void WriteTypeArguments(XmlObjectFrame frame)
    {
        if (frame.Type.TypeArguments is null || frame.Type.TypeArguments.Count == 0)
        {
            return;
        }

        var names = new List<string>(frame.Type.TypeArguments.Count);
        var scope = new Dictionary<string, string>(frame.Scope, StringComparer.Ordinal);
        var declarations = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (XamlType argument in frame.Type.TypeArguments)
        {
            names.Add(GetTypeArgumentName(argument, scope, declarations));
        }

        WriteStartMember(XamlLanguage.TypeArguments);
        foreach (KeyValuePair<string, string> binding in scope)
        {
            frame.MemberScope.Add(binding.Key, binding.Value);
        }

        foreach (KeyValuePair<string, string> declaration in declarations)
        {
            frame.MemberDeclarations.Add(declaration.Key, declaration.Value);
        }

        WriteValue(string.Join(", ", names));
        WriteEndMember();
    }

    /// <summary>Resolves the qualified XAML name of a generic argument.</summary>
    /// <param name="type">The argument descriptor.</param>
    /// <param name="scope">The namespace bindings visible within the directive.</param>
    /// <param name="declarations">The directive's newly required declarations.</param>
    /// <returns>The lexical argument name.</returns>
    private string GetTypeArgumentName(
        XamlType type,
        Dictionary<string, string> scope,
        SortedDictionary<string, string> declarations)
    {
        string ns = type.GetXamlNamespaces()[0];
        string prefix = SelectPrefix(ns, scope, true);
        if (!scope.ContainsKey(prefix))
        {
            if (prefix.Length != 0)
            {
                _ = System.Xml.XmlConvert.VerifyNCName(prefix);
            }

            scope[prefix] = ns;
            declarations[prefix] = ns;
        }

        string name = prefix.Length == 0 ? type.Name : $"{prefix}:{type.Name}";
        if (type.TypeArguments is null)
        {
            return name;
        }

        var names = new List<string>(type.TypeArguments.Count);
        foreach (XamlType argument in type.TypeArguments)
        {
            names.Add(GetTypeArgumentName(argument, scope, declarations));
        }

        return $"{name}({string.Join(", ", names)})";
    }
}
