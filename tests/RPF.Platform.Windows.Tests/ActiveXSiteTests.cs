// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Verifies the answers of the site and the container of an ActiveX control to the calls of a native control, which the tests make through the function tables.</summary>
public sealed class ActiveXSiteTests
{
    /// <summary>The window of the host that the control is a child of.</summary>
    private const nint ParentWindow = 0x800;

    /// <summary>The window the control creates after it was shown.</summary>
    private const nint NewWindow = 0x900;

    /// <summary>The left edge of the position of the host.</summary>
    private const int Left = 10;

    /// <summary>The top edge of the position of the host.</summary>
    private const int Top = 20;

    /// <summary>The right edge of the position of the host.</summary>
    private const int Right = 110;

    /// <summary>The bottom edge of the position of the host.</summary>
    private const int Bottom = 70;

    /// <summary>The right edge of a position the control asks for.</summary>
    private const int AskedRight = 210;

    /// <summary>The bottom edge of a position the control asks for.</summary>
    private const int AskedBottom = 170;

    /// <summary>A length in HIMETRIC units that is 96 pixels at 96 pixels per inch.</summary>
    private const int HimetricLength = 2540;

    /// <summary>A length of 96 pixels.</summary>
    private const int PixelLength = 96;

    /// <summary>The pixels per inch of a high resolution screen.</summary>
    private const int HighResolution = 192;

    /// <summary>The <c>OLECONTF_OTHERS</c> flag, which asks for neither embeddings nor running objects.</summary>
    private const uint ContainedOthers = 4;

    /// <summary>The site answers <c>QueryInterface</c> with the interface that was asked for, one identity for <c>IUnknown</c>, and no interface for an unknown id.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task QueryInterfaceHandsOutTheMatchingInterface()
    {
        using var scene = new Scene();
        var site = scene.Control.Site.ClientSitePointer;
        var inPlace = scene.InPlaceSite();
        var controlSite = ActiveXCalls.QueryInterface(site, ActiveXOle.IOleControlSite);
        var sink = ActiveXCalls.QueryInterface(site, ActiveXOle.IPropertyNotifySink);
        await Assert.That(inPlace).IsNotEqualTo((nint)0);
        await Assert.That(inPlace).IsNotEqualTo(site);
        await Assert.That(controlSite).IsNotEqualTo(site);
        await Assert.That(sink).IsEqualTo(scene.Control.Site.NotifySinkPointer);
        await Assert.That(ActiveXCalls.QueryInterface(inPlace, OleConstants.IUnknown)).IsEqualTo(site);
        await Assert.That(ActiveXCalls.QueryInterface(inPlace, ActiveXOle.IOleWindow)).IsEqualTo(inPlace);
        await Assert.That(ActiveXCalls.QueryInterface(site, OleConstants.IDataObject)).IsEqualTo((nint)0);
        _ = ComClient.Release(controlSite);
        _ = ComClient.Release(sink);
    }

    /// <summary>The site accepts in-place activation, refuses what a plain container does not support and undoes with a deactivation of the interface.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SimpleCallsAnswerLikeTheWpfSite()
    {
        using var scene = new Scene();
        var site = scene.Control.Site.ClientSitePointer;
        var inPlace = scene.InPlaceSite();
        await Assert.That(ActiveXCalls.Call(inPlace, ActiveXSiteSlots.CanInPlaceActivate)).IsEqualTo(OleConstants.Ok);
        await Assert.That(ActiveXCalls.Call(site, ActiveXSiteSlots.SaveObject)).IsEqualTo(OleConstants.NotImplemented);
        await Assert.That(ActiveXCalls.Call(inPlace, ActiveXSiteSlots.DeactivateAndUndo)).IsEqualTo(OleConstants.Ok);
        await Assert.That(scene.Fake.Calls).IsEquivalentTo(["UIDeactivate"]);
    }

    /// <summary>The client site returns the container of the host, and the container answers <c>IOleContainer</c>.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheClientSiteReturnsItsContainer()
    {
        using var scene = new Scene();
        var (result, container) = ActiveXCalls.CallForPointer(scene.Control.Site.ClientSitePointer, ActiveXSiteSlots.GetContainer);
        var again = ActiveXCalls.QueryInterface(container, ActiveXOle.IOleContainer);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(container).IsEqualTo(scene.Control.Site.Container.ContainerPointer);
        await Assert.That(again).IsEqualTo(container);
        _ = ComClient.Release(container);
        _ = ComClient.Release(again);
    }

