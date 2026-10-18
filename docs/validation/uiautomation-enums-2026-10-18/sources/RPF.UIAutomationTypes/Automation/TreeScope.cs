// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows.Automation;

/// <summary>Specifies the scope for listening to events in the automation tree.</summary>
[System.Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1135", Justification = "The genuine WPF flags enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2329", Justification = "The genuine WPF flags enum has no zero-valued member.")]
public enum TreeScope
{
    /// <summary>Include the element itself.</summary>
    Element = 0x1,

    /// <summary>Include the element's immediate children.</summary>
    Children = 0x2,

    /// <summary>Include the element's descendants, including its children.</summary>
    Descendants = 0x4,

    /// <summary>Include the element's parent.</summary>
    Parent = 0x8,

    /// <summary>Include the element's ancestors, including its parent.</summary>
    Ancestors = 0x10,

    /// <summary>Include any element in the element tree.</summary>
    Subtree = Element | Children | Descendants,
}
