// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Implements member transitions and delayed scalar serialization.</summary>
public partial class XamlXmlWriter
{
    /// <summary>The cached whitespace characters that require literal preservation.</summary>
    private static readonly System.Buffers.SearchValues<char> s_preservedWhitespace = System.Buffers.SearchValues.Create("\t\r\n");

    /// <summary>Writes the beginning of an object member.</summary>
    /// <param name="property">The member to write.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "The canonical XamlXmlWriter override names this argument property even though the canonical base uses xamlMember.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "The canonical XamlXmlWriter override names this argument property even though the canonical base uses xamlMember.")]
    public override void WriteStartMember(XamlMember property)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(property);
        if (_objects.Count == 0 || _objects.Peek().Member is not null)
        {
            throw InvalidState(nameof(WriteStartMember));
        }

        XmlObjectFrame frame = _objects.Peek();
        if (!_settings.AssumeValidInput && !frame.Members.Add(property))
        {
            throw new XamlXmlWriterException($"The member '{property.Name}' has already been written.");
        }

        frame.Member = property;
        if (!frame.Type.IsMarkupExtension || _namespaces.Count == 0)
        {
            return;
        }

        if (frame.PendingOwner is not null)
        {
            CommitPendingObject(frame);
        }

        foreach (KeyValuePair<string, string> binding in frame.Scope)
        {
            frame.MemberScope[binding.Key] = binding.Value;
        }

        foreach (KeyValuePair<string, string> declaration in _namespaces)
        {
            frame.MemberScope[declaration.Key] = declaration.Value;
            frame.MemberDeclarations[declaration.Key] = declaration.Value;
        }

