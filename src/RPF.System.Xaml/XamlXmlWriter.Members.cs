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
        if (frame.MemberElement || frame.ContentStarted || frame.Member.IsAttachable ||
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
        if (frame.Member == XamlLanguage.Initialization)
        {
            return false;
        }

        if (!frame.Member.IsDirective)
        {
            return true;
        }

        string ns = frame.Member.GetXamlNamespaces()[0];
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

    /// <summary>Writes a scalar attribute whose namespace bindings are already in scope.</summary>
    /// <param name="frame">The owning object and buffered member.</param>
    /// <param name="prefix">The resolved attribute prefix.</param>
    private void WriteMemberAttribute(XmlObjectFrame frame, string prefix)
    {
        string ns = frame.Member.IsDirective && prefix.Length != 0 ? frame.Member.GetXamlNamespaces()[0] : null;
        _output.WriteStartAttribute(prefix, frame.Member.Name, ns);
        string value = frame.Value;
        _output.WriteString(value.StartsWith('{') ? $"{{}}{value}" : value);
        _output.WriteEndAttribute();
    }

    /// <summary>Promotes the active member from a potential attribute to content.</summary>
    /// <param name="frame">The object owning the active member.</param>
    private void StartMemberContent(XmlObjectFrame frame)
    {
        if (!frame.MemberElement)
        {
            bool initialization = frame.Member == XamlLanguage.Initialization;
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

    /// <summary>Begins the qualified property or directive element.</summary>
    /// <param name="frame">The owning object.</param>
    private void StartPropertyElement(XmlObjectFrame frame)
    {
        XamlMember member = frame.Member;
        string ns = member.IsDirective ? member.GetXamlNamespaces()[0] : frame.Namespace;
        Dictionary<string, string> scope = frame.MemberScope.Count != 0 ? frame.MemberScope : frame.Scope;
        SortedDictionary<string, string> declarations = frame.MemberDeclarations;
        string prefix = SelectPrefix(ns, scope, true);
        string name = member.IsDirective ? member.Name : $"{member.DeclaringType.Name}.{member.Name}";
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
