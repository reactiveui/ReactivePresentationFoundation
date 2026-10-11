// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Windows.Interop;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Verifies that the control wrapper drives a native ActiveX control through its OLE function tables.</summary>
public sealed class ActiveXControlTests
{
    /// <summary>A window handle of the control.</summary>
    private const nint ControlWindow = 0x700;

    /// <summary>A window handle of the parent.</summary>
    private const nint ParentWindow = 0x800;

    /// <summary>The left edge of a position.</summary>
    private const int Left = 5;

    /// <summary>The top edge of a position.</summary>
    private const int Top = 6;

    /// <summary>The right edge of a position.</summary>
    private const int Right = 105;

    /// <summary>The bottom edge of a position.</summary>
    private const int Bottom = 56;

    /// <summary>The verb that activates in place.</summary>
    private const int InPlaceVerb = -5;

    /// <summary>The message WM_KEYDOWN.</summary>
    private const int KeyDown = 0x100;

    /// <summary>The key code of the letter A.</summary>
    private const int KeyA = 0x41;

    /// <summary>The time stamp of the test message.</summary>
    private const int MessageTime = 1234;

    /// <summary>The horizontal position of the test message.</summary>
    private const int MessageX = 17;

    /// <summary>The vertical position of the test message.</summary>
    private const int MessageY = 18;

    /// <summary>The reference count of a control that the test and nobody else holds.</summary>
    private const uint HeldOnlyByTest = 1;

    /// <summary>The name of the call that connects the sink.</summary>
    private const string AdviseCall = "Advise";

    /// <summary>The name of the call that disconnects the sink.</summary>
    private const string UnadviseCall = "Unadvise";

    /// <summary>The class of the test control.</summary>
    private static readonly Guid TestClass = new("12345678-1234-1234-1234-123456789abc");

    /// <summary>Gets the <c>E_FAIL</c> result.</summary>
    private static int Failure => unchecked((int)0x80004005);

    /// <summary>Creating a control asks for its class and gets the interfaces of an in-place control.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CreatingAControlAsksForItsClass()
    {
        var (control, _, api, _) = Create();
        using (control)
        {
            await Assert.That(api.LastClass).IsEqualTo(TestClass);
        }
    }

    /// <summary>A class that cannot be created raises the exception of its failure.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ACreationFailureRaisesAComException()
    {
        FakeActiveXOleApi api = new() { CreateResult = Failure };
        await Assert.That(() => new ActiveXNativeControl(api, TestClass, new FakeActiveXOwner())).ThrowsExactly<COMException>();
    }

    /// <summary>An object that is not an in-place control raises an invalid cast and releases what it acquired.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AnObjectWithoutInPlaceInterfacesIsRejectedAndReleased()
    {
        FakeActiveXOleControl fake = new() { OmitActiveObject = true };
        FakeActiveXOleApi api = new() { Control = fake };
        await Assert.That(() => new ActiveXNativeControl(api, TestClass, new FakeActiveXOwner())).ThrowsExactly<InvalidCastException>();
        await Assert.That(ComClient.AddRef(fake.Pointer)).IsEqualTo(HeldOnlyByTest + 1);
    }

