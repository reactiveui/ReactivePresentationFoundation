// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Specifies the axis along which a custom placement may slide to remain visible.</summary>
public enum PopupPrimaryAxis
{
    /// <summary>Preserves the supplied custom point while ranking visibility.</summary>
    None,
    /// <summary>Permits horizontal sliding while ranking visibility.</summary>
    Horizontal,
    /// <summary>Permits vertical sliding while ranking visibility.</summary>
    Vertical,
}
