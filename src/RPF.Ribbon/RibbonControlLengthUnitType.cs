// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.
namespace System.Windows.Controls.Ribbon;

/// <summary>Specifies the unit used by a Ribbon control length.</summary>
public enum RibbonControlLengthUnitType
{
    /// <summary>Uses automatic sizing.</summary>
    Auto = 0,

    /// <summary>Uses device independent pixels.</summary>
    Pixel = 1,

    /// <summary>Uses the number of items.</summary>
    Item = 2,

    /// <summary>Uses a weighted proportion of the available space.</summary>
    Star = 3,
}