        _namespaces.Clear();
    }

    /// <summary>Writes the end of a member that has received a value.</summary>
    public override void WriteEndMember()
    {
        CheckDisposed();
        if (_objects.Count == 0 || _objects.Peek().Member is null || !_objects.Peek().HasValue)
        {
            throw InvalidState(nameof(WriteEndMember));
        }

        XmlObjectFrame frame = _objects.Peek();
        if (CanBufferMember(frame))
        {
            frame.PendingMembers.Add((frame.Member, frame.Value, frame.ValueIsMarkup));
            frame.EndMember();
            return;
        }

        if (frame.PendingOwner is not null)
        {
            CommitPendingObject(frame);
        }

        WriteCompletedMember(frame);
        frame.EndMember();
    }

    /// <summary>Writes a string value or a XAML null object.</summary>
    /// <param name="value">The string or null value.</param>
    public override void WriteValue(object value)
    {
        CheckDisposed();
        if (value is not null && value is not string)
        {
            throw new ArgumentException("Cannot write a value that is not a string.", nameof(value));
        }

        if (_objects.Count == 0 || _objects.Peek().Member is null || _objects.Peek().HasValue)
        {
            throw InvalidState(nameof(WriteValue));
        }

        if (value is null)
        {
            WriteStartObject(XamlLanguage.Null);
            WriteEndObject();
        }
        else
        {
            XmlObjectFrame frame = _objects.Peek();
            frame.Value = (string)value;
            frame.HasValue = true;
        }
    }

    /// <summary>Checks whether a member fits the buffered extension syntax.</summary>
    /// <param name="frame">The speculative extension and active member.</param>
    /// <returns>Whether the member can remain buffered.</returns>
    private static bool CanBufferMember(XmlObjectFrame frame) =>
        frame.PendingOwner is not null && frame.Value is not null &&
        frame.MemberDeclarations.Count == 0 &&
        ((!frame.Member.IsDirective && !frame.Member.IsAttachable) ||
        frame.Member == XamlLanguage.PositionalParameters || TryGetAttributePrefix(frame, out _));

    /// <summary>Quotes and escapes a literal argument in curly syntax.</summary>
    /// <param name="value">The literal argument.</param>
    /// <returns>The argument's lexical representation.</returns>
    private static string QuoteMarkupArgument(string value) =>
        value.Length == 0 || value.AsSpan().IndexOfAny("{},='\"\\ ".AsSpan()) >= 0
            ? $"\"{value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\""
            : value;

    /// <summary>Gets a qualified member name for a curly expression.</summary>
    /// <param name="frame">The extension's lexical scope.</param>
    /// <param name="member">The argument member.</param>
    /// <returns>The argument's member name.</returns>
    private static string GetMarkupMemberName(XmlObjectFrame frame, XamlMember member)
    {
        if (!member.IsDirective && !member.IsAttachable)
        {
            return member.Name;
        }

        XamlMember current = frame.Member;
        frame.Member = member;
        _ = TryGetAttributePrefix(frame, out string prefix);
        frame.Member = current;
        string name = member.IsAttachable ? $"{GetObjectName(member.DeclaringType)}.{member.Name}" : member.Name;
        return string.IsNullOrEmpty(prefix) ? name : $"{prefix}:{name}";
    }

    /// <summary>Maps one positional argument to its constructor-backed property in XML form.</summary>
    /// <param name="type">The extension whose argument is being written.</param>
    /// <returns>The property corresponding to the constructor parameter.</returns>
    private static XamlMember GetPositionalMember(XamlType type)
    {
        if (type.UnderlyingType is null)
        {
            return XamlLanguage.Initialization;
        }

        foreach (System.Reflection.ConstructorInfo constructor in RPF.XamlSchemaMemberRegistry.GetPublicConstructors(type.UnderlyingType))
        {
            System.Reflection.ParameterInfo[] parameters = constructor.GetParameters();
            if (parameters.Length != 1)
            {
                continue;
            }

            XamlMember member = FindConstructorArgumentMember(type, parameters[0].Name);
            if (member is not null)
            {
                return member;
            }
        }

        return XamlLanguage.Initialization;
    }

    /// <summary>Finds the property annotated for a particular constructor parameter.</summary>
    /// <param name="type">The extension whose properties are inspected.</param>
    /// <param name="parameterName">The constructor parameter's name.</param>
    /// <returns>The matching property, or null when no property is annotated for the parameter.</returns>
    private static XamlMember FindConstructorArgumentMember(XamlType type, string parameterName)
    {
        foreach (XamlMember member in type.GetAllMembers())
        {
            if (member.UnderlyingMember is null)
            {
                continue;
            }

            foreach (System.Reflection.CustomAttributeData attribute in member.UnderlyingMember.GetCustomAttributesData())
            {
                if (attribute.AttributeType == typeof(System.Windows.Markup.ConstructorArgumentAttribute) &&
                    string.Equals((string)attribute.ConstructorArguments[0].Value, parameterName, StringComparison.Ordinal))
                {
                    return member;
                }
            }
        }

        return null;
    }

    /// <summary>Detects whitespace that the XAML reader must preserve literally.</summary>
    /// <param name="value">The text content.</param>
    /// <returns>Whether XML space preservation is necessary.</returns>
    private static bool NeedsPreserve(string value) =>
        value.Length != 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]) ||
        value.Contains("  ", StringComparison.Ordinal) || value.AsSpan().IndexOfAny(s_preservedWhitespace) >= 0);

    /// <summary>Finds an existing object namespace binding for an attribute member.</summary>
    /// <param name="frame">The object owning the member.</param>
    /// <param name="prefix">The existing directive prefix, or null for an ordinary attribute.</param>
    /// <returns>Whether the member can use the object's current attribute section.</returns>
    private static bool TryGetAttributePrefix(XmlObjectFrame frame, out string prefix)
    {
        prefix = null;
        if (frame.Member == XamlLanguage.Initialization || frame.Member == frame.Type.ContentProperty)
        {
            return false;
        }

        if (!frame.Member.IsDirective && !frame.Member.IsAttachable)
        {
            return true;
        }

        string ns = frame.Member.IsAttachable ? frame.Member.DeclaringType.PreferredXamlNamespace : frame.Member.GetXamlNamespaces()[0];
        foreach (KeyValuePair<string, string> binding in frame.Scope)
        {
            if (binding.Value == ns)
            {
                prefix = binding.Key;
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a completed member using its available XML representation.</summary>
    /// <param name="frame">The object owning the completed member.</param>
    private void WriteCompletedMember(XmlObjectFrame frame)
    {
        if (frame.Type.IsMarkupExtension && frame.Member == XamlLanguage.PositionalParameters)
        {
            frame.Member = GetPositionalMember(frame.Type);
        }

        if (frame.MemberElement || frame.ContentStarted || (frame.Member.IsAttachable && !frame.ValueIsMarkup) ||
            frame.MemberDeclarations.Count != 0 || !TryGetAttributePrefix(frame, out string prefix))
        {
            StartMemberContent(frame);
            if (frame.MemberWrapper)
            {
                _output.WriteEndElement();
            }
        }
        else
        {
            WriteMemberAttribute(frame, prefix);
        }
    }

    /// <summary>Writes a scalar attribute whose namespace bindings are already in scope.</summary>
    /// <param name="frame">The owning object and buffered member.</param>
    /// <param name="prefix">The resolved attribute prefix.</param>
    private void WriteMemberAttribute(XmlObjectFrame frame, string prefix)
    {
        string ns = null;
        if (frame.Member.IsAttachable)
        {
            ns = frame.Member.DeclaringType.PreferredXamlNamespace;
        }
        else if (frame.Member.IsDirective && prefix.Length != 0)
        {
            ns = frame.Member.GetXamlNamespaces()[0];
        }

        string name = frame.Member.IsAttachable ? $"{GetObjectName(frame.Member.DeclaringType)}.{frame.Member.Name}" : frame.Member.Name;
        _output.WriteStartAttribute(prefix, name, ns);
        string value = frame.Value;
        _output.WriteString(!frame.ValueIsMarkup && value.StartsWith('{') ? $"{{}}{value}" : value);
        _output.WriteEndAttribute();
    }

    /// <summary>Promotes the active member from a potential attribute to content.</summary>
    /// <param name="frame">The object owning the active member.</param>
    private void StartMemberContent(XmlObjectFrame frame)
    {
        if (frame.PendingOwner is not null)
        {
            CommitPendingObject(frame);
        }

        CommitBufferedValueObject(frame);
        if (!frame.MemberElement)
        {
            bool initialization = frame.Member == XamlLanguage.Initialization || frame.Member == frame.Type.ContentProperty;
            bool preserve = initialization && frame.Value is not null && NeedsPreserve(frame.Value);
            StartObjectContent(frame);
            if (preserve)
            {
                _output.WriteAttributeString("xml", "space", XamlLanguage.Xml1998Namespace, "preserve");
            }

            frame.MemberWrapper = !initialization && frame.Member != XamlLanguage.Items;
            if (frame.MemberWrapper)
            {
                StartPropertyElement(frame);
            }

            frame.MemberElement = true;
        }

        if (frame.Value is null)
        {
            return;
        }

        _output.WriteString(frame.Value);
        frame.Value = null;
    }

    /// <summary>Writes a completed buffered extension as an object when its member requires content.</summary>
    /// <param name="frame">The member owner whose buffered value may require an object element.</param>
    private void CommitBufferedValueObject(XmlObjectFrame frame)
    {
        if (frame.ValueObject is null)
        {
            return;
        }

        XmlObjectFrame valueObject = frame.ValueObject;
        frame.ValueObject = null;
        frame.Value = null;
        frame.ValueIsMarkup = false;
        frame.HasValue = false;
        CommitPendingObject(valueObject);
        StartObjectContent(valueObject);
        _output.WriteEndElement();
    }

    /// <summary>Begins the qualified property or directive element.</summary>
    /// <param name="frame">The owning object.</param>
    private void StartPropertyElement(XmlObjectFrame frame)
    {
        XamlMember member = frame.Member;
        string ns = member.IsDirective ? member.GetXamlNamespaces()[0] : frame.Namespace;
        Dictionary<string, string> scope = frame.MemberScope.Count != 0 ? frame.MemberScope : frame.Scope;
        SortedDictionary<string, string> declarations = frame.MemberDeclarations;
        string prefix = SelectPrefix(ns, scope, true);
        string name = member.IsDirective ? member.Name : $"{GetObjectName(member.DeclaringType)}.{member.Name}";
        if (!scope.ContainsKey(prefix))
        {
            declarations[prefix] = ns;
        }

        _output.WriteStartElement(prefix, name, ns);
        foreach (KeyValuePair<string, string> declaration in declarations)
        {
            WriteDeclaration(declaration.Key, declaration.Value);
        }
    }
}
