// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides control template behavior.</summary>
public sealed class ControlTemplate
{
    /// <summary>Initializes a new instance of the <see cref="ControlTemplate"/> class.</summary>
    public ControlTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ControlTemplate"/> class.</summary>
    /// <param name = "targetType">The targetType value.</param>
    public ControlTemplate(Type targetType)
    {
        TargetType = targetType;
    }

    /// <summary>Gets or sets the target type.</summary>
    public Type? TargetType { get; set; }

    /// <summary>Gets or sets the factory.</summary>
    public Func<Control, FrameworkElement>? Factory { get; set; }
}
