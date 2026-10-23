// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;

namespace System.Xaml;

/// <summary>Applies construction directives and inserts collection or dictionary entries.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Converts a dictionary key to the declared key type when needed.</summary>
    /// <param name="frame">The destination dictionary.</param>
    /// <param name="key">The original key value.</param>
    /// <returns>The compatible or converted dictionary key.</returns>
    private static object ConvertDictionaryKey(ObjectFrame frame, object key)
    {
        var type = frame.Type.KeyType.UnderlyingType;
        return key is null || type?.IsInstanceOfType(key) != false
            ? key
            : TypeDescriptor.GetConverter(type).ConvertFrom(null, CultureInfo.InvariantCulture, key);
    }

    /// <summary>Applies a directive to an object's construction or scope state.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="member">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    private void AssignDirective(ObjectFrame frame, XamlMember member, object value, object key)
    {
        AssignDirectiveAlias(frame, (XamlDirective)member, value);
        if (member == XamlLanguage.Items)
        {
            AddItem(frame, key, value);
        }
        else if (member == XamlLanguage.Key)
        {
            frame.Key = value;
        }
        else if (member == XamlLanguage.Name)
        {
            _nameScope.RegisterName((string)value, frame.Instance);
        }
        else if (member == XamlLanguage.Arguments || member == XamlLanguage.PositionalParameters)
        {
            frame.Arguments.Add(value);
        }
        else if (member == XamlLanguage.Base)
        {
            AssignBaseUri(frame, value);
        }
        else if (member == XamlLanguage.FactoryMethod)
        {
            frame.FactoryMethod = (string)value;
        }
    }

    /// <summary>Applies a directive's value to its declared property alias.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="directive">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    private void AssignDirectiveAlias(ObjectFrame frame, XamlDirective directive, object value)
    {
        if (directive == XamlLanguage.Key)
        {
            return;
        }

        var property = frame.Type.GetAliasedProperty(directive);
        if (property is null)
        {
            return;
        }

        PrepareMember(frame, property);
        AssignMember(frame, property, ConvertValue(frame, property, value, property.Type), null);
    }

    /// <summary>Adds a value to a collection or dictionary with typed failure wrapping.</summary>
    /// <param name="frame">The destination collection.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    /// <param name="value">The value to insert.</param>
    private void AddItem(ObjectFrame frame, object key, object value)
    {
        try
        {
            if (frame.Type.IsDictionary)
            {
                frame.Type.Invoker.AddToDictionary(frame.Instance, ConvertDictionaryKey(frame, key), value);
            }
            else
            {
                frame.Type.Invoker.AddToCollection(frame.Instance, value);
            }
        }
        catch (Exception error)
        {
            var kind = frame.Type.IsDictionary ? "dictionary" : "collection";
            throw WriterError($"Add value to {kind} of type '{frame.Type}' threw an exception.", Unwrap(error));
        }
    }
}
