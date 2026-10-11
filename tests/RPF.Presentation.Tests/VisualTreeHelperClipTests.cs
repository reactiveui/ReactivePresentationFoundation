// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Checks the visual tree's query for a visual's retained clipping geometry.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperClipTests
{
    /// <summary>The local rectangle used for clipping.</summary>
    private static readonly Rect ClipBounds = new(4, 6, 20, 30);

    /// <summary>Checks the null reference contract and an unclipped visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullReferenceAndUnclippedVisual()
    {
        var visual = new ClippedVisual();
        var initial = VisualTreeHelper.GetClip(visual);
        var protectedClip = visual.Clip;
        var error = await Assert.That(static () => VisualTreeHelper.GetClip(reference: null!))
            .Throws<ArgumentNullException>();

        await Assert.That(error?.ParamName).IsEqualTo("reference");
        await Assert.That(initial).IsNull();
        await Assert.That(protectedClip).IsNull();
    }

    /// <summary>Checks that the protected clip retains and exposes the assigned mutable geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedVisualRetainsMutableClipAndClearsIt()
    {
        var visual = new ClippedVisual();
        var clip = new RectangleGeometry();
        visual.Clip = clip;
        var fromProtectedGetter = visual.Clip;
        var fromHelper = VisualTreeHelper.GetClip(visual);
        var initiallyEmpty = fromHelper!.Bounds.IsEmpty;
        clip.Rect = ClipBounds;
        var mutatedBounds = fromHelper.Bounds;
        visual.Clip = null;
        var cleared = VisualTreeHelper.GetClip(visual);

        await Assert.That(ReferenceEquals(fromProtectedGetter, clip)).IsTrue();
        await Assert.That(ReferenceEquals(fromHelper, clip)).IsTrue();
        await Assert.That(initiallyEmpty).IsTrue();
        await Assert.That(mutatedBounds).IsEqualTo(ClipBounds);
        await Assert.That(cleared).IsNull();
    }

    /// <summary>Checks that container and viewport clips keep their own geometry identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainerAndViewportReturnTheirOwnClips()
    {
        var containerClip = new RectangleGeometry(ClipBounds);
        var viewportClip = new EllipseGeometry(ClipBounds);
        var container = new ContainerVisual { Clip = containerClip };
        var viewport = new Viewport3DVisual();
        _ = container.Children.Add(viewport);
        var unclippedViewport = VisualTreeHelper.GetClip(viewport);
        viewport.Clip = viewportClip;
        var retainedContainerClip = VisualTreeHelper.GetClip(container);
        var retainedViewportClip = VisualTreeHelper.GetClip(viewport);

        await Assert.That(unclippedViewport).IsNull();
        await Assert.That(ReferenceEquals(retainedContainerClip, containerClip)).IsTrue();
        await Assert.That(ReferenceEquals(retainedViewportClip, viewportClip)).IsTrue();
    }

    /// <summary>Checks that both clip getters verify the owning thread even for a frozen resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClipGettersRequireTheVisualsOwningThread()
    {
        var clip = new RectangleGeometry(ClipBounds);
        clip.Freeze();
        var visual = new ClippedVisual { Clip = clip };
        var helperError = InvokeOnWorker(() => _ = VisualTreeHelper.GetClip(visual));
        var getterError = InvokeOnWorker(() => _ = visual.Clip);
        var setterError = InvokeOnWorker(() => visual.Clip = null);

        await Assert.That(helperError).IsTypeOf<InvalidOperationException>();
        await Assert.That(getterError).IsTypeOf<InvalidOperationException>();
        await Assert.That(setterError).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Checks that freezing a clip makes it assignable to a visual owned by a different thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyFrozenClipsCanBeAssignedAcrossThreads()
    {
        var foreignClip = new RectangleGeometry();
        var mutableError = InvokeOnWorker(() => _ = new ClippedVisual { Clip = foreignClip });
        foreignClip.Freeze();
        Geometry? retained = null;
        var frozenError = InvokeOnWorker(() =>
        {
            var foreignVisual = new ClippedVisual { Clip = foreignClip };
            retained = VisualTreeHelper.GetClip(foreignVisual);
        });

        await Assert.That(mutableError).IsTypeOf<ArgumentException>();
        await Assert.That(frozenError).IsNull();
        await Assert.That(ReferenceEquals(retained, foreignClip)).IsTrue();
    }

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(VisualTreeHelper).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Verifies that layout publishes the intersection of layout and explicit clips.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutPublishesTheIntersectionWithTheExplicitClip()
    {
        const double Width = 10;
        const double Height = 20;
        var explicitClip = new RectangleGeometry(ClipBounds);
        var element = new Border { Clip = explicitClip, ClipToBounds = true };
        var beforeArrange = VisualTreeHelper.GetClip(element);
        Size size = new(Width, Height);
        element.Measure(size);
        element.Arrange(new(default(Point), size));
        var afterArrange = VisualTreeHelper.GetClip(element);
        var intersection = afterArrange!.Bounds;
        var expected = Rect.Intersect(ClipBounds, new(default(Point), size));

        await Assert.That(beforeArrange).IsNull();
        await Assert.That(ReferenceEquals(afterArrange, explicitClip)).IsFalse();
        await Assert.That(intersection).IsEqualTo(expected);
    }

    /// <summary>Runs an operation on a distinct thread and captures any failure.</summary>
    /// <param name="operation">The operation to invoke.</param>
    /// <returns>The exception raised by the operation, if any.</returns>
    private static Exception? InvokeOnWorker(Action operation)
    {
        Exception? failure = null;
        Thread worker = new(() =>
        {
            try
            {
                operation();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        worker.Start();
        worker.Join();
        return failure;
    }

    /// <summary>Exposes the visual's protected clip accessors.</summary>
    private sealed class ClippedVisual : Visual
    {
        /// <summary>Gets or sets the retained local clip.</summary>
        public Geometry? Clip
        {
            get => VisualClip;
            set => VisualClip = value;
        }
    }
}
