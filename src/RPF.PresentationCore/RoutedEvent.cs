// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides routed event behavior.</summary>
/// <param name = "name">The name value.</param>
public sealed class RoutedEvent(string name)
{
    /// <summary>Gets the name.</summary>
    public string Name { get; } = name;
}