    /// <summary>The window of the in-place site is the parent window of the host, and a missing result pointer is refused.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheInPlaceSiteWindowIsTheParentWindow()
    {
        using var scene = new Scene();
        var (result, window) = ActiveXCalls.CallForPointer(scene.InPlaceSite(), ActiveXSiteSlots.GetWindow);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(window).IsEqualTo(ParentWindow);
        await Assert.That(ActiveXCalls.CallWithNull(scene.InPlaceSite(), ActiveXSiteSlots.GetWindow)).IsEqualTo(OleConstants.InvalidPointer);
    }

    /// <summary>The window context hands out the frame of the container, no document window, the bounds of the host as position and clip, and the frame information.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheWindowContextDescribesTheHost()
    {
        using var scene = new Scene();
        scene.Owner.Bounds = new(Left, Top, Right, Bottom);
        var context = ActiveXCalls.GetWindowContext(scene.InPlaceSite(), withInfo: true, scene.Control.Site.Container.FramePointer);
        var expected = new NativeRect { Left = Left, Top = Top, Right = Right, Bottom = Bottom };
        await Assert.That(context.Result).IsEqualTo(OleConstants.Ok);
        await Assert.That(context.FrameIsExpected).IsTrue();
        await Assert.That(context.HasNoDocument).IsTrue();
        await Assert.That(context.Position).IsEqualTo(expected);
        await Assert.That(context.Clip).IsEqualTo(expected);
        await Assert.That(context.Info.Size).IsEqualTo(OleInPlaceFrameInfoSize());
        await Assert.That(context.Info.IsMdiApplication).IsEqualTo(0);
        await Assert.That(context.Info.FrameWindow).IsEqualTo(ParentWindow);
        await Assert.That(context.Info.Accelerators).IsEqualTo((nint)0);
        await Assert.That(context.Info.AcceleratorCount).IsEqualTo(0U);
        var withoutInfo = ActiveXCalls.GetWindowContext(scene.InPlaceSite(), withInfo: false, scene.Control.Site.Container.FramePointer);
        await Assert.That(withoutInfo.Result).IsEqualTo(OleConstants.Ok);
        await Assert.That(withoutInfo.FrameIsExpected).IsTrue();
    }

