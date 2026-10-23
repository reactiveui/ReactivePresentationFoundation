// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>An element attribute other than a namespace declaration.</summary>
internal sealed class XamlAttribute : XamlNode
{
    /// <summary>Gets the qualified attribute name.</summary>
    internal required XamlName Name { get; init; }

    /// <summary>Gets the normalized attribute value.</summary>
    internal required string Value { get; init; }
}
