// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input.StylusPlugIns;

namespace System.Windows.Controls;

/// <summary>Dynamic renderer member of <see cref="InkCanvas"/>.</summary>
public partial class InkCanvas
{
    /// <summary>The renderer that draws ink while it is collected.</summary>
    private DynamicRenderer? _dynamicRenderer;

    /// <summary>Gets or sets the renderer that draws ink while it is being collected. Stored only; mouse input is rendered by the canvas itself.</summary>
    protected DynamicRenderer? DynamicRenderer
    {
        get
        {
            VerifyAccess();
            return _dynamicRenderer;
        }

        set
        {
            VerifyAccess();
            _dynamicRenderer = value;
        }
    }
}
