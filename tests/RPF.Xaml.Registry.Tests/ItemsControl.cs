// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Controls;

/// <summary>Provides the items-source property contract for the source-linked fixture.</summary>
public sealed class ItemsControl
{
    /// <summary>Gets or sets the source.</summary>
    public IEnumerable? ItemsSource { get; set; }
}
