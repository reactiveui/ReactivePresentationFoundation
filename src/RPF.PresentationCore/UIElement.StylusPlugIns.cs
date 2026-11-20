// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.StylusPlugIns;

namespace System.Windows;

/// <summary>Holds the stylus plug-ins of an element.</summary>
public partial class UIElement
{
    /// <summary>Stores the stylus plug-ins of the element, which exist once the element or a derived type asked for them.</summary>
    private StylusPlugInCollection? _stylusPlugIns;

    /// <summary>Gets the stylus plug-ins of the element when they were requested, otherwise null, without creating them.</summary>
    internal StylusPlugInCollection? ExistingStylusPlugIns => _stylusPlugIns;

    /// <summary>Gets the stylus plug-ins of the element.</summary>
    protected StylusPlugInCollection StylusPlugIns => _stylusPlugIns ??= new StylusPlugInCollection(this);
}
