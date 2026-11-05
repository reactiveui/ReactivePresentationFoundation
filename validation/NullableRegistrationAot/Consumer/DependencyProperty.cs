// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Minimal sentinel used by the linked converter.</summary>
public static class DependencyProperty
{
    /// <summary>Gets the sentinel for an unavailable value.</summary>
    public static object UnsetValue { get; } = new();
}
