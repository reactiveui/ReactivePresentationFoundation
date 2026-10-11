// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Supplies a target-relative custom point and its preferred sliding axis.</summary>
/// <param name="Point">The point relative to the placement target's origin.</param>
/// <param name="PrimaryAxis">The axis permitted to slide during visibility ranking.</param>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1803", Justification = "Public WPF metadata requires writable Point and PrimaryAxis properties.")]
public record struct CustomPopupPlacement(Point Point, PopupPrimaryAxis PrimaryAxis);
