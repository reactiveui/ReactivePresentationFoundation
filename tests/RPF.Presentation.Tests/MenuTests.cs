// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Exercises desktop menu containers, commands, popup ownership and focus.</summary>
[NotInParallel]
public sealed class MenuTests
{
    /// <summary>The repeated nested submenu label.</summary>
    private const string RecentHeader = "Recent";

    /// <summary>The repeated document leaf label.</summary>
    private const string DocumentHeader = "Document";

    /// <summary>The longest time in seconds that a test waits for the closing fade of a popup to end.</summary>
    private const int FadeSettleSeconds = 5;

    /// <summary>The default arranged header width.</summary>
    private const double HeaderWidth = 100;

    /// <summary>The default arranged header height.</summary>
    private const double HeaderHeight = 30;

    /// <summary>The deliberately tall submenu leaf.</summary>
    private const double TallLeafHeight = 200;

    /// <summary>The menu test surface width.</summary>
    private const double SurfaceWidth = 500;

    /// <summary>The point inside an arranged header.</summary>
    private const double PointerInset = 5;

    /// <summary>The surface navigation height.</summary>
    private const double NavigationHeight = 40;

    /// <summary>The symmetric root-menu padding used by the layout contract.</summary>
    private const double RootPadding = 10;

    /// <summary>The vertical root-menu padding used by the layout contract.</summary>
    private const double RootVerticalPadding = 6;

    /// <summary>The popup item's leading padding used by the layout contract.</summary>
    private const double PopupLeadingPadding = 8;

    /// <summary>The popup item's top padding used by the layout contract.</summary>
    private const double PopupTopPadding = 8;

    /// <summary>The popup item's trailing padding used by the layout contract.</summary>
    private const double PopupTrailingPadding = 12;

    /// <summary>The total horizontal padding shared by both test items.</summary>
    private const double TotalHorizontalPadding = 20;

    /// <summary>The horizontal padding that the theme gives an item of the menu bar, which authored padding replaces.</summary>
    private const double ThemeRootPadding = 12;

    /// <summary>The number of columns of a submenu item that take its padding as their margin: the header and the text of the gesture.</summary>
    private const int PaddedColumns = 2;

    /// <summary>The maximum synchronous callback settling count.</summary>
    private const int SettlingPassCount = 2;

