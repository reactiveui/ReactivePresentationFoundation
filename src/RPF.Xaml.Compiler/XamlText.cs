// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Character data directly inside an element.</summary>
internal sealed class XamlText : XamlNode
{
    /// <summary>Gets the decoded text.</summary>
    internal required string Value { get; init; }

    /// <summary>Gets whether the text was written as a CDATA section.</summary>
    internal bool IsCData { get; init; }
}
