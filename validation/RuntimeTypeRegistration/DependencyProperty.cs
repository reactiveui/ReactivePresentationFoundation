// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Provides the attached-owner field identity used by the registration generator.</summary>
public sealed class DependencyProperty
{
    /// <summary>Gets whether this contract represents a dependency property.</summary>
    public bool IsProperty => true;
}
