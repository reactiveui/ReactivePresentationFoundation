// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides a XAML content host for markup compatibility reader tests.</summary>
[ContentProperty(nameof(Children))]
public sealed class ProcessContentHost
{
    /// <summary>Gets child values and nested hosts parsed from XAML content.</summary>
    public ObservableCollection<object> Children { get; } = [];
}
