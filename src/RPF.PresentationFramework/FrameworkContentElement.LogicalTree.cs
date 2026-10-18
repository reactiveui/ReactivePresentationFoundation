// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows;

/// <summary>Provides logical traversal for nonvisual framework content.</summary>
public partial class FrameworkContentElement
{
    /// <summary>Gets the logical children supplied by a derived content model.</summary>
#nullable disable annotations
    protected internal virtual IEnumerator LogicalChildren => null;
#nullable restore annotations
}
