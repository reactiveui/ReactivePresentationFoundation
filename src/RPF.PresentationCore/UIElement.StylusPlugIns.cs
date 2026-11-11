// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.StylusPlugIns;

namespace System.Windows;

/// <summary>Stylus plug-in support for <see cref="UIElement"/>.</summary>
public partial class UIElement
{
    /// <summary>Stores the lazily created plug-in collection.</summary>
    private StylusPlugInCollection? _stylusPlugIns;

    /// <summary>Gets the stylus plug-ins that receive this element's stylus input.</summary>
    protected StylusPlugInCollection StylusPlugIns => _stylusPlugIns ??= new StylusPlugInCollection(this);
}
