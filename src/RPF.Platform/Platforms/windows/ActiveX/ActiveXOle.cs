// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsOther.cs.

namespace RPF.Platform.Windows;

/// <summary>The identifiers, flags and function table slots of the OLE interfaces that hosting an ActiveX control uses; values follow the Windows SDK headers.</summary>
internal static class ActiveXOle
{
    /// <summary>The <c>DVASPECT_CONTENT</c> aspect.</summary>
    internal const uint AspectContent = 1;

    /// <summary>The <c>OLEMISC_SETCLIENTSITEFIRST</c> status bit.</summary>
    internal const int MiscSetClientSiteFirst = 0x20000;

    /// <summary>The <c>OLECONTF_EMBEDDINGS</c> flag.</summary>
    internal const uint ContainedEmbeddings = 1;

    /// <summary>The <c>OLECONTF_ONLYIFRUNNING</c> flag.</summary>
    internal const uint ContainedOnlyIfRunning = 16;

    /// <summary>The <c>XFORMCOORDS_POSITION</c> flag.</summary>
    internal const uint TransformPosition = 1;

    /// <summary>The <c>XFORMCOORDS_SIZE</c> flag.</summary>
    internal const uint TransformSize = 2;

    /// <summary>The <c>XFORMCOORDS_HIMETRICTOCONTAINER</c> flag.</summary>
    internal const uint TransformHimetricToContainer = 4;

    /// <summary>The <c>XFORMCOORDS_CONTAINERTOHIMETRIC</c> flag.</summary>
    internal const uint TransformContainerToHimetric = 8;

    /// <summary>The <c>CLSCTX_SERVER</c> context: in-process, local and remote servers.</summary>
    internal const uint ServerContext = 0x15;

    /// <summary>The <c>LOGPIXELSX</c> capability.</summary>
    internal const int LogPixelsXIndex = 88;

    /// <summary>The <c>LOGPIXELSY</c> capability.</summary>
    internal const int LogPixelsYIndex = 90;

    /// <summary>The slot of <c>IOleObject::SetClientSite</c>.</summary>
    internal const int ObjectSetClientSiteSlot = 3;

    /// <summary>The slot of <c>IOleObject::DoVerb</c>.</summary>
    internal const int ObjectDoVerbSlot = 11;

    /// <summary>The slot of <c>IOleObject::SetExtent</c>.</summary>
    internal const int ObjectSetExtentSlot = 17;

    /// <summary>The slot of <c>IOleObject::GetExtent</c>.</summary>
    internal const int ObjectGetExtentSlot = 18;

    /// <summary>The slot of <c>IOleObject::GetMiscStatus</c>.</summary>
    internal const int ObjectGetMiscStatusSlot = 22;

    /// <summary>The slot of <c>IOleWindow::GetWindow</c>.</summary>
    internal const int WindowGetWindowSlot = 3;

    /// <summary>The slot of <c>IOleInPlaceObject::InPlaceDeactivate</c>.</summary>
    internal const int InPlaceDeactivateSlot = 5;

    /// <summary>The slot of <c>IOleInPlaceObject::UIDeactivate</c>.</summary>
    internal const int InPlaceUIDeactivateSlot = 6;

    /// <summary>The slot of <c>IOleInPlaceObject::SetObjectRects</c>.</summary>
    internal const int InPlaceSetObjectRectsSlot = 7;

    /// <summary>The slot of <c>IOleInPlaceActiveObject::TranslateAccelerator</c>.</summary>
    internal const int ActiveTranslateAcceleratorSlot = 5;

    /// <summary>The slot of <c>IConnectionPointContainer::FindConnectionPoint</c>.</summary>
    internal const int ContainerFindConnectionPointSlot = 4;

    /// <summary>The slot of <c>IConnectionPoint::Advise</c>.</summary>
    internal const int PointAdviseSlot = 5;

    /// <summary>The slot of <c>IConnectionPoint::Unadvise</c>.</summary>
    internal const int PointUnadviseSlot = 6;

    /// <summary>The number of slots of <c>IOleClientSite</c>.</summary>
    internal const int ClientSiteSlots = 9;

    /// <summary>The number of slots of <c>IOleInPlaceSite</c>.</summary>
    internal const int InPlaceSiteSlots = 15;

    /// <summary>The number of slots of <c>IOleControlSite</c>.</summary>
    internal const int ControlSiteSlots = 10;

    /// <summary>The number of slots of <c>IPropertyNotifySink</c>.</summary>
    internal const int NotifySinkSlots = 5;

    /// <summary>The number of slots of <c>IOleContainer</c>.</summary>
    internal const int ContainerSlots = 6;

    /// <summary>The number of slots of <c>IOleInPlaceFrame</c>.</summary>
    internal const int FrameSlots = 15;

    /// <summary>The number of slots of <c>IEnumUnknown</c>.</summary>
    internal const int EnumUnknownSlots = 7;

    /// <summary>The <c>IID_IOleObject</c> interface.</summary>
    internal static readonly Guid IOleObject = new("00000112-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleWindow</c> interface.</summary>
    internal static readonly Guid IOleWindow = new("00000114-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleInPlaceObject</c> interface.</summary>
    internal static readonly Guid IOleInPlaceObject = new("00000113-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleInPlaceUIWindow</c> interface.</summary>
    internal static readonly Guid IOleInPlaceUIWindow = new("00000115-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleInPlaceFrame</c> interface.</summary>
    internal static readonly Guid IOleInPlaceFrame = new("00000116-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleInPlaceActiveObject</c> interface.</summary>
    internal static readonly Guid IOleInPlaceActiveObject = new("00000117-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleClientSite</c> interface.</summary>
    internal static readonly Guid IOleClientSite = new("00000118-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleInPlaceSite</c> interface.</summary>
    internal static readonly Guid IOleInPlaceSite = new("00000119-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IParseDisplayName</c> interface.</summary>
    internal static readonly Guid IParseDisplayName = new("0000011a-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleContainer</c> interface.</summary>
    internal static readonly Guid IOleContainer = new("0000011b-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IEnumUnknown</c> interface.</summary>
    internal static readonly Guid IEnumUnknown = new("00000100-0000-0000-C000-000000000046");

    /// <summary>The <c>IID_IOleControlSite</c> interface.</summary>
    internal static readonly Guid IOleControlSite = new("b196b289-bab4-101a-b69c-00aa00341d07");

    /// <summary>The <c>IID_IPropertyNotifySink</c> interface.</summary>
    internal static readonly Guid IPropertyNotifySink = new("9bfbbc02-eff1-101a-84ed-00aa00341d07");

    /// <summary>The <c>IID_IConnectionPointContainer</c> interface.</summary>
    internal static readonly Guid IConnectionPointContainer = new("b196b284-bab4-101a-b69c-00aa00341d07");

    /// <summary>The <c>IID_IOleInPlaceObjectWindowless</c> interface.</summary>
    internal static readonly Guid IOleInPlaceObjectWindowless = new("1c2056cc-5ef4-101b-8bc8-00aa003e3b29");
}
