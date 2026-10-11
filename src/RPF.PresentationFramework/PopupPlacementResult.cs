// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Holds the outcome of a placement.</summary>
/// <param name="Position">The position of the top left corner of the popup.</param>
/// <param name="AnimateFromRight">Whether the popup hangs on the right of the point it is lined up with.</param>
/// <param name="AnimateFromBottom">Whether the popup hangs below the point it is lined up with.</param>
/// <param name="DropOpposite">Whether left and right placements of popups that open from this one have to drop the other way.</param>
internal readonly record struct PopupPlacementResult(Point Position, bool AnimateFromRight, bool AnimateFromBottom, bool DropOpposite);