    /// <summary>The UI scenario deadline in seconds.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The worker notification burst used to check dispatcher coalescing.</summary>
    private const int NotificationCount = 20;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions for headless dispatch semantics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new TestTextMeasurer();
    }

    /// <summary>Restores the previously registered text measurement provider.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies release activation, check ordering, current commands and bounded click reentry.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LeafActivationChecksThenClicksThenExecutesOnce()
    {
        var events = new List<string>();
        var command = new TestCommand { OnExecute = () => events.Add("execute") };
        var item = new MenuItem { Header = "Pin", IsCheckable = true, Command = command };
        item.Checked += (_, _) => events.Add("checked");
        item.Click += (_, _) =>
        {
            events.Add("click");
            item.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = item });
        };
        item.Measure(new(HeaderWidth, HeaderHeight));
        item.Arrange(new(0, 0, HeaderWidth, HeaderHeight));
        item.DispatchPointerPressed(new(PointerInset, PointerInset));
        var beforeRelease = command.Executions;
        item.DispatchPointerReleased(new(PointerInset, PointerInset));
        var isChecked = item.IsChecked;
        _ = Keyboard.Focus(null);
        await Assert.That(beforeRelease).IsEqualTo(0);
        await Assert.That(command.Executions).IsEqualTo(1);
        await Assert.That(isChecked).IsTrue();
        await Assert.That(events).IsEquivalentTo(["checked", "click", "execute"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Verifies command coercion preserves an explicitly disabled value.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CommandEligibilityAndRequestedEnabledValueAreIndependent()
    {
        var command = new TestCommand { Allowed = false };
        var item = new MenuItem { Header = "Save", Command = command };
        var rejected = !item.IsEnabled;
        command.Allowed = true;
        command.Notify();
        var enabled = item.IsEnabled;
        item.IsEnabled = false;
        command.Notify();
        await Assert.That(rejected).IsTrue();
        await Assert.That(enabled).IsTrue();
        await Assert.That(item.IsEnabled).IsFalse();
    }

    /// <summary>Verifies a nested command binding receives menu context before any popup opens.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedCommandBindingInheritsContextBeforePopupOpens()
    {
        var command = new TestCommand();
        var leaf = new MenuItem { Header = "Command", CommandParameter = "nested" };
        using var binding = leaf.SetBinding(nameof(MenuItem.Command), new(nameof(CommandContext.SharedCommand)));
        var recent = new MenuItem { Header = RecentHeader };
        _ = recent.Items.Add(leaf);
        var file = new MenuItem { Header = "File" };
        _ = file.Items.Add(recent);
        var menu = new Menu();
        _ = menu.Items.Add(file);
        var panel = new DockPanel();
        _ = panel.Children.Add(menu);
        var window = new Window { Content = panel };
        window.DataContext = new CommandContext(command);

        menu.Measure(new(SurfaceWidth, HeaderHeight));

        await Assert.That(leaf.Command).IsSameReferenceAs(command);
        await Assert.That(file.IsSubmenuOpen).IsFalse();
        await Assert.That(recent.IsSubmenuOpen).IsFalse();
    }

    /// <summary>Verifies header dimensions exclude child rows and generated data uses real menu containers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeadersDoNotIncludeSubmenuRowsAndDataHasMenuContainers()
    {
        var menu = new Menu();
        var header = new MenuItem { Header = "File" };
        var leaf = new MenuItem { Header = "Open", Height = TallLeafHeight };
        _ = header.Items.Add(leaf);
        _ = menu.Items.Add(header);
        _ = menu.Items.Add("Help");
        menu.Measure(new(SurfaceWidth, SurfaceWidth));
        var size = header.DesiredSize.Height;
        var host = ThemeTemplateTree.FindDescendant<WrapPanel>(menu)!;
        var generated = host.Children[1] as MenuItem;
        menu.Items.RemoveAt(1);
        await Assert.That(size < TallLeafHeight).IsTrue();
        await Assert.That(generated is not null).IsTrue();
        await Assert.That(generated!.Header is null).IsTrue();
        await Assert.That(leaf.VisualParent is not null).IsTrue();
    }

    /// <summary>Verifies the default header layout preserves authored padding on root and popup items.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultHeaderLayoutHonorsPadding()
    {
        var plainMenu = new Menu();
        var plainRoot = new MenuItem { Header = "File" };
        var plainLeaf = new MenuItem { Header = "Open" };
        _ = plainRoot.Items.Add(plainLeaf);
        _ = plainMenu.Items.Add(plainRoot);
        plainMenu.Measure(new(SurfaceWidth, SurfaceWidth));

        var paddedMenu = new Menu();
        var paddedRoot = new MenuItem { Header = "File", Padding = new(RootPadding, RootVerticalPadding, RootPadding, RootVerticalPadding) };
        var paddedLeaf = new MenuItem { Header = "Open", Padding = new(PopupLeadingPadding, PopupTopPadding, PopupTrailingPadding, RootVerticalPadding) };
        _ = paddedRoot.Items.Add(paddedLeaf);
        _ = paddedMenu.Items.Add(paddedRoot);
        paddedMenu.Measure(new(SurfaceWidth, SurfaceWidth));
        plainLeaf.Measure(new(SurfaceWidth, SurfaceWidth));
        paddedLeaf.Measure(new(SurfaceWidth, SurfaceWidth));

        await Assert.That(plainRoot.DesiredSize.Width > 0).IsTrue();
        await Assert.That(plainLeaf.DesiredSize.Width > 0).IsTrue();
        await Assert.That(paddedRoot.DesiredSize.Width - plainRoot.DesiredSize.Width).IsEqualTo(TotalHorizontalPadding - ThemeRootPadding);
        await Assert.That(paddedRoot.DesiredSize.Height > plainRoot.DesiredSize.Height).IsTrue();
        await Assert.That(paddedLeaf.DesiredSize.Width - plainLeaf.DesiredSize.Width).IsEqualTo(TotalHorizontalPadding * PaddedColumns);
        await Assert.That(paddedLeaf.DesiredSize.Height > plainLeaf.DesiredSize.Height).IsTrue();
    }

    /// <summary>Verifies keyboard navigation skips disabled and separator entries.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ArrowNavigationSkipsDisabledAndSeparatorEntries()
    {
        var menu = new Menu();
        var first = new MenuItem { Header = "File" };
        var last = new MenuItem { Header = "Help" };
        _ = menu.Items.Add(first);
        _ = menu.Items.Add(new MenuItem { Header = "Unavailable", IsEnabled = false });
        _ = menu.Items.Add(new Separator());
        _ = menu.Items.Add(last);
        menu.Measure(new(SurfaceWidth, NavigationHeight));
        _ = first.Focus();
        first.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent, Source = first });
        var focused = Keyboard.FocusedElement;
        var selected = last.IsHighlighted && !first.IsHighlighted;
        last.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent, Source = last });
        var wrapped = ReferenceEquals(Keyboard.FocusedElement, first);
        _ = Keyboard.Focus(null);
        await Assert.That(focused).IsSameReferenceAs(last);
        await Assert.That(selected).IsTrue();
        await Assert.That(wrapped).IsTrue();
    }

    /// <summary>Verifies nested popup ownership, focus, sibling exclusivity and owner closure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedPopupsTransferFocusAndOwnerCloseReleasesEverySurface()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var file = new MenuItem { Header = "File" };
            var recent = new MenuItem { Header = RecentHeader };
            var document = new MenuItem { Header = DocumentHeader };
            _ = recent.Items.Add(document);
            _ = file.Items.Add(recent);
            _ = menu.Items.Add(file);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, HeaderWidth));
            menu.Arrange(new(0, 0, SurfaceWidth, HeaderWidth));
            file.RaiseEvent(new KeyEventArgs(Key.Down) { RoutedEvent = UIElement.KeyDownEvent, Source = file });
            var firstFocus = ReferenceEquals(Keyboard.FocusedElement, recent);
            var popup = owner.OwnedWindows[0];
            recent.RaiseEvent(new KeyEventArgs(Key.Right) { RoutedEvent = UIElement.KeyDownEvent, Source = recent });
            var nestedFocus = ReferenceEquals(Keyboard.FocusedElement, document);
            var nestedCount = popup.OwnedWindows.Count;
            owner.Close();
            return (firstFocus, nestedFocus, nestedCount,
                Closed: !file.IsSubmenuOpen && !recent.IsSubmenuOpen,
                Released: owner.OwnedWindows.Count == 0 && popup.OwnedWindows.Count == 0);
        });
        await Assert.That(result.firstFocus).IsTrue();
        await Assert.That(result.nestedFocus).IsTrue();
        await Assert.That(result.nestedCount).IsEqualTo(1);
        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.Released).IsTrue();
    }

    /// <summary>Verifies a selected branch is closed before a sibling opens and removal clears ownership.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SiblingOpeningAndRemovalCloseTheRetiredBranch()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var first = new MenuItem { Header = "File" };
            var second = new MenuItem { Header = "Edit" };
            _ = first.Items.Add(new MenuItem { Header = "Open" });
            _ = second.Items.Add(new MenuItem { Header = "Copy" });
            _ = menu.Items.Add(first);
            _ = menu.Items.Add(second);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, HeaderWidth));
            first.IsSubmenuOpen = true;
            second.IsSubmenuOpen = true;
            SettleFades(owner, 1);
            var exclusive = !first.IsSubmenuOpen && second.IsSubmenuOpen && owner.OwnedWindows.Count == 1;
            menu.Items.Remove(second);
            SettleFades(owner, 0);
            var removed = !second.IsSubmenuOpen && !second.IsHighlighted && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (exclusive, removed);
        });
        await Assert.That(result.exclusive).IsTrue();
        await Assert.That(result.removed).IsTrue();
    }

    /// <summary>Verifies Escape retreats one popup and restores its header focus.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EscapeClosesSubmenuAndRestoresHeaderFocus()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var header = new MenuItem { Header = "File" };
            var leaf = new MenuItem { Header = "Open" };
            _ = header.Items.Add(leaf);
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, HeaderWidth));
            header.RaiseEvent(new KeyEventArgs(Key.Down) { RoutedEvent = UIElement.KeyDownEvent, Source = header });
            leaf.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = UIElement.KeyDownEvent, Source = leaf });
            SettleFades(owner, 0);
            var closed = !header.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            var focused = ReferenceEquals(Keyboard.FocusedElement, header);
            owner.Close();
            return (closed, focused);
        });
        await Assert.That(result.closed).IsTrue();
        await Assert.That(result.focused).IsTrue();
    }

    /// <summary>Verifies a long-lived command does not retain an abandoned menu item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "Deterministic collection establishes that a long-lived publisher does not retain an abandoned control.")]
    public async Task CommandPublisherDoesNotRetainAbandonedMenuItem()
    {
        var command = new TestCommand();
        var weak = CreateAbandonedItem(command);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var alive = weak.TryGetTarget(out _);
        command.Notify();
        await Assert.That(alive).IsFalse();
        await Assert.That(command.Subscribers).IsEqualTo(0);
    }

    /// <summary>Verifies opposing popup callbacks settle without recursive presentation growth.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OpposingSubmenuCallbacksHaveBoundedSettling()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var item = new MenuItem { Header = "Loop" };
            _ = item.Items.Add(new MenuItem { Header = "Leaf" });
            _ = menu.Items.Add(item);
            var owner = new Window { Content = menu };
            owner.Show();
            menu.Measure(new(SurfaceWidth, HeaderWidth));
            var callbacks = 0;
            item.SubmenuOpened += (_, _) =>
            {
                callbacks++;
                item.IsSubmenuOpen = false;
            };
            item.SubmenuClosed += (_, _) =>
            {
                callbacks++;
                item.IsSubmenuOpen = true;
            };
            item.IsSubmenuOpen = true;
            SettleFades(owner, 0);
            var closed = !item.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (callbacks, closed);
        });
        await Assert.That(result.callbacks).IsEqualTo(SettlingPassCount);
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>Verifies a command mutating its inputs cannot recurse without a bound.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelfMutatingCommandQueryFailsClosedAfterOneSettlingPass()
    {
        var item = new MenuItem { Header = "Query" };
        var queries = 0;
        item.Command = new TestCommand
        {
            OnQuery = () =>
            {
                queries++;
                item.CommandParameter = queries;
            },
        };
        await Assert.That(queries).IsEqualTo(SettlingPassCount);
        await Assert.That(item.IsEnabled).IsFalse();
    }

    /// <summary>Verifies worker command notifications settle once on the owner dispatcher.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerCommandNotificationsCoalesceOnTheOwnerThread()
    {
        var command = new TestCommand();
        var item = new MenuItem { Header = "Worker", Command = command };
        var queries = command.Queries;
        var ownerThread = Environment.CurrentManagedThreadId;
        var worker = new Thread(() =>
        {
            command.Allowed = false;
            for (var index = 0; index < NotificationCount; index++)
            {
                command.Notify();
            }
        });
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(ScenarioTimeoutSeconds)))
        {
            throw new TimeoutException("The command notification worker did not finish.");
        }

        var beforePump = item.IsEnabled;
        item.Dispatcher.Pump();
        var afterPump = item.IsEnabled;
        var queuedQueries = command.Queries - queries;
        await Assert.That(beforePump).IsTrue();
        await Assert.That(afterPump).IsFalse();
        await Assert.That(queuedQueries).IsEqualTo(1);
        await Assert.That(command.LastQueryThread).IsEqualTo(ownerThread);
    }

    /// <summary>Verifies detached popup hosts cannot admit a logical self-parenting cycle.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LogicalSelfOwnershipIsRejectedBeforePresentation()
    {
        var item = new MenuItem { Header = "Cycle" };
        await Assert.That(() => item.Items.Add(item)).Throws<InvalidOperationException>();
        item.Measure(new(HeaderWidth, HeaderHeight));
        await Assert.That(item.Items.Count).IsEqualTo(0);
        await Assert.That(item.IsSubmenuOpen).IsFalse();
    }

    /// <summary>Verifies a throwing user transition handler cannot strand descendant surfaces.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThrowingSubmenuCallbackStillClosesTheWholeBranch()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var file = new MenuItem { Header = "File" };
            var recent = new MenuItem { Header = RecentHeader };
            _ = recent.Items.Add(new MenuItem { Header = DocumentHeader });
            _ = file.Items.Add(recent);
            _ = menu.Items.Add(file);
            var owner = new Window { Content = menu };
            owner.Show();
            file.IsSubmenuOpen = true;
            recent.IsSubmenuOpen = true;
            recent.SubmenuClosed += static (_, _) => throw new InvalidOperationException("user close callback");
            var propagated = false;
            try
            {
                file.IsSubmenuOpen = false;
            }
            catch (InvalidOperationException exception)
            {
                propagated = exception.Message == "user close callback";
            }

            SettleFades(owner, 0);
            var released = !file.IsSubmenuOpen && !recent.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (propagated, released);
        });
        await Assert.That(result.propagated).IsTrue();
        await Assert.That(result.released).IsTrue();
    }

    /// <summary>Verifies explicit templates do not hide child source changes or reparent an open popup host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitTemplateKeepsSubmenuContainersCurrentAcrossReplacement()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var header = new MenuItem
            {
                Header = "File",
                Template = new ControlTemplate { Factory = static _ => new Border { Width = HeaderWidth, Height = HeaderHeight } },
            };
            var first = new MenuItem { Header = "First" };
            var second = new MenuItem { Header = "Second" };
            _ = header.Items.Add(first);
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            header.IsSubmenuOpen = true;
            header.IsSubmenuOpen = false;
            header.Items.Clear();
            _ = header.Items.Add(second);
            header.IsSubmenuOpen = true;
            var current = second.VisualParent is not null && first.VisualParent is null;
            header.Template = null;
            owner.UpdateLayout();
            var independent = header.IsSubmenuOpen && owner.OwnedWindows.Count == 1 && second.VisualParent is StackPanel;
            owner.Close();
            return (current, independent);
        });
        await Assert.That(result.current).IsTrue();
        await Assert.That(result.independent).IsTrue();
    }

    /// <summary>Verifies Click failure survives a later close-handler failure while all popup levels are released.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ActivationPreservesFirstFailureAndClosesEveryAncestor()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var file = new MenuItem { Header = "File" };
            var recent = new MenuItem { Header = RecentHeader };
            var document = new MenuItem { Header = DocumentHeader };
            _ = recent.Items.Add(document);
            _ = file.Items.Add(recent);
            _ = menu.Items.Add(file);
            var owner = new Window { Content = menu };
            owner.Show();
            file.IsSubmenuOpen = true;
            recent.IsSubmenuOpen = true;
            document.Click += static (_, _) => throw new InvalidOperationException("click failure");
            recent.SubmenuClosed += static (_, _) => throw new InvalidOperationException("close failure");
            var firstFailure = false;
            try
            {
                document.RaiseEvent(new KeyEventArgs(Key.Enter) { RoutedEvent = UIElement.KeyDownEvent, Source = document });
            }
            catch (InvalidOperationException exception)
            {
                firstFailure = exception.Message == "click failure";
            }

            SettleFades(owner, 0);
            var released = !file.IsSubmenuOpen && !recent.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (firstFailure, released);
        });
        await Assert.That(result.firstFailure).IsTrue();
        await Assert.That(result.released).IsTrue();
    }

    /// <summary>Verifies independent surface dismissal retires the header highlight and open property together.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExternalPopupClosureClearsHeaderSelection()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var header = new MenuItem { Header = "File" };
            _ = header.Items.Add(new MenuItem { Header = "Open" });
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            header.IsSubmenuOpen = true;
            var selected = header.IsHighlighted;
            owner.OwnedWindows[0].Close();
            SettleFades(owner, 0);
            var cleared = !header.IsHighlighted && !header.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (selected, cleared);
        });
        await Assert.That(result.selected).IsTrue();
        await Assert.That(result.cleared).IsTrue();
    }

    /// <summary>Verifies hover exit and external focus retire a closed header selection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HoverExitAndFocusLossClearClosedHeaderSelection()
    {
        _ = Keyboard.Focus(null);
        var menu = new Menu();
        var header = new MenuItem { Header = "File" };
        _ = menu.Items.Add(header);
        menu.Measure(new(SurfaceWidth, HeaderHeight));
        header.DispatchPointerEntered(new(PointerInset, PointerInset));
        var entered = header.IsHighlighted;
        header.DispatchPointerExited(new(PointerInset, PointerInset));
        var exited = !header.IsHighlighted;
        _ = header.Focus();
        header.DispatchPointerExited(new(PointerInset, PointerInset));
        var keyboardSelection = header.IsHighlighted;
        _ = new Border { Focusable = true }.Focus();
        var lost = !header.IsHighlighted;
        _ = Keyboard.Focus(null);
        await Assert.That(entered).IsTrue();
        await Assert.That(exited).IsTrue();
        await Assert.That(keyboardSelection).IsTrue();
        await Assert.That(lost).IsTrue();
    }

    /// <summary>Verifies highlight callback failure cannot retain the preceding sibling's popup branch.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ThrowingHighlightRetirementStillClosesPreviousBranch()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var first = new ThrowingHighlightMenuItem { Header = "File" };
            var recent = new MenuItem { Header = RecentHeader };
            _ = recent.Items.Add(new MenuItem { Header = DocumentHeader });
            _ = first.Items.Add(recent);
            var second = new ThrowingRollbackMenuItem { Header = "Edit" };
            _ = second.Items.Add(new MenuItem { Header = "Copy" });
            _ = menu.Items.Add(first);
            _ = menu.Items.Add(second);
            var owner = new Window { Content = menu };
            owner.Show();
            first.IsSubmenuOpen = true;
            recent.IsSubmenuOpen = true;
            first.ThrowOnRetirement = true;
            first.SubmenuClosed += static (_, _) => throw new InvalidOperationException("later close failure");
            Exception? observed = null;
            try
            {
                second.IsSubmenuOpen = true;
            }
            catch (InvalidOperationException exception)
            {
                observed = exception;
            }

            var preserved = ReferenceEquals(observed, first.Failure);
            SettleFades(owner, 0);
            var released = !first.IsSubmenuOpen && !recent.IsSubmenuOpen && !second.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (preserved, released);
        });
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.released).IsTrue();
    }

    /// <summary>Verifies reentrant command add accessors cannot leave a retired weak handler installed.</summary>
    /// <param name="throwAfterAdd">Whether the retired accessor also fails after insertion.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantCommandAttachmentRemovesRetiredHandler(bool throwAfterAdd)
    {
        var item = new MenuItem { Header = "Command" };
        var replacement = new TestCommand();
        var failure = new InvalidOperationException("attachment failure");
        var original = new TestCommand
        {
            OnSubscribe = () => item.Command = replacement,
            OnSubscribed = throwAfterAdd ? () => throw failure : null,
        };
        Exception? observed = null;
        try
        {
            item.Command = original;
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        var current = ReferenceEquals(item.Command, replacement) && item.IsEnabled && replacement.Subscribers == 1;
        var retired = original.Subscribers == 0;
        item.Command = null;
        await Assert.That(current).IsTrue();
        await Assert.That(retired).IsTrue();
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
        await Assert.That(ReferenceEquals(observed, throwAfterAdd ? failure : null)).IsTrue();
    }

    /// <summary>Verifies closed callbacks can remove a sibling and realize a replacement without stale-index cleanup.</summary>
    /// <param name="reattach">Whether the replacement is the removed first item itself.</param>
    /// <param name="failAfterReentry">Whether the original close callback fails after realizing its replacement.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task SubmenuCloseCollectionReentryPreservesReplacement(bool reattach, bool failAfterReentry)
    {
        var result = await OnUiThread(() =>
        {
            var menu = new Menu();
            var first = new MenuItem { Header = "File" };
            _ = first.Items.Add(new MenuItem { Header = "Open" });
            var second = new MenuItem { Header = "Edit" };
            var replacement = reattach ? first : new MenuItem { Header = "Replacement" };
            _ = menu.Items.Add(first);
            _ = menu.Items.Add(second);
            var owner = new Window { Content = menu };
            owner.Show();
            first.IsSubmenuOpen = true;
            var failure = InstallCollectionReentry(menu, first, second, replacement, failAfterReentry);
            Exception? observed = null;
            try
            {
                menu.Items.Remove(first);
            }
            catch (Exception exception)
            {
                observed = exception;
            }

            menu.Measure(new(SurfaceWidth, SurfaceWidth));
            var host = ThemeTemplateTree.FindDescendant<WrapPanel>(menu)!;
            var retained = menu.Items.Count == 1 && host.Children.Count == 1 && ReferenceEquals(host.Children[0], replacement);
            var attached = ReferenceEquals(replacement.VisualParent, host);
            var preserved = ReferenceEquals(observed, failAfterReentry ? failure : null);
            SettleFades(owner, 0);
            var closed = !first.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            menu.Items.Remove(replacement);
            menu.Measure(new(SurfaceWidth, SurfaceWidth));
            var nextOwner = new Menu();
            _ = nextOwner.Items.Add(replacement);
            nextOwner.Measure(new(SurfaceWidth, SurfaceWidth));
            var transferred = ReferenceEquals(replacement.VisualParent, ThemeTemplateTree.FindDescendant<WrapPanel>(nextOwner));
            owner.Close();
            return (retained, attached, closed, preserved, transferred);
        });
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.attached).IsTrue();
        await Assert.That(result.closed).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.transferred).IsTrue();
    }

    /// <summary>Verifies property callback reentry after external closure settles to a genuine popup.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExternalClosurePropertyReentrySettlesRealPopupState()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var header = new ReopeningMenuItem { Header = "File" };
            _ = header.Items.Add(new MenuItem { Header = "Open" });
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            header.IsSubmenuOpen = true;
            header.ReopenOnClose = true;
            owner.OwnedWindows[0].Close();
            var coherent = header.IsSubmenuOpen && header.IsHighlighted && owner.OwnedWindows.Count == 1;
            header.IsSubmenuOpen = false;
            SettleFades(owner, 0);
            var closed = !header.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (coherent, closed);
        });
        await Assert.That(result.coherent).IsTrue();
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>Verifies failed public closure still settles callback-requested reopening in bounded passes.</summary>
    /// <param name="failReopening">Whether the settling open callback requests another close and fails.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PublicCloseReopeningFailureSettlesActualPopup(bool failReopening)
    {
        var result = await OnUiThread(() =>
        {
            var menu = new Menu();
            var header = new MenuItem { Header = "File" };
            _ = header.Items.Add(new MenuItem { Header = "Open" });
            _ = menu.Items.Add(header);
            var owner = new Window { Content = menu };
            owner.Show();
            header.IsSubmenuOpen = true;
            var failure = new InvalidOperationException("original reopening callback failure");
            var closedCallbacks = 0;
            var openedCallbacks = 0;
            RoutedEventHandler closed = (_, _) =>
            {
                closedCallbacks++;
                header.IsSubmenuOpen = true;
                throw failure;
            };
            RoutedEventHandler opened = (_, _) =>
            {
                openedCallbacks++;
                if (!failReopening)
                {
                    return;
                }

                header.IsSubmenuOpen = false;
                throw new InvalidOperationException("later reopening failure");
            };
            header.SubmenuClosed += closed;
            header.SubmenuOpened += opened;
            Exception? observed = null;
            try
            {
                header.IsSubmenuOpen = false;
            }
            catch (Exception exception)
            {
                observed = exception;
            }

            var preserved = ReferenceEquals(observed, failure);
            var coherent = header.IsSubmenuOpen && header.IsHighlighted && owner.OwnedWindows.Count == 1;
            header.SubmenuClosed -= closed;
            header.SubmenuOpened -= opened;
            header.IsSubmenuOpen = false;
            SettleFades(owner, 0);
            var released = !header.IsSubmenuOpen && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (preserved, coherent, released, closedCallbacks, openedCallbacks);
        });
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.coherent).IsTrue();
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.closedCallbacks).IsEqualTo(1);
        await Assert.That(result.openedCallbacks).IsEqualTo(1);
    }

    /// <summary>Verifies the original nested-removal callback cannot invalidate an outer cleanup index.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SubmenuCloseNestedRemovalRetiresBothOccurrences()
    {
        var result = await OnUiThread(static () =>
        {
            var menu = new Menu();
            var first = new MenuItem { Header = "File" };
            _ = first.Items.Add(new MenuItem { Header = "Open" });
            var second = new MenuItem { Header = "Edit" };
            _ = menu.Items.Add(first);
            _ = menu.Items.Add(second);
            var owner = new Window { Content = menu };
            owner.Show();
            first.IsSubmenuOpen = true;
            first.SubmenuClosed += (_, _) => menu.Items.Remove(second);
            Exception? observed = null;
            try
            {
                menu.Items.Remove(first);
            }
            catch (Exception exception)
            {
                observed = exception;
            }

            menu.Measure(new(SurfaceWidth, SurfaceWidth));
            var host = ThemeTemplateTree.FindDescendant<WrapPanel>(menu)!;
            SettleFades(owner, 0);
            var retired = menu.Items.IsEmpty && host.Children.Count == 0 && owner.OwnedWindows.Count == 0;
            owner.Close();
            return (retired, succeeded: observed is null);
        });
        await Assert.That(result.retired).IsTrue();
        await Assert.That(result.succeeded).IsTrue();
    }

    /// <summary>Installs one nested collection mutation and an optional subsequent failure.</summary>
    /// <param name="menu">The collection owner.</param>
    /// <param name="first">The closing item.</param>
    /// <param name="second">The sibling removed by the callback.</param>
    /// <param name="replacement">The replacement occurrence to realize.</param>
    /// <param name="failAfterReentry">Whether to fail after realization.</param>
    /// <returns>The original callback failure identity.</returns>
    private static InvalidOperationException InstallCollectionReentry(Menu menu, MenuItem first, MenuItem second, MenuItem replacement, bool failAfterReentry)
    {
        var reentered = false;
        var failure = new InvalidOperationException("collection close failure");
        first.SubmenuClosed += (_, _) =>
        {
            if (reentered)
            {
                return;
            }

            reentered = true;
            menu.Items.Remove(second);
            _ = menu.Items.Add(replacement);
            menu.Measure(new(SurfaceWidth, SurfaceWidth));
            if (!failAfterReentry)
            {
                return;
            }

            throw failure;
        };
        return failure;
    }

    /// <summary>Creates the control outside the collection test stack frame.</summary>
    /// <param name="command">The retained publisher.</param>
    /// <returns>A weak control reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<MenuItem> CreateAbandonedItem(TestCommand command) => new(new MenuItem { Header = "Collect", Command = command });

    /// <summary>Lets the closing fades of the popups of a window end: the surface of a popup that fades stays owned by its window until the fade ends.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="remaining">The number of surfaces that stay owned.</param>
    private static void SettleFades(Window owner, int remaining)
    {
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        _ = SpinWait.SpinUntil(
            () =>
            {
                dispatcher.Pump();
                return owner.OwnedWindows.Count <= remaining;
            },
            TimeSpan.FromSeconds(FadeSettleSeconds));
    }

    /// <summary>Runs popup scenarios with genuine Window ownership on an isolated dispatcher.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The scenario.</param>
    /// <returns>The scenario result.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var field = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var application = field.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                field.SetValue(null, null);
                PresentationRuntime.HostFactory = new TestHostFactory();
                completion.SetResult(scenario());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            field.SetValue(null, application);
        }
    }

    /// <summary>Creates deterministic desktop surface hosts.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new TestHost();
    }

    /// <summary>Implements the desktop popup capability without an operating-system window.</summary>
    private sealed class TestHost : IPopupWindowHost
    {
        /// <summary>The deterministic desktop work-area extent.</summary>
        private const double DesktopExtent = 1000;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public Point ClientOrigin => default;

        /// <inheritdoc/>
        public Rect WorkArea => new(0, 0, DesktopExtent, DesktopExtent);

        /// <inheritdoc/>
        public void ConfigurePopup(Rect bounds, bool activate)
        {
        }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Exposes a legal property callback failure while retiring selection.</summary>
    private sealed class ThrowingHighlightMenuItem : MenuItem
    {
        /// <summary>Gets the first callback failure identity.</summary>
        internal InvalidOperationException Failure { get; } = new("highlight retirement failure");

        /// <summary>Gets or sets whether clearing selection fails.</summary>
        internal bool ThrowOnRetirement { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (!ThrowOnRetirement || e.Property != IsHighlightedProperty || e.NewValue is not false)
            {
                return;
            }

            throw Failure;
        }
    }

    /// <summary>Reopens once through the public property-change hook during closed-state publication.</summary>
    private sealed class ReopeningMenuItem : MenuItem
    {
        /// <summary>Gets or sets whether the next close publication requests reopening.</summary>
        internal bool ReopenOnClose { get; set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (!ReopenOnClose || e.Property != IsSubmenuOpenProperty || e.NewValue is not false)
            {
                return;
            }

            ReopenOnClose = false;
            IsSubmenuOpen = true;
        }
    }

    /// <summary>Fails a property notification while an earlier operation failure is being rolled back.</summary>
    private sealed class ThrowingRollbackMenuItem : MenuItem
    {
        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property != IsSubmenuOpenProperty || e.NewValue is not false)
            {
                return;
            }

            throw new InvalidOperationException("rollback notification failure");
        }
    }

    /// <summary>Records ordinary command eligibility and execution.</summary>
    private sealed class TestCommand : ICommand
    {
        /// <summary>Stores subscribers for lifetime assertions.</summary>
        private EventHandler? _changed;

        /// <inheritdoc/>
        public event EventHandler? CanExecuteChanged
        {
            add
            {
                OnSubscribe?.Invoke();
                _changed += value;
                OnSubscribed?.Invoke();
            }

            remove => _changed -= value;
        }

        /// <summary>Gets or sets a callback before subscriber insertion.</summary>
        internal Action? OnSubscribe { get; set; }

        /// <summary>Gets or sets a callback after subscriber insertion.</summary>
        internal Action? OnSubscribed { get; set; }

        /// <summary>Gets or sets execution eligibility.</summary>
        internal bool Allowed { get; set; } = true;

        /// <summary>Gets execution count.</summary>
        internal int Executions { get; private set; }

        /// <summary>Gets subscription count.</summary>
        internal int Subscribers => _changed?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets execution callback.</summary>
        internal Action? OnExecute { get; set; }

        /// <summary>Gets query count.</summary>
        internal int Queries { get; private set; }

        /// <summary>Gets the latest query thread.</summary>
        internal int LastQueryThread { get; private set; }

        /// <summary>Gets or sets an eligibility callback.</summary>
        internal Action? OnQuery { get; set; }

        /// <inheritdoc/>
        public bool CanExecute(object? parameter)
        {
            Queries++;
            LastQueryThread = Environment.CurrentManagedThreadId;
            OnQuery?.Invoke();
            return Allowed;
        }

        /// <inheritdoc/>
        public void Execute(object? parameter)
        {
            Executions++;
            OnExecute?.Invoke();
        }

        /// <summary>Raises an eligibility notification.</summary>
        internal void Notify() => _changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Provides deterministic dimensions without native font services.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Supplies the shared command to a nested binding.</summary>
    /// <param name="SharedCommand">The command exposed through inherited context.</param>
    private sealed record CommandContext(ICommand SharedCommand);
}
