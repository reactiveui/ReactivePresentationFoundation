// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf at 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

#nullable disable annotations

namespace System.Windows.Controls.Primitives;

/// <summary>Allows a virtualizing panel to communicate with an element containing a header and an items host.</summary>
public interface IHierarchicalVirtualizationAndScrollInfo
{
    /// <summary>Gets or sets the viewport and cache constraints for the control.</summary>
    HierarchicalVirtualizationConstraints Constraints { get; set; }

    /// <summary>Gets the logical and pixel desired sizes of the header.</summary>
    HierarchicalVirtualizationHeaderDesiredSizes HeaderDesiredSizes { get; }

    /// <summary>Gets or sets the desired sizes of the items.</summary>
    HierarchicalVirtualizationItemDesiredSizes ItemDesiredSizes { get; set; }

    /// <summary>Gets the panel that hosts the items for this control.</summary>
    Panel ItemsHost { get; }

    /// <summary>Gets or sets whether neighboring panels must disable virtualization.</summary>
    bool MustDisableVirtualization { get; set; }

    /// <summary>Gets or sets whether this is the background layout pass for cache regions.</summary>
    bool InBackgroundLayout { get; set; }
}

#nullable restore annotations
