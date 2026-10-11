// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Minimal owner base for generated-registration verification.</summary>
public class DependencyObject
{
    /// <summary>Gets the fixture identity.</summary>
    public bool IsFixture => true;
}