    /// <summary>In-place activation moves the host to the in-place state and gives the control the position the host already has.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InPlaceActivationUpdatesTheStateAndThePosition()
    {
        using var scene = new Scene();
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnInPlaceActivate);
        await Assert.That(scene.Owner.State).IsEqualTo(ActiveXHostState.InPlaceActive);
        await Assert.That(scene.Fake.Calls).IsEmpty();
        scene.Owner.Bounds = new(Left, Top, Right, Bottom);
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnInPlaceActivate);
        await Assert.That(scene.Fake.Calls).IsEquivalentTo(["SetObjectRects"]);
        await Assert.That(scene.Fake.LastPosition).IsEqualTo(new NativeRect { Left = Left, Top = Top, Right = Right, Bottom = Bottom });
    }

    /// <summary>The user interface activates and deactivates through the container, and in-place deactivation from the interface state ends in the running state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UserInterfaceStatesFollowTheNotifications()
    {
        using var scene = new Scene();
        var container = scene.Control.Site.Container;
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnUIActivate);
        await Assert.That(scene.Owner.State).IsEqualTo(ActiveXHostState.UIActive);
        await Assert.That(container.IsUIActive).IsTrue();
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnUIDeactivate, 0);
        await Assert.That(scene.Owner.State).IsEqualTo(ActiveXHostState.InPlaceActive);
        await Assert.That(container.IsUIActive).IsFalse();
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnUIActivate);
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnInPlaceDeactivate);
        await Assert.That(scene.Owner.State).IsEqualTo(ActiveXHostState.Running);
        await Assert.That(container.IsUIActive).IsFalse();
    }

    /// <summary>A deactivation of the interface does not lower a state that is already below it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task UiDeactivationKeepsALowerState()
    {
        using var scene = new Scene();
        scene.Owner.State = ActiveXHostState.Running;
        _ = ActiveXCalls.Call(scene.InPlaceSite(), ActiveXSiteSlots.OnUIDeactivate, 0);
        await Assert.That(scene.Owner.State).IsEqualTo(ActiveXHostState.Running);
    }

    /// <summary>When the control shows an object with a new window, the host adopts the window and gives the control its position again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ShowObjectAdoptsANewWindow()
    {
        using var scene = new Scene();
        var site = scene.Control.Site.ClientSitePointer;
        scene.Fake.WindowHandle = NewWindow;
        scene.Owner.State = ActiveXHostState.Running;
        await Assert.That(ActiveXCalls.Call(site, ActiveXSiteSlots.ShowObject)).IsEqualTo(OleConstants.Ok);
        await Assert.That(scene.Owner.Attached).IsEmpty();
        scene.Owner.State = ActiveXHostState.InPlaceActive;
        scene.Owner.Bounds = new(Left, Top, Right, Bottom);
        await Assert.That(ActiveXCalls.Call(site, ActiveXSiteSlots.ShowObject)).IsEqualTo(OleConstants.Ok);
        await Assert.That(scene.Owner.Attached).IsEquivalentTo([NewWindow]);
        await Assert.That(scene.Fake.Calls).IsEquivalentTo(["SetObjectRects"]);
        await Assert.That(ActiveXCalls.Call(site, ActiveXSiteSlots.ShowObject)).IsEqualTo(OleConstants.Ok);
        await Assert.That(scene.Owner.Attached).IsEquivalentTo([NewWindow]);
    }

    /// <summary>A windowless control, which has no window to show, makes the call fail.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ShowObjectRejectsAWindowlessControl()
    {
        using var scene = new Scene();
        scene.Owner.State = ActiveXHostState.InPlaceActive;
        scene.Fake.GetWindowResult = OleConstants.NotImplemented;
        await Assert.That(ActiveXCalls.Call(scene.Control.Site.ClientSitePointer, ActiveXSiteSlots.ShowObject)).IsEqualTo(OleConstants.Ok);
        scene.Fake.IsWindowless = true;
        await Assert.That(ActiveXCalls.Call(scene.Control.Site.ClientSitePointer, ActiveXSiteSlots.ShowObject)).IsEqualTo(OleConstants.Unexpected);
    }

    /// <summary>A control that asks for a new position gets it as position and clip, and the host remembers it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task APositionChangeIsAppliedAndRemembered()
    {
        using var scene = new Scene();
        var asked = new NativeRect { Left = Left, Top = Top, Right = AskedRight, Bottom = AskedBottom };
        var result = ActiveXCalls.OnPosRectChange(scene.InPlaceSite(), asked);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(scene.Fake.LastPosition).IsEqualTo(asked);
        await Assert.That(scene.Fake.LastClip).IsEqualTo(asked);
        await Assert.That(scene.Owner.Bounds).IsEqualTo(new(Left, Top, AskedRight, AskedBottom));
        await Assert.That(ActiveXCalls.CallWithNull(scene.InPlaceSite(), ActiveXSiteSlots.OnPosRectChange)).IsEqualTo(OleConstants.InvalidPointer);
    }

    /// <summary>Coordinates convert from HIMETRIC units to pixels for sizes and positions at the resolution of the screen.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TransformCoordsConvertsToPixels()
    {
        using var scene = new Scene();
        var controlSite = ActiveXCalls.QueryInterface(scene.Control.Site.ClientSitePointer, ActiveXOle.IOleControlSite);
        PointL himetric = new() { X = HimetricLength, Y = HimetricLength };
        var size = ActiveXCalls.TransformCoords(controlSite, himetric, default, ActiveXOle.TransformSize | ActiveXOle.TransformHimetricToContainer);
        scene.Api.PixelsX = HighResolution;
        var position = ActiveXCalls.TransformCoords(controlSite, himetric, default, ActiveXOle.TransformPosition | ActiveXOle.TransformHimetricToContainer);
        await Assert.That(size.Result).IsEqualTo(OleConstants.Ok);
        await Assert.That(size.Container).IsEqualTo(new PointF { X = PixelLength, Y = PixelLength });
        await Assert.That(position.Container).IsEqualTo(new PointF { X = HighResolution, Y = PixelLength });
        _ = ComClient.Release(controlSite);
    }

    /// <summary>Coordinates convert from pixels to HIMETRIC units, and flags without a direction or a kind are invalid.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TransformCoordsConvertsToHimetricAndRejectsBadFlags()
    {
        using var scene = new Scene();
        var controlSite = ActiveXCalls.QueryInterface(scene.Control.Site.ClientSitePointer, ActiveXOle.IOleControlSite);
        PointF pixels = new() { X = PixelLength, Y = PixelLength };
        var back = ActiveXCalls.TransformCoords(controlSite, default, pixels, ActiveXOle.TransformPosition | ActiveXOle.TransformContainerToHimetric);
        var noKind = ActiveXCalls.TransformCoords(controlSite, default, pixels, ActiveXOle.TransformHimetricToContainer);
        var noDirection = ActiveXCalls.TransformCoords(controlSite, default, pixels, ActiveXOle.TransformPosition);
        await Assert.That(back.Result).IsEqualTo(OleConstants.Ok);
        await Assert.That(back.Himetric).IsEqualTo(new PointL { X = HimetricLength, Y = HimetricLength });
        await Assert.That(noKind.Result).IsEqualTo(OleConstants.InvalidArgument);
        await Assert.That(noDirection.Result).IsEqualTo(OleConstants.InvalidArgument);
        _ = ComClient.Release(controlSite);
    }

    /// <summary>The container enumerates the control as an embedded object only when it is asked for embeddings, or for running objects while it runs.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EnumObjectsListsTheControlAsAnEmbedding()
    {
        using var scene = new Scene();
        var container = scene.Control.Site.Container.ContainerPointer;
        await Assert.That(Count(container, ActiveXOle.ContainedEmbeddings)).IsEqualTo(1);
        await Assert.That(Count(container, ContainedOthers)).IsEqualTo(0);
        await Assert.That(Count(container, ActiveXOle.ContainedOnlyIfRunning)).IsEqualTo(0);
        scene.Owner.State = ActiveXHostState.Running;
        await Assert.That(Count(container, ActiveXOle.ContainedOnlyIfRunning)).IsEqualTo(1);
        await Assert.That(ActiveXCalls.EnumObjectsWithNull(container, ActiveXOle.ContainedEmbeddings)).IsEqualTo(OleConstants.InvalidPointer);
    }

    /// <summary>The enumerator gives the control with its own reference, skips, resets and clones at the same place.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheEnumeratorWalksSkipsResetsAndClones()
    {
        using var scene = new Scene();
        var (_, enumerator) = ActiveXCalls.EnumObjects(scene.Control.Site.Container.ContainerPointer, ActiveXOle.ContainedEmbeddings);
        var first = ActiveXCalls.Next(enumerator, reportCount: true);
        _ = ComClient.Release(first.Item);
        var end = ActiveXCalls.Next(enumerator, reportCount: true);
        _ = ActiveXCalls.Call(enumerator, ActiveXSiteSlots.EnumReset);
        var (cloneResult, clone) = ActiveXCalls.CallForPointer(enumerator, ActiveXSiteSlots.EnumClone);
        var skip = ActiveXCalls.Call(clone, ActiveXSiteSlots.EnumSkip, 1);
        var cloneEnd = ActiveXCalls.Next(clone, reportCount: false);
        var resetFirst = ActiveXCalls.Next(enumerator, reportCount: false);
        _ = ComClient.Release(resetFirst.Item);
        _ = ComClient.Release(clone);
        _ = ComClient.Release(enumerator);
        await Assert.That(first.Result).IsEqualTo(OleConstants.Ok);
        await Assert.That(first.Fetched).IsEqualTo(1U);
        await Assert.That(first.Item).IsEqualTo(scene.Fake.Pointer);
        await Assert.That(end.Result).IsEqualTo(OleConstants.False);
        await Assert.That(end.Fetched).IsEqualTo(0U);
        await Assert.That(cloneResult).IsEqualTo(OleConstants.Ok);
        await Assert.That(skip).IsEqualTo(OleConstants.False);
        await Assert.That(cloneEnd.Result).IsEqualTo(OleConstants.False);
        await Assert.That(resetFirst.Result).IsEqualTo(OleConstants.Ok);
    }

    /// <summary>The frame of the container is the parent window and refuses the borders a control may ask for.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheFrameAnswersLikeTheWpfContainer()
    {
        using var scene = new Scene();
        var frame = scene.Control.Site.Container.FramePointer;
        var (result, window) = ActiveXCalls.CallForPointer(frame, ActiveXSiteSlots.GetWindow);
        var uiWindow = ActiveXCalls.QueryInterface(frame, ActiveXOle.IOleInPlaceUIWindow);
        var identity = ActiveXCalls.QueryInterface(frame, OleConstants.IUnknown);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(window).IsEqualTo(ParentWindow);
        await Assert.That(ActiveXCalls.CallWithNull(frame, ActiveXSiteSlots.GetBorder)).IsEqualTo(OleConstants.NotImplemented);
        await Assert.That(uiWindow).IsEqualTo(frame);
        await Assert.That(identity).IsEqualTo(scene.Control.Site.Container.ContainerPointer);
        _ = ComClient.Release(uiWindow);
        _ = ComClient.Release(identity);
    }

    /// <summary>Gets the size that the control reports in the frame information.</summary>
    /// <returns>The size of the structure in bytes.</returns>
    private static unsafe uint OleInPlaceFrameInfoSize() => (uint)sizeof(OleInPlaceFrameInfo);

    /// <summary>Counts the objects that a container enumerates.</summary>
    /// <param name="container">The <c>IOleContainer</c> interface.</param>
    /// <param name="flags">The <c>OLECONTF_</c> flags.</param>
    /// <returns>The number of objects.</returns>
    private static int Count(nint container, uint flags)
    {
        var (_, enumerator) = ActiveXCalls.EnumObjects(container, flags);
        var count = 0;
        for (var next = ActiveXCalls.Next(enumerator, reportCount: false); next.Result == OleConstants.Ok; next = ActiveXCalls.Next(enumerator, reportCount: false))
        {
            count++;
            _ = ComClient.Release(next.Item);
        }

        _ = ComClient.Release(enumerator);
        return count;
    }

    /// <summary>A control over a fake native control, with its owner and system services.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The window of the control.</summary>
        private const nint ControlWindow = 0x700;

        /// <summary>The class of the test control.</summary>
        private static readonly Guid TestClass = new("12345678-1234-1234-1234-123456789abc");

        /// <summary>The interfaces acquired from the site, which are released with the scene.</summary>
        private readonly List<nint> _acquired = [];

        /// <summary>Initializes a new instance of the <see cref="Scene"/> class.</summary>
        internal Scene()
        {
            Fake = new() { WindowHandle = ControlWindow };
            Api = new() { Control = Fake };
            Owner = new() { Parent = ParentWindow };
            Control = new(Api, TestClass, Owner);
        }

        /// <summary>Gets the fake native control.</summary>
        internal FakeActiveXOleControl Fake { get; }

        /// <summary>Gets the system services.</summary>
        internal FakeActiveXOleApi Api { get; }

        /// <summary>Gets the owner that the site reports to.</summary>
        internal FakeActiveXOwner Owner { get; }

        /// <summary>Gets the control that is served.</summary>
        internal ActiveXNativeControl Control { get; }

        /// <summary>Releases the control and the interfaces acquired from its site.</summary>
        public void Dispose()
        {
            for (var i = 0; i < _acquired.Count; i++)
            {
                _ = ComClient.Release(_acquired[i]);
            }

            _acquired.Clear();
            Control.Dispose();
        }

        /// <summary>Gets the <c>IOleInPlaceSite</c> interface of the site, which the scene releases.</summary>
        /// <returns>The interface pointer.</returns>
        internal nint InPlaceSite()
        {
            var acquired = ActiveXCalls.QueryInterface(Control.Site.ClientSitePointer, ActiveXOle.IOleInPlaceSite);
            _acquired.Add(acquired);
            return acquired;
        }
    }
}
