// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;

namespace RPF.Presentation.Tests;

/// <summary>A fixture with a public collection that has no setter.</summary>
public sealed class AccessorVisibilityCollectionRoot
{
    /// <summary>Gets the collection that XAML can populate.</summary>
    public List<string> Items { get; } = [];
}
