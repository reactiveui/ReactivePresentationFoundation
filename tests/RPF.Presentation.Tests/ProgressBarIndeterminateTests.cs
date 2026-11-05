// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks actual generic progress drawing, delivered dispatcher ticks and owned presentation lifetime.</summary>
[NotInParallel]
public sealed class ProgressBarIndeterminateTests
{
    /// <summary>The independently chosen candidate feedback cadence.</summary>
    private const int TickMilliseconds = 40;

    /// <summary>The bounded actual foreign-thread join.</summary>
    private const int OwnerJoinSeconds = 4;

    /// <summary>The configured range upper boundary and long-axis track extent.</summary>
    private const double Extent = 100;

    /// <summary>The actual track cross-axis extent.</summary>
    private const double CrossExtent = 20;

    /// <summary>The final real range value used to demonstrate independent generic feedback.</summary>
    private const double ConfiguredValue = 75;

    /// <summary>The candidate's independent generic segment fraction.</summary>
    private const double SegmentFraction = 0.25;

    /// <summary>The combined opposing default border inset.</summary>
    private const double BorderInset = 2;

    /// <summary>The default track plus indicator command count.</summary>
    private const int ChromeCommands = 2;

    /// <summary>The bounded explicit collections used to observe a detached control's lifetime.</summary>
    private const int CollectionAttempts = 3;

    /// <summary>Retains the real stopped timer only to verify its callback cannot retain the detached control.</summary>
    private static readonly FieldInfo FeedbackTimerField = typeof(ProgressBar).GetField("_feedbackTimer", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>The dependency property defaults false and retains actual local, clear and range semantics.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultLocalAndClearPreserveActualRangeValue()
    {
        var progress = new ProgressBar { Value = ConfiguredValue };
        var initial = progress.IsIndeterminate;
        var initialLocal = progress.ReadLocalValue(ProgressBar.IsIndeterminateProperty);
        progress.SetValue(ProgressBar.IsIndeterminateProperty, true);
        var enabled = progress.IsIndeterminate;
        var local = (bool)progress.ReadLocalValue(ProgressBar.IsIndeterminateProperty)!;
        progress.ClearValue(ProgressBar.IsIndeterminateProperty);
        var cleared = progress.IsIndeterminate;
        var value = progress.Value;
        var metadata = ProgressBar.IsIndeterminateProperty.GetMetadata(typeof(ProgressBar));
        await Assert.That(initial).IsFalse();
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(enabled).IsTrue();
        await Assert.That(local).IsTrue();
        await Assert.That(cleared).IsFalse();
        await Assert.That(value).IsEqualTo(ConfiguredValue);
        await Assert.That((bool)metadata.DefaultValue!).IsFalse();
        await Assert.That(ProgressBar.IsIndeterminateProperty.PropertyType).IsEqualTo(typeof(bool));
    }

    /// <summary>Checks real load/start and immediate unload/stop for derived true defaults and first enable after a false base was loaded.</summary>
    /// <param name="metadataDefault">Whether actual derived metadata supplies true before construction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EffectiveDefaultAndFirstEnableOwnActualLifecycle(bool metadataDefault)
    {
        var result = ObserveOnOwner(() => ObserveEffectiveDefaultLifecycle(metadataDefault));
        await Assert.That(result.InitialMode).IsEqualTo(metadataDefault);
        await Assert.That(result.InitialUnset).IsTrue();
        await Assert.That(result.Loaded).IsTrue();
        await Assert.That(result.InitialCalls).IsEqualTo(metadataDefault ? 1 : 0);
        await Assert.That(result.ActiveCalls).IsEqualTo(1);
        await Assert.That(result.ActiveOwner).IsTrue();
        await Assert.That(result.StoppedBeforeNextTick).IsTrue();
        await Assert.That(result.Unloaded).IsTrue();
        await Assert.That(result.AfterUnloadCalls).IsEqualTo(0);
        await Assert.That(result.Value).IsEqualTo(ConfiguredValue);
    }

    /// <summary>Generic output is nonempty and range independent along either real track axis.</summary>
    /// <param name="vertical">Whether the track is vertical.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GenericDrawingIgnoresValueAndRetainsExplicitBrushes(bool vertical)
    {
        var progress = CreateProgress(vertical);
        progress.IsIndeterminate = true;
        var initial = ReadIndicator(progress);
        progress.Value = ConfiguredValue;
        var afterValue = ReadIndicator(progress);
        var background = Brushes.Red;
        var foreground = Brushes.White;
        progress.Background = background;
        progress.Foreground = foreground;
        using var drawing = new DrawingRecorder();
        progress.RenderDrawing(drawing);
        var track = (RectangleDrawCommand)drawing.Commands[0];
        var fill = (RectangleDrawCommand)drawing.Commands[1];
        var length = vertical ? initial.Height : initial.Width;
        await Assert.That(initial).IsEqualTo(afterValue);
        await Assert.That(length).IsEqualTo((Extent - BorderInset) * SegmentFraction);
        await Assert.That(drawing.Commands.Count).IsEqualTo(ChromeCommands);
        await Assert.That(track.Brush).IsSameReferenceAs(background);
        await Assert.That(fill.Brush).IsSameReferenceAs(foreground);
    }

    /// <summary>Actual Window loading starts owner ticks, produces changed retained geometry, and never changes the numeric value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadedTickMovesGeometryOnOwnerWithoutChangingRange()
    {
        var result = ObservePresented(static (scope, progress) =>
        {
            var invalidations = 0;
            var owner = true;
            progress.Invalidated += (_, _) =>
            {
                invalidations++;
                owner &= progress.Dispatcher.CheckAccess();
            };
            var initial = ReadIndicator(progress);
            scope.Advance(TickMilliseconds);
            var delivered = ReadIndicator(progress);
            return (Initial: initial, Delivered: delivered, Calls: invalidations, Owner: owner, progress.Value);
        });
        await Assert.That(result.Delivered).IsNotEqualTo(result.Initial);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Owner).IsTrue();
        await Assert.That(result.Value).IsEqualTo(ConfiguredValue);
    }

