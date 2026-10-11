// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies whether an element participates in rendering and layout.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2313", Justification = "Canonical WPF Visibility metadata requires byte storage for API and binary compatibility.")]
public enum Visibility : byte
{
    /// <summary>Renders the element and reserves layout space.</summary>
    Visible = 0,

    /// <summary>Hides the element while reserving layout space.</summary>
    Hidden = 1,

    /// <summary>Hides the element and removes its layout space.</summary>
    Collapsed = 2,
}
