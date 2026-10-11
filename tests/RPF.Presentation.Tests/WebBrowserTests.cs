// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies browser frontend ownership, event ordering, cancellation, and input forwarding.</summary>
[NotInParallel]
public sealed partial class WebBrowserTests
{
    /// <summary>The positive viewport width.</summary>
    private const int ViewportWidth = 100;

    /// <summary>The positive viewport height.</summary>
    private const int ViewportHeight = 80;

    /// <summary>The tab layout extent.</summary>
    private const int TabExtent = 200;

    /// <summary>The device pixel scale.</summary>
    private const int DeviceScale = 2;

    /// <summary>The mutated caller POST byte.</summary>
    private const byte MutatedPostByte = 2;

    /// <summary>The pointer horizontal position.</summary>
    private const int PointerX = 7;

    /// <summary>The pointer vertical position.</summary>
    private const int PointerY = 8;

    /// <summary>One wheel detent.</summary>
    private const int WheelDelta = 120;

    /// <summary>The text measurer restored after each scenario.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers measurement for the browser's tab headers.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the previous text service after each scenario.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A nested navigation supersedes the request whose handler started it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigatingHandlerReplacesOriginalRequest()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        var replacement = new Uri("https://example.test/replacement");
        browser.Navigating += (_, args) =>
        {
            if (args.Uri == replacement)
            {
                return;
            }

            browser.Navigate(replacement);
        };
        browser.Navigate("https://example.test/original");
        await Assert.That(backend.PendingRequest!.Uri).IsEqualTo(replacement);
    }

    /// <summary>Disposal during cancellation notification prevents the pending request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigatingHandlerCanDisposeBeforeRequestIsIssued()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.Navigating += (_, _) => browser.Dispose();
        browser.Navigate("https://example.test/disposed");
        await Assert.That(backend.PendingRequest).IsNull();
        await Assert.That(backend.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Control plus Tab remains available to ancestor tab navigation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlTabIsNotHandledByBrowserBackend()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        var key = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.Tab, System.Windows.Input.ModifierKeys.Control)
        {
            RoutedEvent = UIElement.KeyDownEvent,
        };
        browser.RaiseEvent(key);
        await Assert.That(key.Handled).IsFalse();
        await Assert.That(backend.LastKey.Key).IsNotEqualTo(System.Windows.Input.Key.Tab);
    }

    /// <summary>A hidden browser retains its last positive engine viewport.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZeroArrangeRetainsBackendViewport()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.Measure(new(ViewportWidth, ViewportHeight));
        browser.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        browser.Arrange(new(0, 0, 0, 0));
        browser.SetBrowserDeviceScale(DeviceScale);
        await Assert.That(backend.LastSize).IsEqualTo(new(ViewportWidth, ViewportHeight));
    }

    /// <summary>Cancellation prevents the backend from receiving the navigation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigateCanceledDoesNotReachBackend()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.Navigating += static (_, args) => args.Cancel = true;
        browser.Navigate("https://example.test/canceled");
        await Assert.That(backend.PendingRequest).IsNull();
        await Assert.That(browser.Source).IsNull();
    }

    /// <summary>Engine-originated navigation passes cancellation back to the backend.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EngineNavigationCancellationReturnsToBackend()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.Navigating += static (_, args) => args.Cancel = true;
        var canceled = backend.RequestEngineNavigation(new("https://example.test/link"));
        await Assert.That(canceled).IsTrue();
    }

    /// <summary>POST bytes are snapshots and committed source arrives with backend events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigateCommitsAfterPumpAndOwnsPostBytes()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        var events = new List<string>();
        browser.Navigating += (_, _) => events.Add("navigating");
        browser.Navigated += (_, _) => events.Add("navigated");
        browser.LoadCompleted += (_, _) => events.Add("loaded");
        byte[] post = [1];
        var uri = new Uri("https://example.test/document");
        browser.Navigate(uri, "frame", post, "X-Test: yes");
        post[0] = MutatedPostByte;
        var pendingSource = browser.Source;
        var snapshotByte = backend.PendingRequest!.PostData!.Value.Span[0];
        browser.PumpBrowser();
        await Assert.That(pendingSource).IsNull();
        await Assert.That(snapshotByte).IsEqualTo((byte)1);
        await Assert.That(browser.Source).IsEqualTo(uri);
        await Assert.That(events.SequenceEqual(["navigating", "navigated", "loaded"])).IsTrue();
    }

    /// <summary>Handlers execute after backend progress and may navigate again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigatedHandlerCanNavigateOutsideEnginePump()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        var second = new Uri("https://example.test/second");
        var handlerInsidePump = true;
        browser.Navigated += (_, _) =>
        {
            handlerInsidePump = backend.IsProcessingEngine;
            browser.Navigate(second);
        };
        browser.Navigate("https://example.test/first");
        browser.PumpBrowser();
        await Assert.That(handlerInsidePump).IsFalse();
        await Assert.That(backend.PendingRequest!.Uri).IsEqualTo(second);
    }

    /// <summary>Switching tabs preserves independently owned documents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TabSwitchPreservesBrowserStateUntilExplicitDisposal()
    {
        using var first = new WebBrowser();
        using var second = new WebBrowser();
        var firstBackend = new TestBrowserBackend();
        var secondBackend = new TestBrowserBackend();
        first.AttachBackend(firstBackend);
        second.AttachBackend(secondBackend);
        first.Navigate("https://example.test/first");
        second.Navigate("https://example.test/second");
        first.PumpBrowser();
        second.PumpBrowser();
        var tabs = new TabControl();
        _ = tabs.Items.Add(new TabItem { Header = "first", Content = first });
        _ = tabs.Items.Add(new TabItem { Header = "second", Content = second });
        tabs.Measure(new(TabExtent, TabExtent));
        tabs.Arrange(new(0, 0, TabExtent, TabExtent));
        tabs.SelectedIndex = 1;
        tabs.SelectedIndex = 0;
        var firstSource = first.Source;
        var secondSource = second.Source;
        var disposedOnDetach = firstBackend.DisposeCount + secondBackend.DisposeCount;
        first.Dispose();
        first.Dispose();
        await Assert.That(firstSource!.AbsolutePath).IsEqualTo("/first");
        await Assert.That(secondSource!.AbsolutePath).IsEqualTo("/second");
        await Assert.That(disposedOnDetach).IsEqualTo(0);
        await Assert.That(firstBackend.DisposeCount).IsEqualTo(1);
        await Assert.That(secondBackend.DisposeCount).IsEqualTo(0);
    }

    /// <summary>Drawing consumes the same immutable frame without pumping the engine.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RenderUsesCachedFrameAndDoesNotPumpEngine()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.Measure(new(ViewportWidth, ViewportHeight));
        browser.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        using var context = new DrawingRecorder();
        browser.RenderDrawing(context);
        await Assert.That(browser.GetBrowserFrame()).IsSameReferenceAs(backend.Frame);
        await Assert.That(backend.PumpCount).IsEqualTo(0);
        await Assert.That(CountImageCommands(context.Commands)).IsEqualTo(1);
    }

    /// <summary>Pointer, keyboard, Unicode text, and wheel packets reach the view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InputForwardsPhysicalKeysTextPointerAndWheel()
    {
        using var browser = new WebBrowser();
        var backend = new TestBrowserBackend();
        browser.AttachBackend(backend);
        browser.DispatchPointerPressed(new(PointerX, PointerY));
        var key = new System.Windows.Input.KeyEventArgs(System.Windows.Input.Key.A) { RoutedEvent = UIElement.KeyDownEvent };
        var text = new System.Windows.Input.TextCompositionEventArgs("é") { RoutedEvent = UIElement.TextInputEvent };
        var wheel = new System.Windows.Input.MouseWheelEventArgs(WheelDelta) { RoutedEvent = UIElement.MouseWheelEvent };
        browser.RaiseEvent(key);
        browser.RaiseEvent(text);
        browser.RaiseEvent(wheel);
        var focused = backend.Focused;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(backend.LastPointer.Position).IsEqualTo(new(PointerX, PointerY));
        await Assert.That(backend.LastKey.Key).IsEqualTo(System.Windows.Input.Key.A);
        await Assert.That(backend.LastText).IsEqualTo("é");
        await Assert.That(backend.LastWheel.Delta).IsEqualTo(WheelDelta);
        await Assert.That(focused).IsTrue();
        await Assert.That(key.Handled && text.Handled && wheel.Handled).IsTrue();
    }

    /// <summary>The exact WPF source property is a CLR property and uses the native host hierarchy.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicSurfaceUsesNativeBaseAndClrSource()
    {
        await Assert.That(typeof(WebBrowser).BaseType).IsEqualTo(typeof(System.Windows.Interop.ActiveXHost));
        await Assert.That(typeof(System.Windows.Interop.ActiveXHost).BaseType).IsEqualTo(typeof(System.Windows.Interop.HwndHost));
        await Assert.That(typeof(DispatcherObject).IsAssignableFrom(typeof(WebBrowser))).IsTrue();
        await Assert.That(typeof(WebBrowser).GetField("SourceProperty")).IsNull();
        await Assert.That(typeof(WebBrowser).GetProperty(nameof(WebBrowser.Source))!.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(Enum.GetUnderlyingType(typeof(System.Windows.Navigation.NavigationMode))).IsEqualTo(typeof(byte));
    }

    /// <summary>Counts image commands in the rendered frame.</summary>
    /// <param name="commands">The drawing commands.</param>
    /// <returns>The number of image commands.</returns>
    private static int CountImageCommands(IReadOnlyList<DrawCommand> commands)
    {
        var count = 0;
        foreach (var command in commands)
        {
            if (command is ImageDrawCommand)
            {
                count++;
            }
        }

        return count;
    }
}
