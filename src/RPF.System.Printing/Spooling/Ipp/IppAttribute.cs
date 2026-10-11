// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>An attribute of an IPP message: a name and one or more values of one type.</summary>
/// <remarks>
/// A value is an <see cref="int"/> for integers and enumerations, a <see cref="bool"/>, a <see cref="string"/> for every
/// kind of text, a <see cref="DateTimeOffset"/>, a pair of integers for a range, a triple for a resolution (both
/// directions and the unit), a list of attributes for a collection, and bytes for an octet string.
/// </remarks>
internal sealed class IppAttribute
{
    /// <summary>Initializes a new instance of the <see cref="IppAttribute"/> class.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="tag">The type of the values.</param>
    /// <param name="values">The values.</param>
    internal IppAttribute(string name, IppTag tag, params ReadOnlySpan<object> values)
    {
        Name = name;
        Tag = tag;
        Values = [.. values];
    }

    /// <summary>Gets the name of the attribute.</summary>
    internal string Name { get; }

    /// <summary>Gets the type of the values.</summary>
    internal IppTag Tag { get; }

    /// <summary>Gets the values.</summary>
    internal List<object> Values { get; }

    /// <summary>Gets the first value as text.</summary>
    internal string? Text => Values.Count > 0 ? Values[0] as string : null;

    /// <summary>Gets the first value as a whole number.</summary>
    internal int? Number => Values.Count > 0 && Values[0] is int number ? number : null;

    /// <summary>Gets the first value as a truth value.</summary>
    internal bool? Flag => Values.Count > 0 && Values[0] is bool flag ? flag : null;
}
