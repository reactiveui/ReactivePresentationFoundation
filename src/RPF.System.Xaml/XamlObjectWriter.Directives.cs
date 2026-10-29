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
        var isConnectionId = member == XamlLanguage.ConnectionId;
        if (isConnectionId)
        {
            value = ConvertConnectionIdValue(frame, member, value);
            if (frame.ConnectionValueAssigned)
            {
                throw new XamlDuplicateMemberException(member, frame.Type);
            }

            frame.ConnectionValueAssigned = true;
        }

        AssignDirectiveAlias(frame, (XamlDirective)member, value);
        if (AssignDirectiveValue(frame, member, value, key) || !isConnectionId)
        {
            return;
        }

        AssignConnectionId(frame, value);
        frame.ConnectionValueAssigned = false;
    }

    /// <summary>Applies a directive that does not require connection dispatch.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="member">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    /// <returns>Whether the directive was handled.</returns>
    private bool AssignDirectiveValue(ObjectFrame frame, XamlMember member, object value, object key)
    {
        if (member == XamlLanguage.Items)
        {
            AddItem(frame, key, value);
            return true;
        }

        if (member == XamlLanguage.Key)
        {
            frame.Key = value;
            return true;
        }

        if (member == XamlLanguage.Name)
        {
            _nameScope.RegisterName((string)value, frame.Instance);
            return true;
        }

        if (member == XamlLanguage.Arguments || member == XamlLanguage.PositionalParameters)
        {
            frame.Arguments.Add(value);
            return true;
        }

        if (member == XamlLanguage.Base)
        {
            AssignBaseUri(frame, value);
            return true;
        }

        if (member != XamlLanguage.FactoryMethod)
        {
            return false;
        }

        frame.FactoryMethod = (string)value;
        return true;
    }

    /// <summary>Dispatches a converted compiled markup connection identifier.</summary>
    /// <param name="frame">The object associated with the identifier.</param>
    /// <param name="value">The converted or original directive value.</param>
    private void AssignConnectionId(ObjectFrame frame, object value)
    {
        var connectionId = (int)value;
        if (ReadRootObjectContext() is not System.Windows.Markup.IComponentConnector connector)
        {
            return;
        }

        ConnectComponent(connector, connectionId, frame.Instance);
    }

    /// <summary>Applies the directive converter when its native conversion predicate allows it.</summary>
    /// <param name="frame">The object associated with the identifier.</param>
    /// <param name="member">The connection identifier directive.</param>
    /// <param name="value">The original directive value.</param>
    /// <returns>The converted value or the original value when conversion is unsupported.</returns>
    private object ConvertConnectionIdValue(ObjectFrame frame, XamlMember member, object value)
    {
        if (value is null)
        {
            return null;
        }

        var converter = ValueConverter(member, member.Type);
        using var scope = new AmbientValueScope(this, value);
        var service = WriterServiceProvider.Create(this, frame, member);
        try
        {
            return (_settings.IgnoreCanConvert && value is string) || converter.CanConvertFrom(service, value.GetType())
                ? converter.ConvertFrom(service, CultureInfo.InvariantCulture, value)
                : value;
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Failed to create a '{member.Name}' from the text '{value}'.", error);
        }
    }

    /// <summary>Calls the root connector for a compiled markup connection.</summary>
    /// <param name="connector">The root component connector.</param>
    /// <param name="connectionId">The compiler assigned identifier.</param>
    /// <param name="instance">The connected target.</param>
    private void ConnectComponent(System.Windows.Markup.IComponentConnector connector, int connectionId, object instance)
    {
        try
        {
            connector.Connect(connectionId, instance);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError("Set connectionId threw an exception.", error);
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
