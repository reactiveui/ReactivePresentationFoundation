// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>The slots of the methods of the site and container interfaces that the tests call, as the Windows SDK headers number them.</summary>
internal static class ActiveXSiteSlots
{
    /// <summary>The slot of <c>IOleClientSite::SaveObject</c>.</summary>
    internal const int SaveObject = 3;

    /// <summary>The slot of <c>IOleClientSite::GetContainer</c>.</summary>
    internal const int GetContainer = 5;

    /// <summary>The slot of <c>IOleClientSite::ShowObject</c>.</summary>
    internal const int ShowObject = 6;

    /// <summary>The slot of <c>IOleWindow::GetWindow</c>.</summary>
    internal const int GetWindow = 3;

    /// <summary>The slot of <c>IOleInPlaceSite::CanInPlaceActivate</c>.</summary>
    internal const int CanInPlaceActivate = 5;

    /// <summary>The slot of <c>IOleInPlaceSite::OnInPlaceActivate</c>.</summary>
    internal const int OnInPlaceActivate = 6;

    /// <summary>The slot of <c>IOleInPlaceSite::OnUIActivate</c>.</summary>
    internal const int OnUIActivate = 7;

    /// <summary>The slot of <c>IOleInPlaceSite::GetWindowContext</c>.</summary>
    internal const int GetWindowContext = 8;

    /// <summary>The slot of <c>IOleInPlaceSite::OnUIDeactivate</c>.</summary>
    internal const int OnUIDeactivate = 10;

    /// <summary>The slot of <c>IOleInPlaceSite::OnInPlaceDeactivate</c>.</summary>
    internal const int OnInPlaceDeactivate = 11;

    /// <summary>The slot of <c>IOleInPlaceSite::DeactivateAndUndo</c>.</summary>
    internal const int DeactivateAndUndo = 13;

    /// <summary>The slot of <c>IOleInPlaceSite::OnPosRectChange</c>.</summary>
    internal const int OnPosRectChange = 14;

    /// <summary>The slot of <c>IOleControlSite::TransformCoords</c>.</summary>
    internal const int TransformCoords = 6;

    /// <summary>The slot of <c>IOleContainer::EnumObjects</c>.</summary>
    internal const int EnumObjects = 4;

    /// <summary>The slot of <c>IEnumUnknown::Next</c>.</summary>
    internal const int EnumNext = 3;

    /// <summary>The slot of <c>IEnumUnknown::Skip</c>.</summary>
    internal const int EnumSkip = 4;

    /// <summary>The slot of <c>IEnumUnknown::Reset</c>.</summary>
    internal const int EnumReset = 5;

    /// <summary>The slot of <c>IEnumUnknown::Clone</c>.</summary>
    internal const int EnumClone = 6;

    /// <summary>The slot of <c>IOleInPlaceFrame::GetBorder</c>.</summary>
    internal const int GetBorder = 5;

    /// <summary>The slot of <c>IOleInPlaceFrame::SetActiveObject</c>.</summary>
    internal const int SetActiveObject = 8;

    /// <summary>The slot of <c>IOleInPlaceFrame::TranslateAccelerator</c>.</summary>
    internal const int FrameTranslateAccelerator = 14;
}
