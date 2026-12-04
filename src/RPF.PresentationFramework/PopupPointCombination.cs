// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/Popup.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Names the point of the target and the point of the child that a placement lines up.</summary>
/// <param name="Target">The point of the placement target.</param>
/// <param name="Child">The point of the child of the popup.</param>
internal readonly record struct PopupPointCombination(PopupInterestPoint Target, PopupInterestPoint Child);
