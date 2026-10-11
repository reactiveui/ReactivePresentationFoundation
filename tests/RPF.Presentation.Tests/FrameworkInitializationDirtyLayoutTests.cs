// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks immediate child initialization and the existing raw-helper layout invalidation contract.</summary>
[NotInParallel]
public sealed class FrameworkInitializationDirtyLayoutTests
{
    /// <summary>The actual requested layout extent.</summary>
    private const double Extent = 17;

    /// <summary>The bounded owner-thread deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>Initializes a newly attached child before custom-owner layout, which never measures that child.</summary>
    /// <param name="visibility">The actual ordinary or collapsed layout branch.</param>
    /// <returns>The independent owner-captured assertions.</returns>
    [Test]
    [Arguments(Visibility.Collapsed)]
    [Arguments(Visibility.Visible)]
    public async Task RawAttachmentInitializesChildBeforeDirtyCustomOwnerLayout(Visibility visibility)
    {
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(visibility));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.InitiallyValid && result.DirtyAfterAttachment && result.ChildInitializedBeforeLayout).IsTrue();
        await Assert.That(result.ChildInitialized && result.CallbackSawOwner && result.ValidAfterLayout).IsTrue();
        await Assert.That(result.ParentCallbacks).IsEqualTo(1);
        await Assert.That(result.ChildCallbacks).IsEqualTo(1);
    }

    /// <summary>Uses actual protected attachment, explicit root completion and public layout paths.</summary>
    /// <param name="visibility">The actual layout branch.</param>
    /// <returns>Immutable observations captured on the owning thread.</returns>
    private static Observation Observe(Visibility visibility)
    {
        var owner = new CustomOwner { Visibility = visibility };
        var parentCallbacks = 0;
        owner.Initialized += (_, _) => parentCallbacks++;
        owner.BeginInit();
        owner.EndInit();
        owner.Measure(new(Extent, Extent));
        var initiallyValid = owner.IsInitialized && owner.IsMeasureValid == (visibility != Visibility.Collapsed);
        var child = new FrameworkElement();
        var childCallbacks = 0;
        var sawOwner = false;
        child.Initialized += (_, _) =>
        {
            childCallbacks++;
            sawOwner = owner.IsInitialized && ReferenceEquals(child.VisualParent, owner) && owner.VisualChildren.Count == 1 && child.IsInitialized;
        };
        owner.Attach(child);
        var dirty = !owner.IsMeasureValid;
        var initializedBeforeLayout = child.IsInitialized;
        owner.Measure(new(Extent, Extent));
        owner.Measure(new(Extent, Extent));
        owner.Arrange(new(0, 0, Extent, Extent));
        return new(initiallyValid, dirty, initializedBeforeLayout, child.IsInitialized, sawOwner, owner.IsMeasureValid == (visibility != Visibility.Collapsed), parentCallbacks, childCallbacks);
    }

    /// <summary>A genuine custom element that deliberately leaves child measurement to its own independent contract.</summary>
    private sealed class CustomOwner : FrameworkElement
    {
        /// <summary>Attaches through the existing protected framework operation without manufacturing initialization.</summary>
        /// <param name="child">The actual new retained child.</param>
        internal void Attach(FrameworkElement child) => AddChildVisual(child);

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize) => new(Extent, Extent);
    }

    /// <summary>Stores only immutable owner-thread observations.</summary>
    /// <param name="InitiallyValid">Whether the initialized owner began with the native validity for its visibility.</param>
    /// <param name="DirtyAfterAttachment">Whether actual attachment invalidated measurement.</param>
    /// <param name="ChildInitializedBeforeLayout">Whether the child completed during actual raw attachment.</param>
    /// <param name="ChildInitialized">Whether the new child completed at real dirty layout.</param>
    /// <param name="CallbackSawOwner">Whether the callback observed genuine committed ownership.</param>
    /// <param name="ValidAfterLayout">Whether actual measurement retained the native validity for its visibility.</param>
    /// <param name="ParentCallbacks">The original owner's one-time callback count.</param>
    /// <param name="ChildCallbacks">The new child's one-time callback count.</param>
    private sealed record Observation(
        bool InitiallyValid,
        bool DirtyAfterAttachment,
        bool ChildInitializedBeforeLayout,
        bool ChildInitialized,
        bool CallbackSawOwner,
        bool ValidAfterLayout,
        int ParentCallbacks,
        int ChildCallbacks);
}
