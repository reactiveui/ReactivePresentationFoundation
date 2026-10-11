// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the parts of the column headers that follow WPF closely: the gripper cursors, the floating header, the click, the focus and the scroll synchronisation.</summary>
[NotInParallel]
public sealed class GridViewHeaderParityTests
{
    /// <summary>The width of the columns of the scrolling probes, which makes the header row wider than the list view.</summary>
    private const double WideColumn = 300;

    /// <summary>The horizontal offset the probes scroll to.</summary>
    private const double Offset = 100;

    /// <summary>The horizontal offset the header row scrolls to.</summary>
    private const double HeaderOffset = 50;

    /// <summary>A distance that is more than the threshold of a drag.</summary>
    private const double Threshold = 8;

    /// <summary>A point far outside every element.</summary>
    private const double Far = -1000;

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the preceding text measurer and the mouse.</summary>
    [After(Test)]
    public void AfterTest()
    {
        TextServices.Measurer = _previousMeasurer;
        _ = Mouse.Capture(null);
        _ = Keyboard.Focus(null);
    }

    /// <summary>The gripper of a header that has width uses the split cursor of WPF, and the gripper of a header without width the split open cursor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GripperCursorsComeFromTheResources()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        view.Columns[1].Width = 0;
        GridViewTestHost.Layout(listView);
        var headers = GridViewTestHost.Headers(listView);
        var split = GridViewTestHost.Gripper(headers[0]).Cursor;
        var splitOpen = GridViewTestHost.Gripper(headers[1]).Cursor;

