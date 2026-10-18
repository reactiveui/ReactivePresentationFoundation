// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Runtime.InteropServices;

namespace System.Windows.Automation;

/// <summary>Indicates whether a document supports simple single-span selection, multiple selections, or no selection.</summary>
[Flags]
[ComVisible(true)]
[Guid("3d9e3d8f-bfb0-484f-84ab-93ff4280cbc4")]
public enum SupportedTextSelection
{
    /// <summary>No text selection is supported.</summary>
    None = 0,

    /// <summary>A single text selection is supported.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Single is the genuine WPF enum member name.")]
    Single = 1,

    /// <summary>Multiple text selections are supported.</summary>
    Multiple = 2,
}
