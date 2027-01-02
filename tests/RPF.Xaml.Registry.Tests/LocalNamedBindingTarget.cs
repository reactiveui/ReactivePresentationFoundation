// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Validation;

/// <summary>A locally constructed target used by a named binding.</summary>
public sealed class LocalNamedBindingTarget : FrameworkElement
{
    /// <summary>Gets the value looked up through generated metadata.</summary>
    public string Label => "local target";
}
