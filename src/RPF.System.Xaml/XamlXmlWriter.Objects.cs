// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Implements object transitions and existing collection frames.</summary>
public partial class XamlXmlWriter
{
    /// <summary>The suffix omitted from markup extension names.</summary>
    private const string ExtensionSuffix = "Extension";

    /// <summary>Writes the beginning of an object.</summary>
    /// <param name="type">The object's XAML type.</param>
    public override void WriteStartObject(XamlType type)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(type);
        CheckObjectStart();
        XmlObjectFrame pendingOwner = null;
        if (_objects.Count != 0)
        {
            XmlObjectFrame owner = _objects.Peek();
            if (CanBufferMarkupExtension(owner, type))
            {
                pendingOwner = owner;
            }
            else
            {
                // A completed curly value becomes literal content when another object follows it.
                owner.ValueObject = null;
                StartMemberContent(owner);
            }
        }

        XmlObjectFrame frame = CreateObject(type);
        if (type.IsMarkupExtension)
        {
            foreach (KeyValuePair<string, string> declaration in frame.Declarations)
            {
                if (declaration.Value == frame.Namespace)
                {
                    frame.Prefix = declaration.Key;
                    break;
                }
            }
        }

        frame.PendingOwner = pendingOwner;
        if (pendingOwner is null)
        {
            WriteObjectElement(frame);
        }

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
        if (frame.PendingOwner is not null)
        {
            string name = GetObjectName(frame.Type);
            string qualifiedName = frame.Prefix.Length == 0 ? name : $"{frame.Prefix}:{name}";
            var memberArguments = new List<string>(frame.PendingMembers.Count);
            foreach ((XamlMember member, string value, bool isMarkup) in frame.PendingMembers)
            {
                string argument = isMarkup ? value : QuoteMarkupArgument(value);
                memberArguments.Add(member == XamlLanguage.PositionalParameters ? argument : $"{GetMarkupMemberName(frame, member)}={argument}");
            }

            string arguments = string.Join(", ", memberArguments);
            frame.PendingOwner.Value = arguments.Length == 0 ? $"{{{qualifiedName}}}" : $"{{{qualifiedName} {arguments}}}";
            frame.PendingOwner.ValueIsMarkup = true;
            frame.PendingOwner.ValueObject = frame;
        }
        else if (!frame.IsGetObject)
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

    /// <summary>Gets the XML and curly-form name of a XAML type.</summary>
    /// <param name="type">The type to name.</param>
    /// <returns>The type name with the optional extension suffix omitted.</returns>
    private static string GetObjectName(XamlType type)
    {
        string name = type.UnderlyingType == typeof(System.Windows.Markup.NullExtension) ? nameof(XamlLanguage.Null) : type.Name;
        return type.IsMarkupExtension && name.EndsWith(ExtensionSuffix, StringComparison.Ordinal)
            ? name[..^ExtensionSuffix.Length]
            : name;
    }

    /// <summary>Checks whether a nested extension can use attribute syntax.</summary>
    /// <param name="owner">The object owning the active member.</param>
    /// <param name="type">The nested object's type.</param>
    /// <returns>Whether the extension can be buffered.</returns>
    private bool CanBufferMarkupExtension(XmlObjectFrame owner, XamlType type) =>
        !owner.ContentStarted && !owner.MemberElement && !owner.HasValue &&
        owner.Member != owner.Type.ContentProperty && _namespaces.Count == 0 &&
        owner.Member != XamlLanguage.Items && TryGetAttributePrefix(owner, out _) && type.IsMarkupExtension &&
        owner.Scope.ContainsValue(type.PreferredXamlNamespace);

    /// <summary>Writes the element representation of an object.</summary>
    /// <param name="frame">The object to begin.</param>
    private void WriteObjectElement(XmlObjectFrame frame)
    {
        _output.WriteStartElement(frame.Prefix, GetObjectName(frame.Type), frame.Namespace);
    }

    /// <summary>Commits an extension that can no longer use attribute syntax.</summary>
    /// <param name="frame">The speculative extension frame.</param>
    private void CommitPendingObject(XmlObjectFrame frame)
    {
        XmlObjectFrame owner = frame.PendingOwner;
        frame.PendingOwner = null;
        StartMemberContent(owner);
        WriteObjectElement(frame);
        var replay = new XmlObjectFrame(frame.Type, frame.Namespace, frame.Prefix, frame.Scope, frame.Declarations);
        foreach ((XamlMember member, string value, bool isMarkup) in frame.PendingMembers)
        {
            replay.Member = member;
            replay.Value = value;
            replay.ValueIsMarkup = isMarkup;
            WriteCompletedMember(replay);
            replay.EndMember();
        }

        frame.ContentStarted = replay.ContentStarted;
        frame.PendingMembers.Clear();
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
