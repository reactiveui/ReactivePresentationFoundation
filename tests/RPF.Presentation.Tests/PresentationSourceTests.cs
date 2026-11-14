// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies presentation source registration, root lookup and window presentation.</summary>
[NotInParallel]
public sealed class PresentationSourceTests
{
    /// <summary>Checks that a visual is presented by the source that owns its root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualTreeIsPresentedByItsRootSource()
    {
        var root = new Border();
        var child = new Border();
        root.Child = child;
        var source = new TestPresentationSource();
        source.Register();
        source.RootVisual = root;
        await Assert.That(PresentationSource.FromVisual(child)).IsSameReferenceAs(source);
        await Assert.That(PresentationSource.FromVisual(root)).IsSameReferenceAs(source);
        await Assert.That(PresentationSource.FromDependencyObject(child)).IsSameReferenceAs(source);
        await Assert.That(IsCurrent(source)).IsTrue();
        source.Unregister();
        await Assert.That(PresentationSource.FromVisual(child)).IsNull();
        await Assert.That(source.IsDisposed).IsTrue();
        await Assert.That(IsCurrent(source)).IsFalse();
    }

    /// <summary>A visual with no presenting source and a non-visual dependency object both report no source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnpresentedObjectsReportNoSource()
    {
        await Assert.That(PresentationSource.FromVisual(new Border())).IsNull();
        await Assert.That(PresentationSource.FromDependencyObject(new())).IsNull();
    }

    /// <summary>Sources on independent dispatcher threads can be registered and enumerated concurrently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentSourceRegistrationAndLookupIsSafe()
    {
        const int workerCount = 8;
        const int iterations = 500;
        var workers = new Task<bool>[workerCount];
        for (var worker = 0; worker < workers.Length; worker++)
        {
            workers[worker] = Task.Run(static () =>
            {
                for (var iteration = 0; iteration < iterations; iteration++)
                {
                    var source = new TestPresentationSource();
                    var root = new Border();
                    source.RootVisual = root;
                    source.Register();
                    try
                    {
                        if (!ReferenceEquals(PresentationSource.FromVisual(root), source) || !IsCurrent(source))
                        {
                            return false;
                        }
                    }
                    finally
                    {
                        source.Unregister();
                    }
                }

                return true;
            });
        }

        var results = await Task.WhenAll(workers);
        await Assert.That(Array.TrueForAll(results, static result => result)).IsTrue();
    }

    /// <summary>Null visuals and handlers are rejected by the public helpers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullArgumentsAreRejected()
    {
        await Assert.That(static () => PresentationSource.FromVisual(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => PresentationSource.FromDependencyObject(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => PresentationSource.AddSourceChangedHandler(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => PresentationSource.RemoveSourceChangedHandler(new Border(), null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Source change data exposes the sources and elements it describes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceChangedArgsExposeTransition()
    {
        var oldSource = new TestPresentationSource();
        var newSource = new TestPresentationSource();
        var element = new Border();
        var oldParent = new Border();
        var args = new SourceChangedEventArgs(oldSource, newSource, element, oldParent);
        await Assert.That(args.OldSource).IsSameReferenceAs(oldSource);
        await Assert.That(args.NewSource).IsSameReferenceAs(newSource);
        await Assert.That(args.Element).IsSameReferenceAs(element);
        await Assert.That(args.OldParent).IsSameReferenceAs(oldParent);
        var simple = new SourceChangedEventArgs(oldSource, newSource);
        await Assert.That(simple.Element).IsNull();
        await Assert.That(simple.OldParent).IsNull();
    }

    /// <summary>A shown window is presented by its own source, which is retired when it closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShownWindowIsPresentedUntilClosed()
    {
        var previous = PresentationRuntime.HostFactory;
        try
        {
            PresentationRuntime.HostFactory = new FakeHostFactory();
            var window = new Window();
            window.Show();
            var source = PresentationSource.FromVisual(window);
            await Assert.That(source).IsNotNull();
            await Assert.That(source!.RootVisual).IsSameReferenceAs(window);
            await Assert.That(source.CompositionTarget).IsNotNull();
            await Assert.That(source.CompositionTarget!.RootVisual).IsSameReferenceAs(window);
            window.Close();
            await Assert.That(PresentationSource.FromVisual(window)).IsNull();
            await Assert.That(source.IsDisposed).IsTrue();
        }
        finally
        {
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Reports whether a source is in the live source list.</summary>
    /// <param name="source">The source to find.</param>
    /// <returns>Whether the source is live.</returns>
    private static bool IsCurrent(PresentationSource source)
    {
        foreach (var candidate in PresentationSource.CurrentSources)
        {
            if (ReferenceEquals(candidate, source))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Exposes the protected source lifecycle to the tests.</summary>
    private sealed class TestPresentationSource : PresentationSource
    {
        /// <summary>Registers this source with the presentation source list.</summary>
        public void Register() => AddSource();

        /// <summary>Unregisters this source.</summary>
        public void Unregister() => RemoveSource();

        /// <inheritdoc/>
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }

    /// <summary>Provides a native host that does nothing, so windows can show without a platform.</summary>
    private sealed class FakeHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new FakeHost();
    }

    /// <summary>Tracks whether the fake window host is open.</summary>
    private sealed class FakeHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; } = true;

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show()
        {
        }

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
}
