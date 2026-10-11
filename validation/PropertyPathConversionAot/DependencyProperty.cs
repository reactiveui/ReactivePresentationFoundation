// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Supplies the sentinel needed by the linked null-value helper.</summary>
internal static class DependencyProperty
{
    /// <summary>Gets the fixture's unavailable-value sentinel.</summary>
    internal static object UnsetValue { get; } = new();
}
