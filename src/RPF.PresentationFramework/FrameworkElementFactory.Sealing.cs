// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Globalization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Xaml;
using XamlReader = System.Windows.Markup.XamlReader;

namespace System.Windows;

/// <summary>Seals factory definitions in canonical node and property order.</summary>
public partial class FrameworkElementFactory
{
    /// <summary>Allocates process-wide generated child identifiers.</summary>
    private static int _generatedNameId;

    /// <summary>Validates and seals this node before visiting its live child chain.</summary>
    internal void Seal()
    {
        if (_sealed)
        {
            return;
        }

        if (_type is null && _text is null)
        {
            throw new InvalidOperationException("Must have non-null type.");
        }

        if (_firstChild is not null && !CanReceiveContent(_type))
        {
            throw new InvalidOperationException(string.Format(CultureInfo.CurrentCulture, ContentMessage, _type.Name));
        }

        if (_name?.StartsWith(GeneratedNamePrefix, StringComparison.Ordinal) == true)
        {
            throw new InvalidOperationException($"'{_name}' ChildName is not valid. Naming pattern is reserved.");
        }

        _name = _name is null
            ? GeneratedNamePrefix + Interlocked.Increment(ref _generatedNameId).ToString(CultureInfo.InvariantCulture)
            : string.Intern(_name);

        SealValues();

        _sealed = true;
        for (var child = _firstChild; child is not null; child = child._nextSibling)
        {
            child.Seal();
        }
    }

    /// <summary>Checks the existing explicit or schema content receiver for a runtime type.</summary>
    /// <param name="type">The proposed parent type.</param>
    /// <returns>Whether the parent can consume factory children.</returns>
    private static bool CanReceiveContent(Type type) => typeof(IAddChild).IsAssignableFrom(type) ||
        typeof(TextBlock).IsAssignableFrom(type) || GetContentMember(type) is not null;

    /// <summary>Finds the existing WPF XAML schema content property.</summary>
    /// <param name="type">The parent type.</param>
    /// <returns>The content property or null when no receiver exists.</returns>
    private static XamlMember GetContentMember(Type type) => XamlReader.GetWpfSchemaContext().GetXamlType(type).ContentProperty;

    /// <summary>Seals each live property occurrence and writes it back in canonical order.</summary>
    private void SealValues()
    {
        lock (_synchronized)
        {
            for (var index = 0; index < _values.Count; index++)
            {
                var propertyValue = _values[index];
                StyleSealContext.SealValue(propertyValue.Value.Value);
                _values[index] = propertyValue;
            }
        }
    }
}
