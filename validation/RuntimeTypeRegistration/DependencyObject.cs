// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Provides the owner identity used to isolate registration generation from the full WPF graph.</summary>
public class DependencyObject
{
    /// <summary>Gets whether this contract represents a dependency owner.</summary>
    public bool IsOwner => true;
}
