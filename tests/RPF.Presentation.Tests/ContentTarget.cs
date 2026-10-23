// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>A dependency object whose content getter lazily supplies a collection while its DP remains null.</summary>
[ContentProperty(nameof(Items))]
public sealed class ContentTarget : DependencyObject
{
    /// <summary>Identifies the nullable collection dependency property.</summary>
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(Collection<object>),
        typeof(ContentTarget),
        new(null));

    /// <summary>Gets the lazily supplied collection used when the dependency property has a null value.</summary>
    public Collection<object> Items { get; } = [];
}
