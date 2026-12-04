// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Holds one position that is tried for a popup.</summary>
/// <param name="Index">The index of the combination or of the custom candidate; minus one when none was found.</param>
/// <param name="Translation">The position of the top left corner of the popup.</param>
/// <param name="Score">The area of the popup that is on the screen.</param>
/// <param name="AnimateFromRight">Whether the popup hangs on the right of the point it is lined up with.</param>
/// <param name="AnimateFromBottom">Whether the popup hangs below the point it is lined up with.</param>
internal readonly record struct PopupPlacementCandidate(int Index, Vector Translation, double Score, bool AnimateFromRight, bool AnimateFromBottom);