    /// <summary>Hiding, restoring and closing a real Window stop and resume delivered feedback without catch-up.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnVisibilityAndWindowUnloadRetireDeliveredTicks()
    {
        var result = ObservePresented(static (scope, progress) =>
        {
            progress.Visibility = Visibility.Hidden;
            var calls = 0;
            progress.Invalidated += (_, _) => calls++;
            scope.Advance(TickMilliseconds);
            var hiddenCalls = calls;
            progress.Visibility = Visibility.Visible;
            calls = 0;
            scope.Advance(TickMilliseconds);
            var resumedCalls = calls;
            scope.Window.Close();
            scope.Advance(0);
            calls = 0;
            scope.Advance(TickMilliseconds);
            return (Hidden: hiddenCalls, Resumed: resumedCalls, Unloaded: calls, Loaded: progress.IsLoaded, scope.Host.Disposals);
        });
        await Assert.That(result.Hidden).IsEqualTo(0);
        await Assert.That(result.Resumed).IsEqualTo(1);
        await Assert.That(result.Unloaded).IsEqualTo(0);
        await Assert.That(result.Loaded).IsFalse();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>Hidden and collapsed ancestors stop actual tick work until an eligible retained render resumes it.</summary>
    /// <param name="visibility">The actual ancestor visibility branch.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Visibility.Hidden)]
    [Arguments(Visibility.Collapsed)]
    public async Task AncestorVisibilityStopsTickWorkAndRenderResumesIt(Visibility visibility)
    {
        var result = ObserveAncestorVisibility(visibility);
        await Assert.That(result.Drawing.Moving).IsNotEqualTo(result.Drawing.Initial);
        await Assert.That(result.Calls.Active).IsEqualTo(1);
        await Assert.That(result.Calls.FirstHidden).IsEqualTo(0);
        await Assert.That(result.Calls.Idle).IsEqualTo(0);
        await Assert.That(result.Loaded).IsTrue();
        await Assert.That(result.Calls.BeforeRender).IsEqualTo(0);
        await Assert.That(result.Drawing.ResumedStart).IsEqualTo(result.Drawing.Moving);
        await Assert.That(result.Drawing.Resumed).IsNotEqualTo(result.Drawing.ResumedStart);
        await Assert.That(result.Calls.Resumed).IsEqualTo(1);
        await Assert.That(result.Value).IsEqualTo(ConfiguredValue);
    }

    /// <summary>A real intermediate-owner reparent changes eligibility without retaining the former ancestor route.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IntermediateReparentUsesCurrentVisibilityRoute()
    {
        var result = ObserveIntermediateReparent();
        await Assert.That(result.Ownership).IsTrue();
        await Assert.That(result.HiddenCalls).IsEqualTo(0);
        await Assert.That(result.BeforeRenderCalls).IsEqualTo(0);
        await Assert.That(result.Loaded).IsTrue();
        await Assert.That(result.Resumed).IsNotEqualTo(result.Start);
        await Assert.That(result.ResumedCalls).IsEqualTo(1);
        await Assert.That(result.FormerAncestorCalls).IsEqualTo(1);
    }

    /// <summary>A supplied template owns feedback presentation; removing it restarts only the real default track.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplateSuppressesDefaultFeedbackAndTimer()
    {
        var result = ObservePresented(static (scope, progress) =>
        {
            progress.Template = new ControlTemplate { Factory = static _ => new Border() };
            scope.Window.UpdateLayout();
            var calls = 0;
            progress.Invalidated += (_, _) => calls++;
            scope.Advance(TickMilliseconds);
            using var custom = new DrawingRecorder();
            progress.RenderDrawing(custom);
            var stopped = calls;
            progress.Template = null;
            scope.Window.UpdateLayout();
            calls = 0;
            scope.Advance(TickMilliseconds);
            using var restored = new DrawingRecorder();
            progress.RenderDrawing(restored);
            return (Stopped: stopped, Custom: custom.Commands.Count, Restarted: calls, Restored: restored.Commands.Count);
        });
        await Assert.That(result.Stopped).IsEqualTo(0);
        await Assert.That(result.Custom).IsEqualTo(0);
        await Assert.That(result.Restarted).IsEqualTo(1);
        await Assert.That(result.Restored).IsEqualTo(ChromeCommands);
    }

    /// <summary>Changing mode from an actual tick observer stops the timer and restores the real value drawing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDeliveredTickCanRestoreDeterminateMode()
    {
        var result = ObservePresented(static (scope, progress) =>
        {
            var entered = false;
            progress.Invalidated += (_, _) =>
            {
                if (entered)
                {
                    return;
                }

                entered = true;
                progress.IsIndeterminate = false;
            };
            scope.Advance(TickMilliseconds);
            var first = ReadIndicator(progress);
            scope.Advance(TickMilliseconds);
            return (Entered: entered, Indeterminate: progress.IsIndeterminate, First: first, Next: ReadIndicator(progress), progress.Value);
        });
        await Assert.That(result.Entered).IsTrue();
        await Assert.That(result.Indeterminate).IsFalse();
        await Assert.That(result.First).IsEqualTo(result.Next);
        await Assert.That(result.First.Width).IsEqualTo((Extent - BorderInset) * (ConfiguredValue / Extent));
        await Assert.That(result.Value).IsEqualTo(ConfiguredValue);
    }

    /// <summary>The actual public mode setter rejects a foreign owner without changing state or range.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignOwnerCannotChangeMode()
    {
        var progress = new ProgressBar { Value = ConfiguredValue };
        var state = new ForeignObservation();
        var worker = new Thread(() =>
        {
            try
            {
                progress.IsIndeterminate = true;
            }
            catch (Exception exception)
            {
                state.Failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual foreign progress owner did not finish.");
        }

        var mode = progress.IsIndeterminate;
        var value = progress.Value;
        await Assert.That(state.Failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(mode).IsFalse();
        await Assert.That(value).IsEqualTo(ConfiguredValue);
    }

    /// <summary>Dispatcher retirement cancels the real timer without resurrecting work from a later property change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherShutdownCancelsFeedbackAndDoesNotRestart()
    {
        var result = ObservePresented(static (scope, progress) =>
        {
            scope.Dispatcher.InvokeShutdown();
            var calls = 0;
            progress.Invalidated += (_, _) => calls++;
            progress.IsIndeterminate = false;
            progress.IsIndeterminate = true;
            calls = 0;
            scope.Advance(TickMilliseconds);
            return (Calls: calls, Started: scope.Dispatcher.HasShutdownStarted);
        });
        await Assert.That(result.Calls).IsEqualTo(0);
        await Assert.That(result.Started).IsTrue();
    }

    /// <summary>A real timer remains observable without retaining a control after its actual Window unload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Bounded collections prove a retained stopped timer does not root an unloaded control; this lifetime test is outside all allocation and timing profiles.")]
    public async Task RetainedStoppedTimerDoesNotRootUnloadedControl()
    {
        var result = ObserveOnOwner(static () =>
        {
            using var scope = new PresentationScope();
            var observation = PresentAndDetach(scope);
            for (var attempt = 0; attempt < CollectionAttempts; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }

            var collected = !observation.Reference.TryGetTarget(out _);
            var stopped = !observation.Timer.IsEnabled;
            GC.KeepAlive(observation.Timer);
            return (Collected: collected, Stopped: stopped);
        });

        await Assert.That(result.Collected).IsTrue();
        await Assert.That(result.Stopped).IsTrue();
    }

    /// <summary>Publishes inherited visibility without redundant child redraw while preserving requested visibility redraw.</summary>
    /// <returns>The actual owner visibility and invalidation assertions.</returns>
    [Test]
    public async Task AncestorVisibilityPublicationPreservesOwnerRedraw()
    {
        const int expectedVisibilityChanges = 4;
        var result = ObserveOnOwner(static () =>
        {
            using var scope = new PresentationScope();
            var progress = CreateProgress(false);
            var parent = new StackPanel();
            _ = parent.Children.Add(progress);
            scope.Window.Content = parent;
            scope.Window.Show();
            scope.Advance(0);
            var childCalls = 0;
            var parentCalls = 0;
            var visibilityCalls = 0;
            progress.Invalidated += (_, _) => childCalls++;
            parent.Invalidated += (_, _) => parentCalls++;
            progress.IsVisibleChanged += (_, _) => visibilityCalls++;
            parent.Visibility = Visibility.Hidden;
            var hidden = !progress.IsVisible;
            parent.Visibility = Visibility.Visible;
            var inheritedCalls = childCalls;
            var visible = progress.IsVisible;
            progress.Visibility = Visibility.Hidden;
            progress.Visibility = Visibility.Visible;
            return (hidden, visible, inheritedCalls, parentCalls, ownCalls: childCalls - inheritedCalls, visibilityCalls);
        });

        await Assert.That(result.hidden).IsTrue();
        await Assert.That(result.visible).IsTrue();
        await Assert.That(result.inheritedCalls).IsEqualTo(0);
        await Assert.That(result.parentCalls).IsGreaterThan(0);
        await Assert.That(result.ownCalls).IsGreaterThan(0);
        await Assert.That(result.visibilityCalls).IsEqualTo(expectedVisibilityChanges);
    }

    /// <summary>Starts every actual loaded peer before preceding handled or throwing public handlers can block them.</summary>
    /// <param name="throwing">Whether the preceding actual control callback throws its original error.</param>
    /// <returns>The actual owner lifecycle assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EarlierLoadedHandlersCannotBlockInternalFeedback(bool throwing)
    {
        var result = ObserveOnOwner(() => ObserveLifetimeHandler(true, throwing, false, false));
        await AssertLifetimeHandler(result, true, throwing);
        await Assert.That(result.FirstNotifications).IsEqualTo(throwing ? 0 : 1);
        await Assert.That(result.SecondNotifications).IsEqualTo(throwing ? 0 : 1);
    }

    /// <summary>Retires both actual peer timers before preceding handled or throwing unload handlers, including deferred shutdown snapshots.</summary>
    /// <param name="throwing">Whether the actual control callback throws its original error.</param>
    /// <param name="shutdown">Whether genuine dispatcher shutdown commits the pending unload snapshot.</param>
    /// <returns>The actual owner cleanup assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task EarlierUnloadedHandlersCannotBlockInternalRetirement(bool throwing, bool shutdown)
    {
        var result = ObserveOnOwner(() => ObserveLifetimeHandler(false, throwing, shutdown, false));
        await AssertLifetimeHandler(result, false, throwing);
        await Assert.That(result.FirstNotifications).IsEqualTo(0);
        await Assert.That(result.SecondNotifications).IsEqualTo(0);
    }

    /// <summary>Preserves the first parent error while every child timer retires before any public unload callback.</summary>
    /// <returns>The actual independent peer cleanup assertions.</returns>
    [Test]
    public async Task EarlierParentUnloadFailureStillRetiresAllPeers()
    {
        var result = ObserveOnOwner(static () => ObserveLifetimeHandler(false, true, false, true));
        await AssertLifetimeHandler(result, false, true);
        await Assert.That(result.FirstNotifications).IsEqualTo(0);
        await Assert.That(result.SecondNotifications).IsEqualTo(0);
    }

    /// <summary>Retires genuine active timers without consulting a derived mode getter after actual state becomes unloaded.</summary>
    /// <param name="shutdown">Whether real dispatcher retirement commits the deferred unload snapshot.</param>
    /// <returns>The actual state-first retirement assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnloadRetiresBeforeDerivedModeReadFailure(bool shutdown)
    {
        var result = ObserveOnOwner(() => ObserveModeGetterUnload(shutdown));
        await Assert.That(result.Started).IsTrue();
        await Assert.That(result.StoppedBeforeNextTick).IsTrue();
        await Assert.That(result.ActuallyUnloaded).IsTrue();
        await Assert.That(result.GetterFailures).IsEqualTo(0);
        await Assert.That(result.UnloadedCalls).IsEqualTo(1);
        await Assert.That(result.CallbackStopped).IsTrue();
        await Assert.That(result.AllOnOwner).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
        await Assert.That(result.Failure).IsNull();
    }

    /// <summary>Uses a legitimate derived public GetValue failure only after genuine active timer startup.</summary>
    /// <param name="shutdown">Whether actual owner shutdown commits the pending unload.</param>
    /// <returns>Actual timer, getter, callback, failure and cleanup observations.</returns>
    private static (
        bool Started,
        bool StoppedBeforeNextTick,
        bool ActuallyUnloaded,
        int GetterFailures,
        int UnloadedCalls,
        bool CallbackStopped,
        bool AllOnOwner,
        int Disposals,
        Exception? Failure) ObserveModeGetterUnload(bool shutdown)
    {
        using var scope = new PresentationScope();
        var progress = new FaultingUnloadedModeProgressBar { Value = ConfiguredValue, IsIndeterminate = true };
        var peer = CreateProgress(false);
        peer.IsIndeterminate = true;
        var parent = new StackPanel();
        _ = parent.Children.Add(progress);
        _ = parent.Children.Add(peer);
        DispatcherTimer? firstTimer = null;
        DispatcherTimer? secondTimer = null;
        var unloadedCalls = 0;
        var callbackStopped = false;
        var owner = true;
        progress.Unloaded += (_, _) =>
        {
            unloadedCalls++;
            callbackStopped = firstTimer is { IsEnabled: false } && secondTimer is { IsEnabled: false };
            owner &= progress.Dispatcher.CheckAccess();
        };
        scope.Window.Content = parent;
        scope.Window.Show();
        scope.Advance(0);
        firstTimer = FeedbackTimerField.GetValue(progress) as DispatcherTimer;
        secondTimer = FeedbackTimerField.GetValue(peer) as DispatcherTimer;
        var started = firstTimer is { IsEnabled: true } && secondTimer is { IsEnabled: true };
        progress.FailUnloadedModeReads = true;
        scope.Window.Content = null;
        var failure = shutdown
            ? CaptureLifetimeFailure(scope.Dispatcher.InvokeShutdown)
            : CaptureLifetimeFailure(() => scope.Advance(0));
        var stopped = firstTimer is { IsEnabled: false } && secondTimer is { IsEnabled: false };
        var unloaded = !progress.IsLoaded && !peer.IsLoaded;
        scope.Window.Close();
        scope.Advance(0);
        return (started, stopped, unloaded, progress.GetterFailures, unloadedCalls, callbackStopped, owner, scope.Host.Disposals, failure);
    }

    /// <summary>Observes public handlers on actual owner lifecycle without private state or direct rendering.</summary>
    /// <param name="loaded">Whether the preceding handlers observe real loading or unloading.</param>
    /// <param name="throwing">Whether the actual first control handler throws.</param>
    /// <param name="shutdown">Whether to retire a real pending unload through dispatcher shutdown.</param>
    /// <param name="parentThrows">Whether an earlier parent callback supplies the first original failure.</param>
    /// <returns>Actual callbacks, timer state, owner notifications and failure identity.</returns>
    private static LifetimeObservation ObserveLifetimeHandler(bool loaded, bool throwing, bool shutdown, bool parentThrows)
    {
        using var scope = new PresentationScope();
        var pair = new FeedbackPair();
        var result = new LifetimeObservation();
        RegisterLifetimeHandlers(pair, result, loaded, throwing, parentThrows);
        pair.First.IsIndeterminate = true;
        pair.Second.IsIndeterminate = true;
        scope.Window.Content = pair.Parent;
        if (loaded)
        {
            result.Failure = CaptureLifetimeFailure(scope.Window.Show);
            scope.Advance(0);
            ObserveLifetimeNotifications(pair, result);
            scope.Advance(TickMilliseconds);
        }
        else
        {
            scope.Window.Show();
            scope.Advance(0);
            ObserveLifetimeNotifications(pair, result);
        }

        scope.Window.Content = null;
        if (loaded)
        {
            scope.Advance(0);
        }
        else
        {
            result.Failure = shutdown
                ? CaptureLifetimeFailure(scope.Dispatcher.InvokeShutdown)
                : CaptureLifetimeFailure(() => scope.Advance(0));
        }

        result.StoppedBeforeNextTick = pair.AreTimers(false);
        result.ActuallyUnloaded = pair.AreLoaded(false);
        var firstBefore = result.FirstNotifications;
        var secondBefore = result.SecondNotifications;
        scope.Advance(TickMilliseconds);
        result.NoAfterUnloadWork = firstBefore == result.FirstNotifications && secondBefore == result.SecondNotifications;
        return result;
    }

    /// <summary>Registers genuine preceding public callbacks before old-style first mode activation would subscribe.</summary>
    /// <param name="pair">The actual control peers and parent.</param>
    /// <param name="result">The actual callback observations.</param>
    /// <param name="loaded">The actual selected lifetime route.</param>
    /// <param name="throwing">Whether the first control callback throws.</param>
    /// <param name="parentThrows">Whether the parent callback throws an earlier original failure.</param>
    private static void RegisterLifetimeHandlers(FeedbackPair pair, LifetimeObservation result, bool loaded, bool throwing, bool parentThrows)
    {
        var routedEvent = loaded ? FrameworkElement.LoadedEvent : FrameworkElement.UnloadedEvent;
        RoutedEventHandler parentHandler = (_, args) =>
        {
            result.ParentCalls++;
            result.ParentWorkReady = pair.AreTimers(loaded);
            result.ParentStatesCommitted = pair.AreLoaded(loaded);
            result.AllOnOwner &= pair.Parent.Dispatcher.CheckAccess();
            if (parentThrows)
            {
                throw result.ExpectedFailure;
            }

            args.Handled = true;
        };
        RoutedEventHandler firstHandler = (_, args) =>
        {
            result.FirstCalls++;
            result.FirstWorkReady = pair.AreTimers(loaded);
            result.FirstStatesCommitted = pair.AreLoaded(loaded);
            result.AllOnOwner &= pair.First.Dispatcher.CheckAccess();
            if (throwing)
            {
                throw parentThrows ? result.SecondaryFailure : result.ExpectedFailure;
            }

            args.Handled = true;
        };
        RoutedEventHandler peerHandler = (_, _) =>
        {
            result.PeerCalls++;
            result.AllOnOwner &= pair.Second.Dispatcher.CheckAccess();
        };
        pair.Parent.AddHandler(routedEvent, parentHandler);
        pair.First.AddHandler(routedEvent, firstHandler);
        pair.Second.AddHandler(routedEvent, peerHandler);
    }

    /// <summary>Counts actual public eligible-control invalidations on the genuine owner.</summary>
    /// <param name="pair">The actual control peers.</param>
    /// <param name="result">The actual accumulated callback observations.</param>
    private static void ObserveLifetimeNotifications(FeedbackPair pair, LifetimeObservation result)
    {
        pair.First.Invalidated += (_, _) =>
        {
            result.FirstNotifications++;
            result.AllOnOwner &= pair.First.Dispatcher.CheckAccess();
        };
        pair.Second.Invalidated += (_, _) =>
        {
            result.SecondNotifications++;
            result.AllOnOwner &= pair.Second.Dispatcher.CheckAccess();
        };
    }

    /// <summary>Captures only the genuine synchronous owner failure for exact exception-identity assertions.</summary>
    /// <param name="action">The real public Window or dispatcher operation.</param>
    /// <returns>The actual original failure or null when no failure occurred.</returns>
    private static Exception? CaptureLifetimeFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Requires actual internal work before public callbacks and immediate cleanup without a later tick.</summary>
    /// <param name="result">The actual captured synchronous owner observations.</param>
    /// <param name="loaded">Whether the preceding handler observed loading.</param>
    /// <param name="throwing">Whether an actual original public failure was expected.</param>
    /// <returns>The actual asynchronous assertions after owner cleanup.</returns>
    private static async Task AssertLifetimeHandler(LifetimeObservation result, bool loaded, bool throwing)
    {
        await Assert.That(result.ParentCalls).IsEqualTo(1);
        await Assert.That(result.FirstCalls).IsEqualTo(1);
        await Assert.That(result.PeerCalls).IsEqualTo(loaded && throwing ? 0 : 1);
        await Assert.That(result.ParentWorkReady).IsTrue();
        await Assert.That(result.FirstWorkReady).IsTrue();
        await Assert.That(result.ParentStatesCommitted).IsTrue();
        await Assert.That(result.FirstStatesCommitted).IsTrue();
        await Assert.That(result.AllOnOwner).IsTrue();
        await Assert.That(result.StoppedBeforeNextTick).IsTrue();
        await Assert.That(result.ActuallyUnloaded).IsTrue();
        await Assert.That(result.NoAfterUnloadWork).IsTrue();
        await Assert.That(ReferenceEquals(result.Failure, throwing ? result.ExpectedFailure : null)).IsTrue();
    }

    /// <summary>Observes real mode defaults, loading and immediate timer retirement without a retained drawing or private-state mutation.</summary>
    /// <param name="metadataDefault">Whether derived metadata establishes the initial mode.</param>
    /// <returns>Actual public lifecycle, notification and retained timer observations.</returns>
    private static (
        bool InitialMode,
        bool InitialUnset,
        bool Loaded,
        int InitialCalls,
        int ActiveCalls,
        bool ActiveOwner,
        bool StoppedBeforeNextTick,
        bool Unloaded,
        int AfterUnloadCalls,
        double Value) ObserveEffectiveDefaultLifecycle(bool metadataDefault)
    {
        using var scope = new PresentationScope();
        ProgressBar progress = metadataDefault ? new DefaultIndeterminateProgressBar() : new ProgressBar();
        progress.Value = ConfiguredValue;
        var initialMode = progress.IsIndeterminate;
        var initialUnset = ReferenceEquals(progress.ReadLocalValue(ProgressBar.IsIndeterminateProperty), DependencyProperty.UnsetValue);
        var calls = 0;
        var owner = true;
        progress.Invalidated += (_, _) =>
        {
            calls++;
            owner &= progress.Dispatcher.CheckAccess();
        };
        scope.Window.Content = progress;
        scope.Window.Show();
        scope.Advance(0);
        var loaded = progress.IsLoaded;
        calls = 0;
        scope.Advance(TickMilliseconds);
        var initialCalls = calls;
        if (!metadataDefault)
        {
            progress.IsIndeterminate = true;
        }

        var timer = (DispatcherTimer?)FeedbackTimerField.GetValue(progress) ??
            throw new InvalidOperationException("Actual loaded generic feedback did not create its real timer.");
        calls = 0;
        scope.Advance(TickMilliseconds);
        var activeCalls = calls;
        scope.Window.Content = null;
        scope.Advance(0);
        var stoppedBeforeNextTick = !timer.IsEnabled;
        var unloaded = !progress.IsLoaded;
        calls = 0;
        scope.Advance(TickMilliseconds);
        var afterUnloadCalls = calls;
        GC.KeepAlive(timer);
        return (initialMode, initialUnset, loaded, initialCalls, activeCalls, owner, stoppedBeforeNextTick, unloaded, afterUnloadCalls, progress.Value);
    }

    /// <summary>Captures genuine hidden/visible lifecycle, dispatcher ticks and retained drawing before asynchronous assertions.</summary>
    /// <param name="visibility">The actual ancestor visibility branch.</param>
    /// <returns>Actual owner-thread drawing, notification and lifetime observations.</returns>
    private static (
        (Rect Initial, Rect Moving, Rect ResumedStart, Rect Resumed) Drawing,
        (int Active, int FirstHidden, int Idle, int BeforeRender, int Resumed) Calls,
        bool Loaded,
        double Value) ObserveAncestorVisibility(Visibility visibility) => ObserveOnOwner(() => ObserveAncestorVisibilityOnOwner(visibility));

    /// <summary>Uses real owner time and direct retained drawing for the managed ancestor unit observation.</summary>
    /// <param name="visibility">The ancestor's actual public visibility.</param>
    /// <returns>The managed observations; native traversal is verified by the separate probe.</returns>
    private static (
        (Rect Initial, Rect Moving, Rect ResumedStart, Rect Resumed) Drawing,
        (int Active, int FirstHidden, int Idle, int BeforeRender, int Resumed) Calls,
        bool Loaded,
        double Value) ObserveAncestorVisibilityOnOwner(Visibility visibility)
    {
        const int idleIntervals = 3;
        using var scope = new PresentationScope();
        var ancestor = new StackPanel();
        var progress = CreateProgress(false);
        progress.Value = ConfiguredValue;
        progress.IsIndeterminate = true;
        _ = ancestor.Children.Add(progress);
        scope.Window.Content = ancestor;
        scope.Window.Show();
        scope.Advance(0);
        var calls = 0;
        progress.Invalidated += (_, _) => calls++;
        var initial = ReadIndicator(progress);
        scope.Advance(TickMilliseconds);
        var moving = ReadIndicator(progress);
        var activeCalls = calls;
        ancestor.Visibility = visibility;
        calls = 0;
        scope.Advance(TickMilliseconds);
        var firstHiddenCalls = calls;
        scope.Advance(TickMilliseconds * idleIntervals);
        var idleCalls = calls;
        var stayedLoaded = progress.IsLoaded;
        ancestor.Visibility = Visibility.Visible;
        calls = 0;
        scope.Advance(TickMilliseconds);
        var beforeRenderCalls = calls;
        scope.Window.UpdateLayout();
        var resumedStart = ReadIndicator(progress);
        calls = 0;
        scope.Advance(TickMilliseconds);
        var resumed = ReadIndicator(progress);
        var resumedCalls = calls;
        var actualValue = progress.Value;
        return ((initial, moving, resumedStart, resumed), (activeCalls, firstHiddenCalls, idleCalls, beforeRenderCalls, resumedCalls), stayedLoaded, actualValue);
    }

    /// <summary>Observes real intermediate ownership changes without fabricating inherited visibility events.</summary>
    /// <returns>Actual owner-thread ownership, timer notifications and retained drawing.</returns>
    private static (bool Ownership, bool Loaded, int HiddenCalls, int BeforeRenderCalls, int ResumedCalls, int FormerAncestorCalls, Rect Start, Rect Resumed) ObserveIntermediateReparent() =>
        ObserveOnOwner(ObserveIntermediateReparentOnOwner);

    /// <summary>Uses actual public ownership operations on a fresh dispatcher owner.</summary>
    /// <returns>Managed retained-drawing observations, separate from the native traversal gate.</returns>
    private static (bool Ownership, bool Loaded, int HiddenCalls, int BeforeRenderCalls, int ResumedCalls, int FormerAncestorCalls, Rect Start, Rect Resumed) ObserveIntermediateReparentOnOwner()
    {
        using var scope = new PresentationScope();
        var root = new StackPanel();
        var visibleParent = new StackPanel();
        var hiddenParent = new StackPanel { Visibility = Visibility.Hidden };
        var intermediate = new StackPanel();
        var progress = CreateProgress(false);
        progress.IsIndeterminate = true;
        _ = intermediate.Children.Add(progress);
        _ = visibleParent.Children.Add(intermediate);
        _ = root.Children.Add(visibleParent);
        _ = root.Children.Add(hiddenParent);
        scope.Window.Content = root;
        scope.Window.Show();
        scope.Advance(0);
        _ = ReadIndicator(progress);
        var calls = 0;
        progress.Invalidated += (_, _) => calls++;
        visibleParent.Children.Remove(intermediate);
        var removedFromVisible = !visibleParent.Children.Contains(intermediate);
        _ = hiddenParent.Children.Add(intermediate);
        scope.Advance(0);
        calls = 0;
        scope.Advance(TickMilliseconds);
        var hiddenCalls = calls;
        hiddenParent.Children.Remove(intermediate);
        var removedFromHidden = !hiddenParent.Children.Contains(intermediate);
        _ = visibleParent.Children.Add(intermediate);
        scope.Advance(0);
        calls = 0;
        scope.Advance(TickMilliseconds);
        var beforeRenderCalls = calls;
        scope.Window.UpdateLayout();
        var start = ReadIndicator(progress);
        calls = 0;
        scope.Advance(TickMilliseconds);
        var resumed = ReadIndicator(progress);
        var resumedCalls = calls;
        hiddenParent.Visibility = Visibility.Visible;
        hiddenParent.Visibility = Visibility.Hidden;
        calls = 0;
        scope.Advance(TickMilliseconds);
        var formerAncestorCalls = calls;
        var currentParent = ReferenceEquals(intermediate.VisualParent, visibleParent);
        var loaded = progress.IsLoaded;
        return (removedFromVisible && removedFromHidden && currentParent, loaded, hiddenCalls, beforeRenderCalls, resumedCalls, formerAncestorCalls, start, resumed);
    }

    /// <summary>Creates, presents and unloads a real control before any explicit collection observation.</summary>
    /// <param name="scope">The real owner dispatcher and borrowed-host Window.</param>
    /// <returns>The weak control reference and actual retained timer.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference<ProgressBar> Reference, DispatcherTimer Timer) PresentAndDetach(PresentationScope scope)
    {
        var progress = CreateProgress(false);
        progress.IsIndeterminate = true;
        scope.Window.Content = progress;
        scope.Window.Show();
        scope.Advance(0);
        var timer = (DispatcherTimer?)FeedbackTimerField.GetValue(progress) ??
            throw new InvalidOperationException("Actual Window loading did not create a feedback timer.");
        scope.Window.Content = null;
        scope.Advance(0);
        return (new(progress), timer);
    }

    /// <summary>Reads actual retained indicator geometry without injecting a private animation phase.</summary>
    /// <param name="progress">The real progress control.</param>
    /// <returns>The drawn indicator bounds.</returns>
    private static Rect ReadIndicator(ProgressBar progress)
    {
        using var drawing = new DrawingRecorder();
        progress.RenderDrawing(drawing);
        if (drawing.Commands.Count != ChromeCommands || drawing.Commands[1] is not RectangleDrawCommand indicator)
        {
            throw new InvalidOperationException("The actual default progress indicator was not drawn.");
        }

        return indicator.Rect;
    }

    /// <summary>Creates actual arranged default progress chrome.</summary>
    /// <param name="vertical">Whether the track is vertical.</param>
    /// <returns>The actual progress control.</returns>
    private static ProgressBar CreateProgress(bool vertical)
    {
        var progress = new ProgressBar
        {
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            Width = vertical ? CrossExtent : Extent,
            Height = vertical ? Extent : CrossExtent,
        };
        progress.Arrange(vertical ? new(0, 0, CrossExtent, Extent) : new(0, 0, Extent, CrossExtent));
        return progress;
    }

    /// <summary>Observes actual Window lifecycle with real elapsed owner time and a borrowed managed host.</summary>
    /// <typeparam name="T">The captured observation type.</typeparam>
    /// <param name="observe">The actual synchronous owner operations.</param>
    /// <returns>The immutable observation captured before cleanup and asynchronous assertions.</returns>
    private static T ObservePresented<T>(Func<PresentationScope, ProgressBar, T> observe) => ObserveOnOwner(() => ObservePresentedOnOwner(observe));

    /// <summary>Captures the synchronous Window scenario before its actual dispatcher is shut down.</summary>
    /// <typeparam name="T">The immutable scenario observation.</typeparam>
    /// <param name="observe">The synchronous owner operations.</param>
    /// <returns>The actual observation.</returns>
    private static T ObservePresentedOnOwner<T>(Func<PresentationScope, ProgressBar, T> observe)
    {
        using var scope = new PresentationScope();
        var progress = CreateProgress(false);
        progress.Value = ConfiguredValue;
        progress.IsIndeterminate = true;
        scope.Window.Content = progress;
        scope.Window.Show();
        scope.Advance(0);
        return observe(scope, progress);
    }

    /// <summary>Gets a real fresh owner dispatcher without replacing private thread-local or application state.</summary>
    /// <typeparam name="T">The immutable observation returned after cleanup.</typeparam>
    /// <param name="observe">The real public-owner scenario.</param>
    /// <returns>The observed result after the actual thread joins.</returns>
    private static T ObserveOnOwner<T>(Func<T> observe)
    {
        T result = default!;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                result = observe();
            }
            catch (Exception exception)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(OwnerJoinSeconds)))
        {
            throw new TimeoutException("Actual progress scenario owner did not finish.");
        }

        failure?.Throw();
        return result;
    }

    /// <summary>Implements a legitimate public mode-read failure based on actual committed unload state.</summary>
    private sealed class FaultingUnloadedModeProgressBar : ProgressBar
    {
        /// <summary>Gets or sets only whether the derived public getter's genuine unload fault is enabled.</summary>
        public bool FailUnloadedModeReads { get; set; }

        /// <summary>Gets actual calls that attempted the failing unloaded mode read.</summary>
        public int GetterFailures { get; private set; }

        /// <summary>Gets the actual public getter failure identity.</summary>
        public Exception GetterFailure { get; } = new InvalidOperationException("Actual derived mode getter rejects unloaded reads.");

        /// <summary>Preserves normal owner reads except the deliberately selected real unloaded-mode access.</summary>
        /// <param name="dp">The genuine property being read.</param>
        /// <returns>The actual base value when the selected failure does not apply.</returns>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            VerifyAccess();
            if (FailUnloadedModeReads && ReferenceEquals(dp, IsIndeterminateProperty) && !IsLoaded)
            {
                GetterFailures++;
                throw GetterFailure;
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Owns genuine unshown ProgressBar peers and a parent before their public presentation.</summary>
    private sealed class FeedbackPair
    {
        /// <summary>Initializes a new instance of the <see cref="FeedbackPair"/> class.</summary>
        public FeedbackPair()
        {
            First = CreateProgress(false);
            Second = CreateProgress(false);
            _ = Parent.Children.Add(First);
            _ = Parent.Children.Add(Second);
        }

        /// <summary>Gets the actual first control.</summary>
        public ProgressBar First { get; }

        /// <summary>Gets the actual independent control peer.</summary>
        public ProgressBar Second { get; }

        /// <summary>Gets the actual parent-first lifetime owner.</summary>
        public StackPanel Parent { get; } = new();

        /// <summary>Reads actual private timer existence/enabled state without assigning private state or phases.</summary>
        /// <param name="enabled">The expected real enabled state of both existing timers.</param>
        /// <returns>Whether both actual timers exist and have the requested state.</returns>
        public bool AreTimers(bool enabled)
        {
            var first = FeedbackTimerField.GetValue(First) as DispatcherTimer;
            var second = FeedbackTimerField.GetValue(Second) as DispatcherTimer;
            return first is not null && second is not null && first.IsEnabled == enabled && second.IsEnabled == enabled;
        }

        /// <summary>Reads both real public committed lifetime states.</summary>
        /// <param name="loaded">The expected actually committed state.</param>
        /// <returns>Whether both actual controls expose the committed state.</returns>
        public bool AreLoaded(bool loaded) => First.IsLoaded == loaded && Second.IsLoaded == loaded;
    }

    /// <summary>Retains immutable-after-owner-return observations of actual events, state and failure identities.</summary>
    private sealed class LifetimeObservation
    {
        /// <summary>Gets the exact first expected actual public callback failure.</summary>
        public Exception ExpectedFailure { get; } = new InvalidOperationException("Actual preceding public lifetime callback failed.");

        /// <summary>Gets the genuine later child failure used to verify first-error preservation.</summary>
        public Exception SecondaryFailure { get; } = new InvalidOperationException("Actual later public lifetime callback failed.");

        /// <summary>Gets or sets the actual public owner operation failure.</summary>
        public Exception? Failure { get; set; }

        /// <summary>Gets or sets actual parent callback count.</summary>
        public int ParentCalls { get; set; }

        /// <summary>Gets or sets actual first-control callback count.</summary>
        public int FirstCalls { get; set; }

        /// <summary>Gets or sets actual peer callback count.</summary>
        public int PeerCalls { get; set; }

        /// <summary>Gets or sets actual first-control invalidation count.</summary>
        public int FirstNotifications { get; set; }

        /// <summary>Gets or sets actual peer invalidation count.</summary>
        public int SecondNotifications { get; set; }

        /// <summary>Gets or sets actual timer states observed before the first parent callback.</summary>
        public bool ParentWorkReady { get; set; }

        /// <summary>Gets or sets actual timer states observed inside the preceding first-control callback.</summary>
        public bool FirstWorkReady { get; set; }

        /// <summary>Gets or sets actual public state commitment observed before parent callback work.</summary>
        public bool ParentStatesCommitted { get; set; }

        /// <summary>Gets or sets actual public state commitment observed inside the first-control callback.</summary>
        public bool FirstStatesCommitted { get; set; }

        /// <summary>Gets or sets actual owner checks for every observed event.</summary>
        public bool AllOnOwner { get; set; } = true;

        /// <summary>Gets or sets actual stopped state observed before any subsequent delivered tick.</summary>
        public bool StoppedBeforeNextTick { get; set; }

        /// <summary>Gets or sets both actual public unloaded states after mandatory cleanup.</summary>
        public bool ActuallyUnloaded { get; set; }

        /// <summary>Gets or sets whether actual observed control callbacks stayed idle after unload.</summary>
        public bool NoAfterUnloadWork { get; set; }
    }

    /// <summary>Supplies an actual inherited dependency-property metadata default without setting a local mode value.</summary>
    private sealed class DefaultIndeterminateProgressBar : ProgressBar
    {
        /// <summary>Initializes static members of the <see cref="DefaultIndeterminateProgressBar"/> class.</summary>
        static DefaultIndeterminateProgressBar() => IsIndeterminateProperty.OverrideMetadata(typeof(DefaultIndeterminateProgressBar), new FrameworkPropertyMetadata(true));
    }

    /// <summary>Owns real isolated dispatcher/Window cleanup while borrowing the host from this scope.</summary>
    private sealed class PresentationScope : IDisposable
    {
        /// <summary>Preserves the process-global presentation factory.</summary>
        private readonly IPresentationHostFactory? _previousFactory = PresentationRuntime.HostFactory;

        /// <summary>Initializes a new instance of the <see cref="PresentationScope"/> class.</summary>
        public PresentationScope()
        {
            Dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;

            // This fixture must run in its own fresh process. The public preflight rejects a
            // preexisting application instead of detaching or impersonating its singleton.
            _ = PresentationRuntime.BeginApplicationConstruction();
            PresentationRuntime.HostFactory = new BorrowedHostFactory(Host);
            Window = new();
        }

        /// <summary>Gets the actual borrowed managed test host.</summary>
        public RetainedHost Host { get; } = new();

        /// <summary>Gets the real Window owning the control's presentation lifetime.</summary>
        public Window Window { get; }

        /// <summary>Gets the actual owner dispatcher.</summary>
        public Dispatcher Dispatcher { get; }

        /// <summary>Delivers actual due owner operations after real monotonic time can pass.</summary>
        /// <param name="milliseconds">The minimum real sleep before the owner pump.</param>
        public void Advance(int milliseconds)
        {
            if (milliseconds > 0)
            {
                Thread.Sleep(milliseconds);
            }

            Dispatcher.Pump();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                Window.Close();
            }
            finally
            {
                try
                {
                    Dispatcher.InvokeShutdown();
                }
                finally
                {
                    Host.Dispose();
                    PresentationRuntime.HostFactory = _previousFactory;
                }
            }
        }
    }

    /// <summary>Borrows the caller-owned host through the existing real Window seam.</summary>
    /// <param name="host">The caller-owned retained host.</param>
    private sealed class BorrowedHostFactory(RetainedHost host) : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Records real host ownership without claiming native platform execution.</summary>
    private sealed class RetainedHost : IWindowHost
    {
        /// <summary>Stores whether the caller or Window already retired this host.</summary>
        private bool _disposed;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <summary>Gets the actual one-time disposal count.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
            // This borrowed managed host has no operating-system event source.
        }

        /// <inheritdoc/>
        public void Invalidate() => Pump();

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Disposals++;
            IsOpen = false;
        }
    }

    /// <summary>Transfers the actual foreign-owner exception after the bounded thread join.</summary>
    private sealed class ForeignObservation
    {
        /// <summary>Gets or sets the original owner access failure.</summary>
        public Exception? Failure { get; set; }
    }
}