        await Assert.That(split).IsNotNull();
        await Assert.That(split).IsNotEqualTo(Cursors.SizeWE);
        await Assert.That(splitOpen).IsNotNull();
        await Assert.That(splitOpen).IsNotEqualTo(split);
        await Assert.That(splitOpen).IsNotEqualTo(Cursors.SizeWE);
    }

    /// <summary>The floating header takes the default style key of the dragged header, so that a header of a derived type is shown with its own template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderTakesTheDefaultStyleKeyOfTheDraggedHeader()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        view.Columns[0].Header = new DerivedHeader();
        GridViewTestHost.Layout(listView);
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.HeaderOf(listView, view.Columns[0]);
        var start = GridViewTestHost.CenterIn(first, presenter);

        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, start));
        first.DispatchPointerPressed(GridViewTestHost.Local(first, presenter, start));
        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, new(start.X + Threshold, start.Y)));
        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, new(start.X + Threshold + 1, start.Y)));
        var key = DefaultStyleKeyOf(GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating));
        first.DispatchPointerReleased(GridViewTestHost.Local(first, presenter, new(start.X + Threshold, start.Y)));

        await Assert.That(key).IsEqualTo(typeof(DerivedHeader));
    }

    /// <summary>The floating header is an instance of the type of the dragged header, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderHasTheTypeOfTheDraggedHeader()
    {
        var floating = DragFirstHeader(new DerivedHeader());

        await Assert.That(floating).IsTypeOf<DerivedHeader>();
    }

    /// <summary>A plain header gets a plain floating header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FloatingHeaderOfAPlainHeaderIsAPlainHeader()
    {
        var floating = DragFirstHeader(null);

        await Assert.That(floating.GetType()).IsEqualTo(typeof(GridViewColumnHeader));
    }

    /// <summary>A header type without a parameterless constructor fails with the exception and message of WPF when the drag starts.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderWithoutParameterlessConstructorFailsLikeWpf()
    {
        var exception = Capture(static () => DragFirstHeader(new ParameterizedHeader(1)));

        await Assert.That(exception).IsTypeOf<ArgumentException>();
        await Assert.That(exception!.Message).Contains("does not have a parameterless constructor");
        await Assert.That(exception.Message).Contains(nameof(ParameterizedHeader));
    }

    /// <summary>With reflection off, a registered header type is created from the registry without reflection discovery.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredHeaderTypeIsCreatedWhenReflectionIsOff()
    {
        RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(RegisteredHeader));
        var floating = WithReflectionOff(static () => DragFirstHeader(new RegisteredHeader()));

        await Assert.That(floating).IsTypeOf<RegisteredHeader>();
    }

    /// <summary>With reflection off, an unregistered header type gets a plain floating header that takes the default style key of the dragged header.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnregisteredHeaderTypeFallsBackToAPlainHeaderWhenReflectionIsOff()
    {
        var floating = WithReflectionOff(static () => DragFirstHeader(new DerivedHeader()));

        await Assert.That(floating.GetType()).IsEqualTo(typeof(GridViewColumnHeader));
        await Assert.That(DefaultStyleKeyOf(floating)).IsEqualTo(typeof(DerivedHeader));
    }

    /// <summary>Registering a type that is not a column header is refused.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegistryRefusesATypeThatIsNotAColumnHeader()
    {
        await Assert.That(static () => RPF.GridViewColumnHeaderTypeRegistry.Register(typeof(string))).Throws<ArgumentException>();
        await Assert.That(static () => RPF.GridViewColumnHeaderTypeRegistry.Register(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A click is not raised when the pointer is outside the header, but is raised for an access key or an automation client.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClickIsNotRaisedWhileThePointerIsOutsideTheHeader()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var listView = GridViewTestHost.CreateShown(GridViewTestHost.ColumnWidth, null, out var window);
            var header = GridViewTestHost.Headers(listView)[0];
            var clicks = 0;
            header.Click += (_, _) => clicks++;
            window.DispatchPointerMoved(new(Far, Far));
            var onClick = typeof(GridViewColumnHeader).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!;

            _ = onClick.Invoke(header, null);
            var outside = clicks;
            ((IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(header)!.GetPattern(PatternInterface.Invoke)!).Invoke();
            var automation = clicks;
            window.Close();
            return (outside, automation);
        });

        await Assert.That(result.outside).IsEqualTo(0);
        await Assert.That(result.automation).IsEqualTo(1);
    }

    /// <summary>A click on a header gives the focus to the item that was acted on last, as in a WPF list box.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderClickFocusesTheLastActionItem()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var listView = GridViewTestHost.CreateShown(GridViewTestHost.ColumnWidth, null, out var window);
            var item = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(1)!;
            listView.SelectedIndex = 1;
            _ = Keyboard.Focus(null);
            var lastAction = typeof(ListBox).GetProperty("LastActionItem", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(listView);
            var header = GridViewTestHost.Headers(listView)[0];

            ((IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(header)!.GetPattern(PatternInterface.Invoke)!).Invoke();
            var onItem = ReferenceEquals(Keyboard.FocusedElement, item);
            var focusedType = Keyboard.FocusedElement?.GetType().Name ?? "none";
            window.Close();
            return (HasLastAction: ReferenceEquals(lastAction, item), onItem, focusedType);
        });

        await Assert.That(result.HasLastAction).IsTrue();
        await Assert.That(result.focusedType).IsEqualTo(nameof(ListViewItem));
        await Assert.That(result.onItem).IsTrue();
    }

    /// <summary>The header row follows the horizontal offset of the rows, and the rows follow the header row.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderRowAndRowsScrollTogether()
    {
        var listView = GridViewTestHost.Create(WideColumn);
        var presenter = GridViewTestHost.Presenter(listView);
        var headerScroll = (ScrollViewer)presenter.Parent!;
        var mainScroll = (ScrollViewer)presenter.TemplatedParent!;

        mainScroll.ScrollToHorizontalOffset(Offset);
        GridViewTestHost.Layout(listView);
        var headerFollows = headerScroll.HorizontalOffset;
        headerScroll.ScrollToHorizontalOffset(HeaderOffset);
        GridViewTestHost.Layout(listView);
        var rowsFollow = mainScroll.HorizontalOffset;

        await Assert.That(headerFollows).IsEqualTo(Offset);
        await Assert.That(rowsFollow).IsEqualTo(HeaderOffset);
    }

    /// <summary>Reads the default style key of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The key.</returns>
    private static object? DefaultStyleKeyOf(FrameworkElement element) =>
        typeof(FrameworkElement).GetProperty("DefaultStyleKey", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(element);

    /// <summary>Drags the first header far enough to start a reorder and reports the floating header.</summary>
    /// <param name="header">The header of the first column, or null for the default header.</param>
    /// <returns>The floating header.</returns>
    private static GridViewColumnHeader DragFirstHeader(GridViewColumnHeader? header)
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        if (header is not null)
        {
            view.Columns[0].Header = header;
        }

        GridViewTestHost.Layout(listView);
        var presenter = GridViewTestHost.Presenter(listView);
        var first = GridViewTestHost.HeaderOf(listView, view.Columns[0]);
        var start = GridViewTestHost.CenterIn(first, presenter);
        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, start));
        first.DispatchPointerPressed(GridViewTestHost.Local(first, presenter, start));
        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, new(start.X + Threshold, start.Y)));
        first.DispatchPointerMoved(GridViewTestHost.Local(first, presenter, new(start.X + Threshold + 1, start.Y)));
        var floating = GridViewTestHost.RoleHeader(listView, GridViewColumnHeaderRole.Floating);
        first.DispatchPointerReleased(GridViewTestHost.Local(first, presenter, new(start.X + Threshold, start.Y)));
        return floating;
    }

    /// <summary>Runs an action with the reflection fallback switched off.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The action.</param>
    /// <returns>The result of the action.</returns>
    private static T WithReflectionOff<T>(Func<T> action)
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(string));
        var previous = RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            return action();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Runs an action that is expected to fail.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null when the action succeeded.</returns>
    private static Exception? Capture(Func<GridViewColumnHeader> action)
    {
        try
        {
            _ = action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>A header whose type has no parameterless constructor.</summary>
    /// <param name="value">An unused value that removes the parameterless constructor.</param>
    private sealed class ParameterizedHeader(int value) : GridViewColumnHeader
    {
        /// <summary>Gets the unused value.</summary>
        public int Value { get; } = value;
    }

    /// <summary>A header type that a registered-only application registers.</summary>
    private sealed class RegisteredHeader : GridViewColumnHeader
    {
    }

    /// <summary>A header of a derived type that has its own default style key.</summary>
    private sealed class DerivedHeader : GridViewColumnHeader
    {
        /// <summary>Initializes static members of the <see cref="DerivedHeader"/> class.</summary>
        static DerivedHeader() =>
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DerivedHeader), new FrameworkPropertyMetadata(typeof(DerivedHeader)));
    }
}
