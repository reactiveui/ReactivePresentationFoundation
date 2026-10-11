// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Threading;
using RPF.Accessibility.Mirror;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the accessibility tree of a window that the macOS backend serves: it is built from the real peers on the UI thread, and it posts and acts like a screen reader expects.</summary>
[NotInParallel]
public sealed class MacAccessibilityTreeTests
{
    /// <summary>The first content of the button.</summary>
    private const string Save = "Save";

    /// <summary>How long a thread may take to start or stop.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(30);

    /// <summary>The tree is built on the UI thread from the peers: the window node, its role and the button below it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TreeIsBuiltFromThePeersOnTheUiThread()
    {
        var facts = await OnUiThread(static _ =>
        {
            var fixture = new TreeFixture();
            var started = fixture.Tree.EnsureStarted();
            var store = fixture.Tree.Store!;
            var button = fixture.FindButton();
            var windowRole = MacAccessibilityRoles.Of(store, fixture.Tree.WindowSlot()).Role;
            var buttonRole = MacAccessibilityRoles.Of(store, button).Role;
            var title = MacAccessibilityProperties.Title(store, button);
            var topLevel = fixture.Tree.TopLevelSlots().Length;
            fixture.Tree.Dispose();
            return (Started: started, WindowRole: windowRole, ButtonRole: buttonRole, Title: title, TopLevel: topLevel);
        });
        await Assert.That(facts.Started).IsTrue();
        await Assert.That(facts.WindowRole).IsEqualTo(MacAccessibilityNames.Window);
        await Assert.That(facts.ButtonRole).IsEqualTo(MacAccessibilityNames.Button);
        await Assert.That(facts.Title).IsEqualTo(Save);
        await Assert.That(facts.TopLevel).IsGreaterThan(0);
    }

    /// <summary>A thread that does not own the peers cannot build the tree, and a disposed tree is not built again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyTheUiThreadBuildsTheTree()
    {
        var results = await OnUiThread(static _ =>
        {
            var fixture = new TreeFixture();
            var fromOtherThread = true;
            var other = new Thread(() => fromOtherThread = fixture.Tree.EnsureStarted());
            other.Start();
            var joined = other.Join(Deadline);
            var notBuilt = fixture.Tree.Store is null;
            fixture.Tree.Dispose();
            return (Joined: joined, FromOtherThread: fromOtherThread, NotBuilt: notBuilt, AfterDispose: fixture.Tree.EnsureStarted());
        });
        await Assert.That(results.Joined).IsTrue();
        await Assert.That(results.FromOtherThread).IsFalse();
        await Assert.That(results.NotBuilt).IsTrue();
        await Assert.That(results.AfterDispose).IsFalse();
    }

    /// <summary>A change of the check box posts a value change, and a pressed button is clicked.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangesPostAndPressesClick()
    {
        var outcome = await OnUiThread(static dispatcher =>
        {
            var fixture = new TreeFixture();
            var started = fixture.Tree.EnsureStarted();
            var button = fixture.FindButton();
            var clicked = false;
            fixture.Button.Click += (_, _) => clicked = true;
            fixture.CheckBox.IsChecked = true;
            fixture.Tree.ProcessPending();
            var pressed = MacAccessibilityActions.Perform(fixture.Tree.Store!, fixture.Tree.Requests!, button, MacAccessibilityAction.Press);
            Pump(dispatcher);
            var values = fixture.Poster.Count(MacNotification.ValueChanged);
            fixture.Tree.Dispose();
            return (Started: started, Pressed: pressed, Clicked: clicked, Values: values);
        });
        await Assert.That(outcome.Started).IsTrue();
        await Assert.That(outcome.Pressed).IsTrue();
        await Assert.That(outcome.Clicked).IsTrue();
        await Assert.That(outcome.Values).IsGreaterThan(0);
    }

    /// <summary>Runs queued work of the dispatcher, including requests the mirror posts to it.</summary>
    /// <param name="dispatcher">The dispatcher of the UI thread.</param>
    private static void Pump(Dispatcher dispatcher)
    {
        var frame = new DispatcherFrame();
        _ = dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.ApplicationIdle);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Runs a function on a new thread that owns a dispatcher, and returns its result.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="work">The function; it receives the dispatcher of the thread.</param>
    /// <returns>The result.</returns>
    private static async Task<T> OnUiThread<T>(Func<Dispatcher, T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(work(Dispatcher.CurrentDispatcher));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        })
        { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(Deadline);
        _ = thread.Join(Deadline);
        return result;
    }

    /// <summary>A window with a button, and the tree that serves it.</summary>
    private sealed class TreeFixture
    {
        /// <summary>The content of the check box.</summary>
        private const string Remember = "Remember me";

        /// <summary>The width of the window the tests lay out.</summary>
        private const double WindowWidth = 300;

        /// <summary>The height of the window the tests lay out.</summary>
        private const double WindowHeight = 200;

        /// <summary>Initializes a new instance of the <see cref="TreeFixture"/> class. It must run on the UI thread.</summary>
        internal TreeFixture()
        {
            Button = new() { Content = Save };
            var panel = new StackPanel();
            _ = panel.Children.Add(Button);
            CheckBox = new() { Content = Remember };
            _ = panel.Children.Add(CheckBox);
            Window = new() { Title = "Main", Content = panel, Template = new(typeof(Window)) { VisualTree = new(typeof(ContentPresenter)) } };
            _ = Window.ApplyTemplate();
            Window.Measure(new(WindowWidth, WindowHeight));
            Window.Arrange(new(0, 0, WindowWidth, WindowHeight));
            Poster = new();
            Tree = new(Window, Poster);
        }

        /// <summary>Gets the button.</summary>
        internal Button Button { get; }

        /// <summary>Gets the check box.</summary>
        internal CheckBox CheckBox { get; }

        /// <summary>Gets the window.</summary>
        internal Window Window { get; }

        /// <summary>Gets the poster that records the notifications.</summary>
        internal TreePoster Poster { get; }

        /// <summary>Gets the tree under test.</summary>
        internal MacAccessibilityTree Tree { get; }

        /// <summary>Finds the node of the button below the window.</summary>
        /// <returns>The slot, or -1.</returns>
        internal int FindButton() => Find(Tree.Store!, Tree.WindowSlot());

        /// <summary>Finds the first button below a node.</summary>
        /// <param name="store">The nodes.</param>
        /// <param name="slot">The node to search from.</param>
        /// <returns>The slot, or -1.</returns>
        private static int Find(NodeStore store, int slot)
        {
            foreach (var child in store.At(slot).Children)
            {
                if (store.At(child).ControlType == AutomationControlType.Button)
                {
                    return child;
                }

                var found = Find(store, child);
                if (found >= 0)
                {
                    return found;
                }
            }

            return -1;
        }
    }

    /// <summary>Counts the notifications posted.</summary>
    private sealed class TreePoster : IMacAccessibilityPoster
    {
        /// <summary>The notifications posted, in order.</summary>
        private readonly List<MacNotification> _posted = [];

        /// <inheritdoc/>
        public void Post(MacAccessibilityTag target, MacNotification notification) => _posted.Add(notification);

        /// <inheritdoc/>
        public void Announce(MacAccessibilityTag target, string message, int priority)
        {
            // The tree tests only count notifications.
        }

        /// <summary>Counts the posts of a notification.</summary>
        /// <param name="notification">The notification.</param>
        /// <returns>The number of posts.</returns>
        internal int Count(MacNotification notification)
        {
            var count = 0;
            foreach (var posted in _posted)
            {
                count += posted == notification ? 1 : 0;
            }

            return count;
        }
    }
}