    /// <summary>The control asks to get its site first when its status says so.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheSiteFirstBitIsReadFromTheMiscStatus()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            await Assert.That(control.NeedsClientSiteFirst).IsFalse();
            fake.MiscStatus = ActiveXOle.MiscSetClientSiteFirst;
            await Assert.That(control.NeedsClientSiteFirst).IsTrue();
        }
    }

    /// <summary>Setting the site passes the client site interface of the site, and clearing it passes none.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheClientSiteIsSetAndCleared()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            control.SetClientSite(true);
            await Assert.That(fake.LastClientSite).IsEqualTo(control.Site.ClientSitePointer);
            control.SetClientSite(false);
            await Assert.That(fake.LastClientSite).IsEqualTo((nint)0);
        }
    }

    /// <summary>Running a control asks the system to run the object.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RunningTheControlRunsTheObject()
    {
        var (control, _, api, _) = Create();
        using (control)
        {
            control.Run();
            await Assert.That(api.RunCount).IsEqualTo(1);
        }
    }

    /// <summary>A verb reaches the control with the site, the parent window and the position, and its result comes back.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AVerbCarriesTheSiteTheParentAndThePosition()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            fake.DoVerbResult = Failure;
            var result = control.DoVerb(InPlaceVerb, ParentWindow, new(Left, Top, Right, Bottom));
            await Assert.That(result).IsEqualTo(Failure);
            await Assert.That(fake.LastVerb).IsEqualTo(InPlaceVerb);
            await Assert.That(fake.LastActiveSite).IsEqualTo(control.Site.ClientSitePointer);
            await Assert.That(fake.LastParent).IsEqualTo(ParentWindow);
            await Assert.That(fake.LastVerbRect).IsEqualTo(new NativeRect { Left = Left, Top = Top, Right = Right, Bottom = Bottom });
        }
    }

    /// <summary>The window, the deactivations and the object rectangles go to the in-place object.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InPlaceCallsReachTheInPlaceObject()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            fake.WindowHandle = ControlWindow;
            var result = control.GetWindow(out var window);
            control.SetObjectRects(new(Left, Top, Right, Bottom));
            control.InPlaceDeactivate();
            var ui = control.UIDeactivate();
            await Assert.That(result).IsEqualTo(OleConstants.Ok);
            await Assert.That(window).IsEqualTo(ControlWindow);
            await Assert.That(ui).IsEqualTo(OleConstants.Ok);
            await Assert.That(fake.LastPosition).IsEqualTo(new NativeRect { Left = Left, Top = Top, Right = Right, Bottom = Bottom });
            await Assert.That(fake.LastClip).IsEqualTo(fake.LastPosition);
            await Assert.That(fake.Calls).IsEquivalentTo(["SetObjectRects", "InPlaceDeactivate", "UIDeactivate"]);
        }
    }

    /// <summary>A windowless in-place object is recognized by its interface.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AWindowlessControlIsRecognized()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            await Assert.That(control.IsWindowless).IsFalse();
            fake.IsWindowless = true;
            await Assert.That(control.IsWindowless).IsTrue();
        }
    }

    /// <summary>Reparenting the window asks the system.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheWindowIsMovedUnderTheParent()
    {
        var (control, _, api, _) = Create();
        using (control)
        {
            control.SetWindowParent(ControlWindow, ParentWindow);
            await Assert.That(api.ReparentedWindow).IsEqualTo(ControlWindow);
            await Assert.That(api.ReparentedTo).IsEqualTo(ParentWindow);
        }
    }

    /// <summary>A key goes to the active object with every field of the message, and the control says whether it handled it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AKeyIsOfferedToTheActiveObject()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            var message = new MSG { hwnd = ControlWindow, message = KeyDown, wParam = KeyA, lParam = 1, time = MessageTime, pt_x = MessageX, pt_y = MessageY };
            var unhandled = control.TranslateAccelerator(ref message);
            fake.AcceleratorHandled = true;
            var handled = control.TranslateAccelerator(ref message);
            await Assert.That(unhandled).IsFalse();
            await Assert.That(handled).IsTrue();
            await Assert.That(fake.LastMessage.Window).IsEqualTo(ControlWindow);
            await Assert.That(fake.LastMessage.Message).IsEqualTo((uint)KeyDown);
            await Assert.That(fake.LastMessage.WordParameter).IsEqualTo((nuint)KeyA);
            await Assert.That(fake.LastMessage.LongParameter).IsEqualTo((nint)1);
            await Assert.That(fake.LastMessage.Time).IsEqualTo((uint)MessageTime);
            await Assert.That(fake.LastMessage.Position).IsEqualTo(new NativePoint { X = MessageX, Y = MessageY });
        }
    }

    /// <summary>Starting the events connects the property notify sink of the site once, and stopping them disconnects it.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TheNotifySinkIsConnectedAndDisconnected()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            control.StartEvents();
            control.StartEvents();
            await Assert.That(fake.LastPointInterface).IsEqualTo(ActiveXOle.IPropertyNotifySink);
            await Assert.That(fake.LastSink).IsEqualTo(control.Site.NotifySinkPointer);
            await Assert.That(fake.Calls).IsEquivalentTo([AdviseCall]);
            control.StopEvents();
            control.StopEvents();
            await Assert.That(fake.LastUnadvised).IsEqualTo(FakeActiveXOleControl.Cookie);
            await Assert.That(fake.Calls).IsEquivalentTo([AdviseCall, UnadviseCall]);
        }
    }

    /// <summary>A control without connection points runs without events.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AControlWithoutConnectionPointsHasNoEvents()
    {
        var (control, fake, _, _) = Create();
        using (control)
        {
            fake.OmitConnectionPoints = true;
            control.StartEvents();
            await Assert.That(fake.Calls).IsEmpty();
        }
    }

    /// <summary>Disposing disconnects the sink, releases the control and may be repeated.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task DisposeReleasesTheControl()
    {
        var (control, fake, _, _) = Create();
        control.StartEvents();
        control.Dispose();
        control.Dispose();
        await Assert.That(fake.Calls).IsEquivalentTo([AdviseCall, UnadviseCall]);
        await Assert.That(ComClient.AddRef(fake.Pointer)).IsEqualTo(HeldOnlyByTest + 1);
    }

    /// <summary>Creates a control over a fake native control.</summary>
    /// <returns>The control, the fake, the system services and the owner.</returns>
    private static (ActiveXNativeControl Control, FakeActiveXOleControl Fake, FakeActiveXOleApi Api, FakeActiveXOwner Owner) Create()
    {
        FakeActiveXOleControl fake = new();
        FakeActiveXOleApi api = new() { Control = fake };
        FakeActiveXOwner owner = new() { Parent = ParentWindow };
        return (new(api, TestClass, owner), fake, api, owner);
    }
}
