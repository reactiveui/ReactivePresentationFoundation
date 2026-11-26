// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.MouseCaptureProviderContract;

/// <summary>Verifies provider-backed capture without opening native windows.</summary>
[NotInParallel]
public sealed partial class MouseCaptureProviderTests
{
    /// <summary>WPF raises Got for the nested acquisition and then for the current owner when the outer Lost dispatch returns.</summary>
    private const int WpfReentrantGotCount = 2;

    /// <summary>Detached capture is reevaluated after input even when an implicit gesture no longer exists.</summary>
    /// <param name="reattach">Whether the subtree is restored before queued reevaluation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task DetachReevaluationUsesCurrentTree(bool reattach) => Run(async () =>
    {
        var target = new Border();
        var panel = new Grid();
        _ = panel.Children.Add(target);
        using var source = new CaptureSource(panel);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(source);
        await Assert.That(target.CaptureMouse()).IsTrue();
        source.Root.Children.Remove(panel);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(target);
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(source);
        if (reattach)
        {
            _ = source.Root.Children.Add(panel);
        }

        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(reattach ? target : null);
        await Assert.That(source.Root.IsMouseCaptureWithin).IsEqualTo(reattach);
        await Assert.That(source.Provider.Releases).IsEqualTo(reattach ? 0 : 1);
    });

    /// <summary>Queued work evaluates replacement capture rather than the old owner that scheduled it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task QueuedReevaluationUsesReplacementOwner() => Run(static async () =>
    {
        var first = new Border();
        var second = new Border();
        using var source = new CaptureSource(first);
        _ = source.Root.Children.Add(second);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        _ = first.CaptureMouse();
        first.IsHitTestVisible = false;
        _ = second.CaptureMouse();
        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
        await Assert.That(first.IsMouseCaptured).IsFalse();
        await Assert.That(second.IsMouseCaptured).IsTrue();
        await Assert.That(source.Provider.Releases).IsEqualTo(0);
    });

    /// <summary>Reparenting is validated against the active source at reevaluation time.</summary>
    /// <param name="activateDestination">Whether input activates the destination before reevaluation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task ReparentReevaluationUsesCurrentActiveSource(bool activateDestination) => Run(async () =>
    {
        var target = new Border();
        using var first = new CaptureSource(target);
        using var second = new CaptureSource(new Border());
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = target.CaptureMouse();
        first.Root.Children.Remove(target);
        _ = second.Root.Children.Add(target);
        if (activateDestination)
        {
            mouse.ActivateCaptureSource(second);
        }

        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(activateDestination ? target : null);
        await Assert.That(first.Root.IsMouseCaptureWithin).IsFalse();
        await Assert.That(second.Root.IsMouseCaptureWithin).IsEqualTo(activateDestination);
    });

    /// <summary>A stale source cannot retire a new provider's capture or active source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task FormerSourceCannotCancelReplacement() => Run(static async () =>
    {
        var firstTarget = new Border();
        var secondTarget = new Border();
        using var first = new CaptureSource(firstTarget);
        using var second = new CaptureSource(secondTarget);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = firstTarget.CaptureMouse();
        mouse.ActivateCaptureSource(second);
        _ = secondTarget.CaptureMouse();
        mouse.CancelProviderCapture(first, first.Provider);
        mouse.DeactivateCaptureSource(first);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(secondTarget);
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(second);
        mouse.DeactivateCaptureSource(second);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(mouse.ActiveSource).IsNull();
    });

    /// <summary>A source transition queues current-owner reevaluation when per-window native loss arrives later.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ActiveSourceTransitionReevaluatesFormerOwner() => Run(static async () =>
    {
        var target = new Border();
        using var first = new CaptureSource(target);
        using var second = new CaptureSource(new Border());
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = target.CaptureMouse();
        mouse.ActivateCaptureSource(second);
        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(first.Provider.Releases).IsEqualTo(1);
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(second);
    });

    /// <summary>Loss observers see cleared flags and may capture through a replacement provider.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task LostCapturePreservesReentrantReplacement() => Run(static async () =>
    {
        var firstTarget = new Border();
        var secondTarget = new Border();
        using var first = new CaptureSource(firstTarget);
        using var second = new CaptureSource(secondTarget);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = firstTarget.CaptureMouse();
        var clearDuringLost = false;
        firstTarget.LostMouseCapture += (_, _) =>
        {
            clearDuringLost = Mouse.Captured is null && !firstTarget.IsMouseCaptured && !first.Root.IsMouseCaptureWithin;
            mouse.ActivateCaptureSource(second);
            _ = secondTarget.CaptureMouse();
        };
        _ = Mouse.Capture(null);
        await Assert.That(clearDuringLost).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(secondTarget);
        await Assert.That(second.Root.IsMouseCaptureWithin).IsTrue();
    });

    /// <summary>Matches the event counts of WPF11 ChangeMouseCapture lines1028–1047 when Lost acquires a replacement.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ReentrantLostCaptureMatchesWpfCurrentOwnerGotCount() => Run(static async () =>
    {
        var first = new Border();
        var second = new Border();
        using var source = new CaptureSource(first);
        _ = source.Root.Children.Add(second);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        var lost = 0;
        var got = 0;
        first.LostMouseCapture += (_, _) =>
        {
            lost++;
            _ = second.CaptureMouse();
        };
        second.GotMouseCapture += (_, _) => got++;
        _ = first.CaptureMouse();
        _ = Mouse.Capture(null);
        await Assert.That(lost).IsEqualTo(1);
        await Assert.That(got).IsEqualTo(WpfReentrantGotCount);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
    });

    /// <summary>Native acquisition failure leaves the original logical owner and flags intact.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task AcquisitionFailurePreservesCapture() => Run(static async () =>
    {
        var first = new Border();
        var second = new Border();
        using var source = new CaptureSource(first);
        _ = source.Root.Children.Add(second);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        _ = first.CaptureMouse();
        source.Provider.AcquisitionSucceeds = false;
        await Assert.That(second.CaptureMouse()).IsFalse();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(first);
        await Assert.That(first.IsMouseCaptured).IsTrue();
        await Assert.That(second.IsMouseCaptured).IsFalse();
    });

    /// <summary>Capture acquisition hides the old owner while the provider reports synchronous input.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task AcquisitionCallbacksDoNotSeeFormerCapture() => Run(static async () =>
    {
        var first = new Border();
        var second = new Border();
        using var source = new CaptureSource(first);
        _ = source.Root.Children.Add(second);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        _ = first.CaptureMouse();
        var hidden = false;
        source.Provider.Acquiring = () => hidden = Mouse.Captured is null;
        _ = second.CaptureMouse();
        await Assert.That(hidden).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
    });

    /// <summary>WPF completes the successful outer acquisition after a provider callback captures another owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task SynchronousNestedAcquisitionMatchesWpfOuterCompletion() => Run(static async () =>
    {
        var outer = new Border();
        var nested = new Border();
        using var source = new CaptureSource(outer);
        _ = source.Root.Children.Add(nested);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        source.Provider.Acquiring = () =>
        {
            source.Provider.Acquiring = null;
            _ = nested.CaptureMouse();
        };
        await Assert.That(outer.CaptureMouse()).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(outer);
        await Assert.That(nested.IsMouseCaptured).IsFalse();
        await Assert.That(outer.IsMouseCaptured).IsTrue();
    });

    /// <summary>WPF's same-owner fast path retains the existing mode after a second native acquisition.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task SameOwnerCaptureRetainsWpfMode() => Run(static async () =>
    {
        var target = new Border();
        using var source = new CaptureSource(target);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(source);
        await Assert.That(mouse.Capture(target, CaptureMode.Element)).IsTrue();
        await Assert.That(mouse.Capture(target, CaptureMode.SubTree)).IsTrue();
        await Assert.That(mouse.CaptureMode).IsEqualTo(CaptureMode.Element);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(target);
    });

    /// <summary>Recapturing a reparented owner releases the provider that acquired it while retaining WPF's existing mode and events.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task SameOwnerRecaptureRefreshesProviderOwnership() => Run(static async () =>
    {
        var target = new Border();
        using var first = new CaptureSource(target);
        using var second = new CaptureSource(new Border());
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = mouse.Capture(target, CaptureMode.Element);
        var gained = 0;
        target.GotMouseCapture += (_, _) => gained++;
        first.Root.Children.Remove(target);
        _ = second.Root.Children.Add(target);
        mouse.ActivateCaptureSource(second);
        _ = mouse.Capture(target, CaptureMode.SubTree);
        await Assert.That(mouse.CaptureMode).IsEqualTo(CaptureMode.Element);
        await Assert.That(gained).IsEqualTo(0);
        _ = Mouse.Capture(null);
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(first.Provider.Releases).IsEqualTo(0);
        await Assert.That(second.Provider.Releases).IsEqualTo(1);
        await Assert.That(first.Root.IsMouseCaptureWithin).IsFalse();
        await Assert.That(second.Root.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>Explicit release completes through its provider even before the first native activation report.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ReleaseBeforeFirstActivationClearsCapture() => Run(static async () =>
    {
        var target = new Border();
        using var source = new CaptureSource(target);
        await Assert.That(target.CaptureMouse()).IsTrue();
        await Assert.That(Mouse.PrimaryDevice.ActiveSource).IsNull();
        await Assert.That(Mouse.Capture(null)).IsTrue();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(target.IsMouseCaptured).IsFalse();
        await Assert.That(source.Root.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>Explicit release follows the provider retaining ownership independently of the current input source.</summary>
    /// <param name="retireSource">Whether the owning source retires instead of explicitly releasing.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task FormerProviderCanRetireItsOwnCapture(bool retireSource) => Run(async () =>
    {
        var target = new Border();
        using var first = new CaptureSource(target);
        using var second = new CaptureSource(new Border());
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = target.CaptureMouse();
        mouse.ActivateCaptureSource(second);
        if (retireSource)
        {
            first.Dispose();
        }
        else
        {
            _ = Mouse.Capture(null);
        }

        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(target.IsMouseCaptured).IsFalse();
        await Assert.That(first.Root.IsMouseCaptureWithin).IsFalse();
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(second);
    });

    /// <summary>A later portable host keeps its source and legacy capture behavior after provider-backed input.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task PortableInputRestoresLegacySourceTracking() => Run(static async () =>
    {
        var firstTarget = new Border();
        using var first = new CaptureSource(firstTarget);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = firstTarget.CaptureMouse();
        _ = Mouse.Capture(null);
        mouse.DeactivateCaptureSource(first);
        var portableTarget = new Border();
        using var portable = new CaptureSource(portableTarget, providerEnabled: false);
        mouse.RecordPointer(portable.Root, new());
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(portable);
        await Assert.That(portableTarget.CaptureMouse()).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(portableTarget);
        _ = Mouse.Capture(null);
    });

    /// <summary>A nonvisual capture owner is reevaluated when its containing visual association is removed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ContentOwnerDetachmentRetiresCaptureWithinFlags() => Run(static async () =>
    {
        var host = new Border();
        var content = new ContentElement();
        ContentOperations.SetParent(content, host);
        using var source = new CaptureSource(host);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        await Assert.That(content.CaptureMouse()).IsTrue();
        await Assert.That(source.Root.IsMouseCaptureWithin).IsTrue();
        ContentOperations.SetParent(content, null!);
        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(content.IsMouseCaptured).IsFalse();
        await Assert.That(content.IsMouseCaptureWithin).IsFalse();
        await Assert.That(source.Root.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>Three-dimensional owners publish capture-within flags through their viewport and retire them after detachment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task ThreeDimensionalOwnerRetiresViewportCaptureWithinFlags() => Run(static async () =>
    {
        var owner = new System.Windows.Media.Media3D.ModelUIElement3D();
        var viewport = new Viewport3D();
        using var source = new CaptureSource(viewport);
        viewport.Children.Add(owner);
        Mouse.PrimaryDevice.ActivateCaptureSource(source);
        await Assert.That(owner.CaptureMouse()).IsTrue();
        await Assert.That(owner.IsMouseCaptureWithin).IsTrue();
        await Assert.That(source.Root.IsMouseCaptureWithin).IsTrue();
        _ = viewport.Children.Remove(owner);
        Dispatcher.CurrentDispatcher.Pump();
        await Assert.That(Mouse.Captured).IsNull();
        await Assert.That(owner.IsMouseCaptured).IsFalse();
        await Assert.That(owner.IsMouseCaptureWithin).IsFalse();
        await Assert.That(source.Root.IsMouseCaptureWithin).IsFalse();
    });

    /// <summary>The provider's native loss report completes release; a report from the old source cannot clear a replacement.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public Task DelayedReleaseReportCannotClearOtherSourceCapture() => Run(static async () =>
    {
        var firstTarget = new Border();
        var secondTarget = new Border();
        using var first = new CaptureSource(firstTarget);
        using var second = new CaptureSource(secondTarget);
        var mouse = Mouse.PrimaryDevice;
        mouse.ActivateCaptureSource(first);
        _ = firstTarget.CaptureMouse();
        first.Provider.DelayLossReport = true;
        _ = Mouse.Capture(null);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(firstTarget);
        mouse.ActivateCaptureSource(second);
        _ = secondTarget.CaptureMouse();
        first.Provider.ReportLoss();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(secondTarget);
        await Assert.That(mouse.ActiveSource).IsSameReferenceAs(second);
    });

    /// <summary>Runs each scenario on its own dispatcher so ambient sources and queued work cannot cross tests.</summary>
    /// <param name="scenario">The asynchronous test body.</param>
    /// <returns>The result from its dispatcher thread.</returns>
    private static Task Run(Func<Task> scenario)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            var frame = new DispatcherFrame();
            _ = Execute(scenario, completion, frame);
            Dispatcher.PushFrame(frame);
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Publishes test failures while always ending the private dispatcher frame.</summary>
    /// <param name="scenario">The test body.</param>
    /// <param name="completion">The result receiver.</param>
    /// <param name="frame">The private dispatcher frame.</param>
    /// <returns>The execution task.</returns>
    private static async Task Execute(Func<Task> scenario, TaskCompletionSource completion, DispatcherFrame frame)
    {
        try
        {
            await scenario();
            completion.SetResult();
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
        finally
        {
            frame.Continue = false;
        }
    }

    /// <summary>A registered presentation source whose capture operations have no desktop effects.</summary>
    private sealed class CaptureSource : PresentationSource, IDisposable
    {
        /// <summary>The finite layout extent used by the fixture.</summary>
        private const double Extent = 40;

        /// <summary>Whether the fixture opts in to native provider behavior.</summary>
        private readonly bool _providerEnabled;

        /// <summary>Creates the provider only after construction, so it cannot observe a partial source.</summary>
        private CaptureProvider? _provider;

        /// <summary>Initializes a new instance of the <see cref="CaptureSource"/> class.</summary>
        /// <param name="child">The test child.</param>
        /// <param name="providerEnabled">Whether this source implements the provider contract.</param>
        internal CaptureSource(UIElement child, bool providerEnabled = true)
        {
            _providerEnabled = providerEnabled;
            _ = Root.Children.Add(child);
            AddSource();
            RootVisual = Root;
            Root.UpdateIsVisibleCache();
            Root.Measure(new(Extent, Extent));
            Root.Arrange(new(0, 0, Extent, Extent));
        }

        /// <summary>Gets the test root.</summary>
        internal CaptureRoot Root { get; } = new();

        /// <summary>Gets the provider controlled by the test.</summary>
        internal CaptureProvider Provider => _provider ??= new(this);

        /// <inheritdoc/>
        internal override IMouseCaptureProvider? MouseCaptureProvider => _providerEnabled ? Provider : null;

        /// <inheritdoc/>
        public void Dispose()
        {
            RemoveSource();
            if (_provider is not null)
            {
                Mouse.PrimaryDevice.RetireCaptureProvider(this, _provider);
            }

            Mouse.PrimaryDevice.DeactivateCaptureSource(this);
        }

        /// <inheritdoc/>
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }

    /// <summary>Represents the connected presentation root without creating a native host.</summary>
    private sealed class CaptureRoot : UIElement
    {
        /// <summary>Stores the children only after this root is fully constructed.</summary>
        private VisualCollection? _children;

        /// <summary>Gets the actual visual children of the fixture root.</summary>
        internal VisualCollection Children => _children ??= new(this);

        /// <inheritdoc/>
        internal override bool IsPresentationRoot => true;
    }

    /// <summary>Reports acquisition and synchronous native loss to the actual mouse device.</summary>
    /// <param name="source">The provider's source.</param>
    private sealed class CaptureProvider(CaptureSource source) : IMouseCaptureProvider
    {
        /// <summary>Gets or sets whether the provider can acquire capture.</summary>
        internal bool AcquisitionSucceeds { get; set; } = true;

        /// <summary>Gets or sets the synchronous acquisition observer.</summary>
        internal Action? Acquiring { get; set; }

        /// <summary>Gets or sets whether the test holds the native loss report until requested.</summary>
        internal bool DelayLossReport { get; set; }

        /// <summary>Gets the native release count.</summary>
        internal int Releases { get; private set; }

        /// <inheritdoc/>
        public bool CaptureMouse()
        {
            Acquiring?.Invoke();
            return AcquisitionSucceeds;
        }

        /// <inheritdoc/>
        public void ReleaseMouseCapture()
        {
            Releases++;
            if (DelayLossReport)
            {
                return;
            }

            var mouse = Mouse.PrimaryDevice;
            mouse.CancelProviderCapture(source, this, mouse.ProviderCaptureVersion);
        }

        /// <summary>Reports the native loss using the provider's original source identity.</summary>
        internal void ReportLoss() => Mouse.PrimaryDevice.CancelProviderCapture(source, this);
    }
}
