// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Describes the panel that an items control uses to lay out its items.</summary>
public class ItemsPanelTemplate : FrameworkTemplate
{
    /// <summary>Initializes a new instance of the <see cref="ItemsPanelTemplate"/> class with no panel.</summary>
    public ItemsPanelTemplate()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ItemsPanelTemplate"/> class for a panel tree.</summary>
    /// <param name="root">The factory that creates the root panel.</param>
    public ItemsPanelTemplate(FrameworkElementFactory root)
    {
        VisualTree = root;
    }
}

#nullable restore annotations
