// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that closed text controls cannot contaminate a later layout operation.</summary>
[NotInParallel]
public sealed class TextLayoutIsolationTests
{
    /// <summary>Closing a content-sized submenu must settle text layout before restoring text services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MenuSizingFixtureDoesNotLeaveTextLayoutForBorderOnlyWindow()
    {
        var shown = await OnOwner(new DesktopControlRenderingTests().MenuSeparatorPreservesContentSizedOwnedPopup);
        await Assert.That(shown).IsTrue();
    }

    /// <summary>Closing nested menus must settle text layout before restoring text services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedMenuFixtureDoesNotLeaveTextLayoutForBorderOnlyWindow()
    {
        var shown = await OnOwner(new DesktopControlRenderingTests().NestedMenusPaintOwnedPopupSurfacesAndCloseWithOwner);
        await Assert.That(shown).IsTrue();
    }

    /// <summary>Closing tooltip text must settle layout before restoring text services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToolTipFixtureDoesNotLeaveTextLayoutForBorderOnlyWindow()
    {
        var shown = await OnOwner(new DesktopControlRenderingTests().ToolTipServicePaintsLegiblePlainStringWithoutActivatingItsSurface);
        await Assert.That(shown).IsTrue();
    }

    /// <summary>The dropdown fixture must retire queued text work before restoring its temporary backend.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComboBoxFixtureDoesNotLeaveTextLayoutForBorderOnlyWindow()
    {
        var shown = await OnOwner(new ComboBoxRenderingTests().FaceClickOpensOwnedHostAndItemHitCommitsSelection);
        await Assert.That(shown).IsTrue();
    }

    /// <summary>The editable-text fixture must retire queued work before restoring its temporary backend.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TextBoxFixtureDoesNotLeaveTextLayoutForBorderOnlyWindow()
    {
        var shown = await OnOwner(new TextBoxRenderingTests().MultilineSelectionUsesMeasuredGlyphs);
        await Assert.That(shown).IsTrue();
    }

    /// <summary>Runs both fixture lifetimes on a fresh owning thread.</summary>
    /// <param name="predecessor">The fixture that temporarily registers text services.</param>
    /// <returns>The successor's visibility after owner-thread cleanup has finished.</returns>
    private static Task<bool> OnOwner(Func<Task> predecessor)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() => RunScenario(predecessor, completion)) { IsBackground = true };
        owner.Start();
        return completion.Task;
    }

    /// <summary>Publishes the result only after all dispatcher-affine cleanup has finished.</summary>
    /// <param name="predecessor">The fixture that temporarily registers text services.</param>
    /// <param name="completion">The scenario completion signal.</param>
    private static void RunScenario(Func<Task> predecessor, TaskCompletionSource<bool> completion)
    {
        var previousContext = SynchronizationContext.Current;
        var previousFactory = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var factory = new TestHostFactory();
        Dispatcher? dispatcher = null;
        Exception? failure = null;
        var shown = false;
        try
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            TextServices.Measurer = null;
            PresentationRuntime.HostFactory = factory;
            _ = ExecuteScenario(predecessor, dispatcher, value => shown = value, exception => failure ??= exception);
            Dispatcher.Run();
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
        finally
        {
            // Dispatcher.Run can throw before an awaited fixture reaches its own finally block.
            // Retire every host while a text backend remains available, then restore all ambient state.
            try
            {
                TextServices.Measurer = new SkiaTextMeasurer();
                for (var index = factory.Windows.Count - 1; index >= 0; index--)
                {
                    CaptureCleanup(factory.Windows[index].Close, ref failure);
                }
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
            finally
            {
                if (dispatcher is not null)
                {
                    CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
                }

                PresentationRuntime.HostFactory = previousFactory;
                TextServices.Measurer = previousMeasurer;
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }
        }

        if (failure is null)
        {
            completion.SetResult(shown);
        }
        else
        {
            completion.SetException(failure);
        }
    }

    /// <summary>Attempts independent cleanup while preserving the original scenario failure.</summary>
    /// <param name="cleanup">The cleanup operation on the owning thread.</param>
    /// <param name="failure">The first captured failure.</param>
    private static void CaptureCleanup(Action cleanup, ref Exception? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            failure ??= exception;
        }
    }

    /// <summary>Keeps asynchronous fixture assertions and cleanup on the original dispatcher.</summary>
    /// <param name="predecessor">The fixture that temporarily registers text services.</param>
    /// <param name="dispatcher">The fresh owning dispatcher.</param>
    /// <param name="observe">Records the successor's state.</param>
    /// <param name="fail">Records the original scenario failure.</param>
    /// <returns>The scenario task.</returns>
    private static async Task ExecuteScenario(Func<Task> predecessor, Dispatcher dispatcher, Action<bool> observe, Action<Exception> fail)
    {
        try
        {
            observe(await ShowAfterFixtureCompletes(predecessor));
        }
        catch (Exception exception)
        {
            fail(exception);
        }
        finally
        {
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        }
    }

    /// <summary>Models two tests sharing a dispatcher while only the predecessor registers text services.</summary>
    /// <param name="predecessor">The fixture that temporarily registers text services.</param>
    /// <returns>Whether the text-free successor became visible.</returns>
    private static async Task<bool> ShowAfterFixtureCompletes(Func<Task> predecessor)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;

        // Exercise the actual fixture and its finally block, including its temporary text services.
        await predecessor();
        dispatcher.VerifyAccess();
        await Assert.That(TextServices.Measurer).IsNull();
        var successor = new Window { Content = new Border() };
        successor.Show();
        successor.UpdateLayout();
        return successor.IsVisible;
    }

    /// <summary>Tracks real presentation roots without creating native windows.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets each requested presentation root.</summary>
        public List<Window> Windows { get; } = [];

        /// <summary>Registers a presentation root and creates its deterministic host.</summary>
        /// <param name="window">The presentation root.</param>
        /// <returns>The host.</returns>
        public IWindowHost Create(Window window)
        {
            Windows.Add(window);
            return new TestHost();
        }
    }

    /// <summary>Accepts the successor's presentation lifecycle without native resources.</summary>
    private sealed class TestHost : IWindowHost
    {
        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; } = true;

        /// <summary>Gets or sets the requested stacking state.</summary>
        public bool Topmost { get; set; }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;

        /// <summary>Accepts presentation invalidation.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Accepts a host pump without dispatching unrelated work.</summary>
        public void Pump()
        {
        }

        /// <summary>Accepts presentation.</summary>
        public void Show()
        {
        }
    }
}
