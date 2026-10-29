// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides the overridable contribution to effective enabled state.</summary>
public partial class UIElement
{
    /// <summary>Gets whether the element's implementation permits interaction.</summary>
    /// <remarks>Derived implementations must coerce <see cref="IsEnabledProperty"/> when their requirements change.</remarks>
    protected virtual bool IsEnabledCore => true;
}
