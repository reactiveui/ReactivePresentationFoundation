// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Access-key target members of <see cref="Label"/>.</summary>
public partial class Label
{
    /// <summary>Identifies the property that names the element focused by this label's access key.</summary>
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(nameof(Target), typeof(UIElement), typeof(Label), new((object)null));

    /// <summary>Gets or sets the element that receives focus when the access key is pressed.</summary>
    [TypeConverter(typeof(NameReferenceConverter))]
    public UIElement Target
    {
        get => (UIElement)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }
}
