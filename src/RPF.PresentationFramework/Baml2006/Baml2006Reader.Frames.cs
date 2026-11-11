// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006Reader. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Member and implicit frame handling of <see cref="Baml2006Reader"/>.</summary>
public partial class Baml2006Reader
{
    /// <summary>Determines whether the first object of a node stream sets x:Key.</summary>
    /// <param name="reader">The nodes.</param>
    /// <returns>Whether x:Key is set on the root object.</returns>
    private static bool HasKeyOnRoot(XamlReader reader)
    {
        var depth = 0;
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                depth++;
            }
            else if (reader.NodeType == XamlNodeType.EndObject)
            {
                depth--;
            }
            else if (reader.NodeType == XamlNodeType.StartMember && reader.Member == XamlLanguage.Key && depth == 1)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Validates that a property record may be written and drops an implicit frame.</summary>
    private void CommonProcessProperty()
    {
        if (_insideKey || _insideStaticResource)
        {
            return;
        }

        RemoveImplicitFrame();
        if (_frame.XamlType is null)
        {
            throw new XamlParseException("A BAML property was found outside a start element.");
        }

        _ = _frame.Member is null
            ? _frame
            : throw new XamlParseException($"BAML property {_frame.Member} is out of order.");
    }

    /// <summary>Closes an implicit collection frame or implicit member.</summary>
    private void RemoveImplicitFrame()
    {
        if (_frame.Flags == Baml2006ReaderFrameFlags.IsImplicit)
        {
            _writer.WriteEndMember();
            _writer.WriteEndObject();
            PopScope();
        }

        if (_frame.Flags != Baml2006ReaderFrameFlags.HasImplicitProperty)
        {
            return;
        }

        _writer.WriteEndMember();
        _frame.Member = null;
        _frame.Flags = Baml2006ReaderFrameFlags.None;
    }

    /// <summary>Injects the member and collection frame required before a child value.</summary>
    /// <param name="elementType">The type of the child.</param>
    /// <param name="flags">The element flags of the child.</param>
    private void InjectPropertyAndFrameIfNeeded(XamlType elementType, int flags)
    {
        if (_bufferedItemDepth == _frame.Depth)
        {
            RestoreBufferedItem();
        }

        var parentType = _frame.XamlType;
        if (parentType is null)
        {
            return;
        }

        var parentProperty = _frame.Member;
        if (parentProperty is null)
        {
            parentProperty = SelectImplicitMember(parentType);
            _frame.Member = parentProperty;
            _frame.Flags = Baml2006ReaderFrameFlags.HasImplicitProperty;
            _writer.WriteStartMember(parentProperty);
        }

        InjectCollectionFrame(parentProperty, elementType, flags);
    }

    /// <summary>Starts the retrieved collection or dictionary buffering an item needs.</summary>
    /// <param name="parentProperty">The member that receives the item.</param>
    /// <param name="elementType">The type of the item.</param>
    /// <param name="flags">The element flags of the item.</param>
    private void InjectCollectionFrame(XamlMember parentProperty, XamlType elementType, int flags)
    {
        var propertyType = parentProperty.Type;
        if (propertyType is null || !(propertyType.IsCollection || propertyType.IsDictionary)
            || parentProperty.IsDirective || (flags & RetrievedFlag) != 0)
        {
            return;
        }

        if (ShouldEmitItemsPreamble(parentProperty, elementType))
        {
            EmitItemsPreamble(propertyType);
        }
        else if (propertyType.IsDictionary && elementType.IsMarkupExtension)
        {
            StartBufferingItem();
        }
    }

    /// <summary>Chooses the member that receives an element when none was declared.</summary>
    /// <param name="parentType">The type of the parent.</param>
    /// <returns>The member.</returns>
    private XamlMember SelectImplicitMember(XamlType parentType)
    {
        if (_frame.ContentProperty is not null)
        {
            return _frame.ContentProperty;
        }

        if (parentType.ContentProperty is not null)
        {
            return parentType.ContentProperty;
        }

        if (parentType.IsCollection || parentType.IsDictionary)
        {
            return XamlLanguage.Items;
        }

        return parentType.TypeConverter is not null
            ? XamlLanguage.Initialization
            : throw new XamlParseException($"BAML record out of order for {parentType.Name}.");
    }

