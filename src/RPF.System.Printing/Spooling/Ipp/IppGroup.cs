// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>A group of attributes of an IPP message: the operation attributes, or the attributes of one printer or one job.</summary>
internal sealed class IppGroup
{
    /// <summary>Initializes a new instance of the <see cref="IppGroup"/> class.</summary>
    /// <param name="tag">The kind of group.</param>
    internal IppGroup(IppTag tag) => Tag = tag;

    /// <summary>Gets the kind of group.</summary>
    internal IppTag Tag { get; }

    /// <summary>Gets the attributes of the group.</summary>
    internal List<IppAttribute> Attributes { get; } = [];

    /// <summary>Finds an attribute in a list, such as the members of a collection.</summary>
    /// <param name="attributes">The list.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The attribute; null when the list has none with this name.</returns>
    internal static IppAttribute? Find(List<IppAttribute> attributes, string name)
    {
        foreach (var attribute in attributes)
        {
            if (string.Equals(attribute.Name, name, StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Finds an attribute.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>The attribute; null when the group has none with this name.</returns>
    internal IppAttribute? Find(string name) => Find(Attributes, name);

    /// <summary>Adds an attribute.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="tag">The type of the values.</param>
    /// <param name="values">The values.</param>
    /// <returns>This group.</returns>
    internal IppGroup Add(string name, IppTag tag, params ReadOnlySpan<object> values)
    {
        Attributes.Add(new(name, tag, values));
        return this;
    }
}
