// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A public constructor target for direct XAML argument node tests.</summary>
/// <param name="first">The first argument.</param>
/// <param name="second">The second argument.</param>
public sealed class CollectionValueConstructor(string first, string second)
{
    /// <summary>Gets the first constructor argument.</summary>
    public string First { get; } = first;

    /// <summary>Gets the second constructor argument.</summary>
    public string Second { get; } = second;
}
