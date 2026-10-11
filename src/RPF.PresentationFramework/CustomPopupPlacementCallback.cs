// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Supplies preferred target-relative candidates for a custom transient placement.</summary>
/// <param name="popupSize">The measured popup dimensions bounded by the desktop work area.</param>
/// <param name="targetSize">The placement target rectangle's dimensions.</param>
/// <param name="offset">The configured horizontal and vertical displacements.</param>
/// <returns>The custom placement candidates in preference order.</returns>
public delegate CustomPopupPlacement[] CustomPopupPlacementCallback(Size popupSize, Size targetSize, Point offset);
