// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Automation.Text;

/// <summary>Values for HorizontalTextAlignmentAttribute.</summary>
[System.Runtime.InteropServices.ComVisible(true)]
[System.Runtime.InteropServices.Guid("1FBE7021-A1E4-4e9b-BE94-2C7DFA59D5DD")]
public enum HorizontalTextAlignment
{
    /// <summary>Text is left aligned.</summary>
    Left = 0,

    /// <summary>Text is centered.</summary>
    Centered = 1,

    /// <summary>Text is right aligned.</summary>
    Right = 2,

    /// <summary>Text is justified.</summary>
    Justified = 3,
}