    /// <summary>Determines whether an item needs the retrieved collection preamble.</summary>
    /// <param name="parentProperty">The collection member.</param>
    /// <param name="elementType">The type of the item.</param>
    /// <returns>Whether the preamble is required.</returns>
    private bool ShouldEmitItemsPreamble(XamlMember parentProperty, XamlType elementType)
    {
        if (parentProperty.IsReadOnly)
        {
            return true;
        }

        if (elementType.CanAssignTo(parentProperty.Type))
        {
            return false;
        }

        return !elementType.IsMarkupExtension
            || _frame.Flags == Baml2006ReaderFrameFlags.HasImplicitProperty
            || elementType == XamlLanguage.Array;
    }

    /// <summary>Writes the retrieved collection and Items member of an implicit collection.</summary>
    /// <param name="collectionType">The collection type.</param>
    private void EmitItemsPreamble(XamlType collectionType)
    {
        PushScope();
        _frame.XamlType = collectionType;
        _writer.WriteGetObject();
        _frame.Flags = Baml2006ReaderFrameFlags.IsImplicit;
        _frame.Member = XamlLanguage.Items;
        _writer.WriteStartMember(XamlLanguage.Items);
    }

    /// <summary>Starts buffering the first markup extension item of a dictionary.</summary>
    private void StartBufferingItem()
    {
        _bufferedItemDepth = _frame.Depth;
        _bufferedItem = new(_tables.SchemaContext);
        _writers.Push(_writer);
        _writer = _bufferedItem.Writer;
    }

    /// <summary>Flushes the buffered dictionary item, adding the Items preamble when it carries a key.</summary>
    private void RestoreBufferedItem()
    {
        _writer.Close();
        _writer = _writers.Pop();
        if (HasKeyOnRoot(_bufferedItem!.GetReader()))
        {
            EmitItemsPreamble(_frame.Member!.Type);
        }

        XamlServices.Transform(_bufferedItem.GetReader(), _writer, false);
        _bufferedItemDepth = -1;
        _bufferedItem = null;
    }

    /// <summary>Gets the namespace prefix qualified name of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The prefixed name.</returns>
    private string QualifiedTypeName(XamlType type)
    {
        var namespaces = type.GetXamlNamespaces();
        for (var frame = _frame; frame is not null; frame = frame.Previous)
        {
            foreach (var xamlNamespace in namespaces)
            {
                if (frame.TryGetPrefixByNamespace(xamlNamespace, out var prefix))
                {
                    return prefix.Length == 0 ? type.Name : $"{prefix}:{type.Name}";
                }
            }
        }

        return type.Name;
    }

    /// <summary>Gets the qualified name of a property member.</summary>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The Type.Member name.</returns>
    private string QualifiedMemberName(short propertyId) =>
        $"{QualifiedTypeName(_tables.GetPropertyDeclaringType(propertyId))}.{_tables.GetPropertyName(propertyId)}";

    /// <summary>Writes an x:Type object for a type.</summary>
    /// <param name="type">The type.</param>
    private void WriteTypeObject(XamlType type)
    {
        _writer.WriteStartObject(XamlLanguage.Type);
        _writer.WriteStartMember(XamlLanguage.PositionalParameters);
        _writer.WriteValue(QualifiedTypeName(type));
        _writer.WriteEndMember();
        _writer.WriteEndObject();
    }

    /// <summary>Writes an x:Static object for a static member.</summary>
    /// <param name="text">The member text.</param>
    private void WriteStaticObject(string text)
    {
        _writer.WriteStartObject(XamlLanguage.Static);
        _writer.WriteStartMember(XamlLanguage.PositionalParameters);
        _writer.WriteValue(text);
        _writer.WriteEndMember();
        _writer.WriteEndObject();
    }
}
