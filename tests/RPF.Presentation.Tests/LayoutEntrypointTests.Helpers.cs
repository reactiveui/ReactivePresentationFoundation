// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides isolated resource and physical-thread layout probes.</summary>
public sealed partial class LayoutEntrypointTests
{
    /// <summary>The number of callbacks after one repeated pass.</summary>
    private const int TwoCalls = 2;

    /// <summary>The number of resource calls including two cached requests.</summary>
    private const int ThreeCalls = 3;

    /// <summary>The maximum wait for a dedicated background probe thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The measurement resource step.</summary>
    private const string ResourceStep = "resource";

    /// <summary>The initialized notification step.</summary>
    private const string InitializedStep = "initialized";

    /// <summary>The content measurement step.</summary>
    private const string MeasureStep = "measure";

    /// <summary>The content arrangement step.</summary>
    private const string ArrangeStep = "arrange";

    /// <summary>The unrelated resource key used to advance the shared resource generation.</summary>
    private const string VersionKey = "layout-entry-resource-version";

    /// <summary>The common available layout space.</summary>
    private static readonly Size Available = new(100, 80);

    /// <summary>The common desired content size.</summary>
    private static readonly Size Desired = new(11, 13);

    /// <summary>The common allocated layout rectangle.</summary>
    private static readonly Rect FinalRect = new(2, 3, Available.Width, Available.Height);

    /// <summary>Creates an unmeasured element with an observable implicit-style resource.</summary>
    /// <returns>The element, its owning resource dictionary and actual callback history.</returns>
    private static (ProbeElement Element, HookResources Resources, List<string> Log) CreateProbe()
    {
        var log = new List<string>();
        var element = new ProbeElement(log);
        var resources = new HookResources(log) { [typeof(ProbeElement)] = new Style(typeof(ProbeElement)) };
        element.Resources.MergedDictionaries.Add(resources);
        element.Initialized += (_, _) => log.Add(InitializedStep);
        return (element, resources, log);
    }

    /// <summary>Completes one ordinary canonical layout pass.</summary>
    /// <param name="element">The element whose content override is observed.</param>
    private static void Layout(FrameworkElement element)
    {
        element.Measure(availableSize: Available);
        element.Arrange(finalRect: FinalRect);
    }

    /// <summary>Advances the global resource generation without changing the element's own resource.</summary>
    private static void AdvanceResourceVersion()
    {
        var unrelated = new ResourceDictionary { [VersionKey] = 1 };
        GC.KeepAlive(unrelated);
    }

    /// <summary>Advances the global generation while owner-only resource subscriptions skip refresh.</summary>
    private static void AdvanceResourceVersionOnForeignThread()
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = CaptureFailure(AdvanceResourceVersion)) { IsBackground = true };
        thread.Start();
        Join(thread);
        if (failure is null)
        {
            return;
        }

        throw new InvalidOperationException("Unrelated resource generation advance failed.", failure);
    }

    /// <summary>Attempts both public entries on an actual distinct physical thread.</summary>
    /// <param name="element">The owner-thread element.</param>
    /// <returns>Access, thread and rejection observations after a bounded join.</returns>
    private static (bool Access, int Thread, Exception? Measure, Exception? Arrange) RejectForeignLayout(FrameworkElement element)
    {
        var access = true;
        var threadId = 0;
        Exception? measure = null;
        Exception? arrange = null;
        var thread = new Thread(() =>
        {
            access = element.CheckAccess();
            threadId = Environment.CurrentManagedThreadId;
            measure = CaptureFailure(() => element.Measure(Available));
            arrange = CaptureFailure(() => element.Arrange(FinalRect));
        }) { IsBackground = true };
        thread.Start();
        Join(thread);
        return (access, threadId, measure, arrange);
    }

    /// <summary>Retains the first actual callback exception without changing its identity.</summary>
    /// <param name="action">The callback-bearing operation.</param>
    /// <returns>The original exception, or null on success.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Bounds all background fixture threads so a regression cannot hold the runner open.</summary>
    /// <param name="thread">The started background thread.</param>
    private static void Join(Thread thread)
    {
        if (thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("Layout probe thread did not complete.");
    }

    /// <summary>Records genuine FrameworkElement content overrides.</summary>
    /// <param name="log">The actual callback history.</param>
    private sealed class ProbeElement(List<string> log) : FrameworkElement
    {
        /// <summary>Gets the actual measurement count.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the actual arrangement count.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Gets or sets a one-shot callback during the next content measurement.</summary>
        public Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            MeasureCount++;
            log.Add(MeasureStep);
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return Desired;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangeCount++;
            log.Add(ArrangeStep);
            return finalSize;
        }
    }

    /// <summary>Records real resource materialization and controls cache permission independently.</summary>
    /// <param name="log">The actual callback history.</param>
    private sealed class HookResources(List<string> log) : ResourceDictionary
    {
        /// <summary>Gets the actual materialization count.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets or sets whether resource results may be retained.</summary>
        public bool Cache { get; set; } = true;

        /// <summary>Gets or sets the next one-shot materialization callback.</summary>
        public Action? Callback { get; set; }

        /// <summary>Gets each actual materializing physical thread.</summary>
        public List<int> Threads { get; } = [];

        /// <inheritdoc/>
#nullable disable annotations
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
#nullable restore annotations
        {
            Calls++;
            Threads.Add(Environment.CurrentManagedThreadId);
            log.Add(ResourceStep);
            canCache = Cache;
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
        }
    }
}
