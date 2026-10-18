// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Controls.Ribbon;

/// <summary>Specifies an available image size.</summary>
public enum RibbonImageSize
{
    /// <summary>The image should be collapsed.</summary>
    Collapsed = 0,

    /// <summary>Use a small image, usually 16 by 16 pixels at 96 dpi.</summary>
    Small = 1,

    /// <summary>Use a large image, usually 32 by 32 pixels at 96 dpi.</summary>
    Large = 2,
}
