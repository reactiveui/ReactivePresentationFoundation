// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises resource traversal and cache participation at inheritance boundaries.</summary>
[NotInParallel]
public sealed class InheritanceBoundaryResourceTests
{
    /// <summary>A key unique to these resource scopes.</summary>
    private const string ResourceKey = "inheritance-boundary-resource";

    /// <summary>The value supplied by the boundary scope.</summary>
    private const string BoundaryValue = "boundary";

    /// <summary>The value supplied by the starting element.</summary>
    private const string ChildValue = "child";

    /// <summary>The value supplied by the starting content element.</summary>
    private const string ContentValue = "content";

    /// <summary>The original outer dictionary width.</summary>
    private const double OuterWidth = 10D;

    /// <summary>The original boundary dictionary width.</summary>
    private const double BoundaryWidth = 20D;

    /// <summary>The starting owner's width.</summary>
    private const double ChildWidth = 30D;

    /// <summary>The replacement width beyond the boundary.</summary>
    private const double ChangedOuterWidth = 40D;

    /// <summary>The replacement width within the boundary.</summary>
    private const double ChangedBoundaryWidth = 50D;

    /// <summary>The application fallback value.</summary>
    private const string ApplicationValue = "application";

    /// <summary>The bounded application-owner operation deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The fixed page crosses its PageContent boundary directly to application resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FixedPageUsesApplicationResourcesBeyondPageContentBoundary()
    {
        var result = await OnApplicationOwner(static () =>
        {
            var owner = new Grid();
            owner.Resources[ResourceKey] = ChildValue;
            var boundary = new PageContent();
            boundary.Resources[ResourceKey] = BoundaryValue;
            var page = new FixedPage();
            boundary.Child = page;
            _ = owner.Children.Add(boundary);
            return (Page: page.FindResource(ResourceKey), Boundary: boundary.FindResource(ResourceKey));
        });
        await Assert.That(result.Page).IsEqualTo(ApplicationValue);
        await Assert.That(result.Boundary).IsEqualTo(BoundaryValue);
    }

    /// <summary>Only application-directed boundaries admit application fallback after stopping the tree walk.</summary>
    /// <param name="behavior">The terminating boundary.</param>
    /// <param name="includeApplication">Whether the application resource participates.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InheritanceBehavior.SkipToAppNow, true)]
    [Arguments(InheritanceBehavior.SkipToAppNext, true)]
    [Arguments(InheritanceBehavior.SkipToThemeNow, false)]
    [Arguments(InheritanceBehavior.SkipToThemeNext, false)]
    [Arguments(InheritanceBehavior.SkipAllNow, false)]
    [Arguments(InheritanceBehavior.SkipAllNext, false)]
    public async Task ApplicationFallbackRespectsBoundary(InheritanceBehavior behavior, bool includeApplication)
    {
        var result = await OnApplicationOwner(() =>
        {
            var boundary = new BoundaryGrid(behavior);
            var child = new FrameworkElement();
            _ = boundary.Children.Add(child);
            return child.TryFindResource(ResourceKey);
        });
        await Assert.That(result).IsEqualTo(includeApplication ? ApplicationValue : null);
    }

    /// <summary>Ancestor Now boundaries exclude themselves while Next boundaries contribute their own resources.</summary>
    /// <param name="behavior">The ancestor boundary.</param>
    /// <param name="includeBoundary">Whether its dictionary participates.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InheritanceBehavior.SkipToAppNow, false)]
    [Arguments(InheritanceBehavior.SkipToAppNext, true)]
    [Arguments(InheritanceBehavior.SkipToThemeNow, false)]
    [Arguments(InheritanceBehavior.SkipToThemeNext, true)]
    [Arguments(InheritanceBehavior.SkipAllNow, false)]
    [Arguments(InheritanceBehavior.SkipAllNext, true)]
    public async Task ElementAncestorBoundaryControlsScopeAdmission(InheritanceBehavior behavior, bool includeBoundary)
    {
        var boundary = new BoundaryGrid(behavior);
        boundary.Resources[ResourceKey] = BoundaryValue;
        var child = new FrameworkElement();
        _ = boundary.Children.Add(child);
        await Assert.That(child.TryFindResource(ResourceKey)).IsEqualTo(includeBoundary ? BoundaryValue : null);
        await Assert.That(boundary.FindResource(ResourceKey)).IsEqualTo(BoundaryValue);
        child.Resources[ResourceKey] = ChildValue;
        await Assert.That(child.FindResource(ResourceKey)).IsEqualTo(ChildValue);
    }

    /// <summary>Content resources follow the same ancestor boundary semantics.</summary>
    /// <param name="behavior">The framework element boundary above the content.</param>
    /// <param name="includeBoundary">Whether its resources participate.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InheritanceBehavior.SkipToAppNow, false)]
    [Arguments(InheritanceBehavior.SkipToAppNext, true)]
    [Arguments(InheritanceBehavior.SkipToThemeNow, false)]
    [Arguments(InheritanceBehavior.SkipToThemeNext, true)]
    [Arguments(InheritanceBehavior.SkipAllNow, false)]
    [Arguments(InheritanceBehavior.SkipAllNext, true)]
    public async Task ContentAncestorBoundaryControlsScopeAdmission(InheritanceBehavior behavior, bool includeBoundary)
    {
        var boundary = new BoundaryGrid(behavior);
        boundary.Resources[ResourceKey] = BoundaryValue;
        var child = new Run();
        var document = new FlowDocument(new Paragraph(child));
        var editor = new RichTextBox(document);
        _ = boundary.Children.Add(editor);
        await Assert.That(child.TryFindResource(ResourceKey)).IsEqualTo(includeBoundary ? BoundaryValue : null);
        await Assert.That(boundary.FindResource(ResourceKey)).IsEqualTo(BoundaryValue);
        child.Resources[ResourceKey] = ContentValue;
        await Assert.That(child.FindResource(ResourceKey)).IsEqualTo(ContentValue);
    }

    /// <summary>Dynamic resources follow admitted scopes and ignore mutations beyond the boundary.</summary>
    /// <param name="behavior">The boundary between the target and the outer dictionary.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InheritanceBehavior.SkipAllNow)]
    [Arguments(InheritanceBehavior.SkipAllNext)]
    public async Task DynamicResourceCachesOnlyAdmittedScopes(InheritanceBehavior behavior)
    {
        var outer = new Grid();
        var boundary = new BoundaryGrid(behavior);
        var child = new FrameworkElement();
        outer.Resources[ResourceKey] = OuterWidth;
        boundary.Resources[ResourceKey] = BoundaryWidth;
        child.Resources[ResourceKey] = ChildWidth;
        _ = outer.Children.Add(boundary);
        _ = boundary.Children.Add(child);
        child.SetResourceReference(FrameworkElement.WidthProperty, ResourceKey);
        await Assert.That(child.Width).IsEqualTo(ChildWidth);
        outer.Resources[ResourceKey] = ChangedOuterWidth;
        await Assert.That(child.Width).IsEqualTo(ChildWidth);
        child.Resources.Remove(ResourceKey);
        if (behavior == InheritanceBehavior.SkipAllNow)
        {
            await Assert.That(double.IsNaN(child.Width)).IsTrue();
        }
        else
        {
            await Assert.That(child.Width).IsEqualTo(BoundaryWidth);
            boundary.Resources[ResourceKey] = ChangedBoundaryWidth;
            await Assert.That(child.Width).IsEqualTo(ChangedBoundaryWidth);
        }
    }

    /// <summary>Implicit style cache misses and hits follow the same boundary as direct resource lookup.</summary>
    /// <param name="behavior">The boundary controlling admission of the parent style dictionary.</param>
    /// <param name="includeBoundary">Whether the implicit style is visible.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(InheritanceBehavior.SkipAllNow, false)]
    [Arguments(InheritanceBehavior.SkipAllNext, true)]
    public async Task ImplicitStyleCacheRespectsBoundaryAndDictionaryUpdates(InheritanceBehavior behavior, bool includeBoundary)
    {
        var boundary = new BoundaryGrid(behavior);
        var first = new Style(typeof(FrameworkElement));
        var second = new Style(typeof(FrameworkElement));
        boundary.Resources[typeof(FrameworkElement)] = first;
        var child = new FrameworkElement();
        _ = boundary.Children.Add(child);
        var selected = child.Style;
        var cached = child.Style;
        await Assert.That(selected).IsEqualTo(includeBoundary ? first : null);
        await Assert.That(cached).IsSameReferenceAs(selected);
        boundary.Resources[typeof(FrameworkElement)] = second;
        await Assert.That(child.Style).IsEqualTo(includeBoundary ? second : null);
    }

    /// <summary>Runs a genuine application on an isolated creating thread and restores the previous singleton.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The operation using application fallback.</param>
    /// <returns>The operation result.</returns>
    private static async Task<T> OnApplicationOwner<T>(Func<T> action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            try
            {
                var application = new Application();
                PresentationRuntime.ActivateApplication(application);
                T value;
                try
                {
                    application.Resources[ResourceKey] = ApplicationValue;
                    value = action();
                }
                finally
                {
                    application.Shutdown();
                }

                completion.SetResult(value);
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        T? result = default;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }

        if (owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            current.SetValue(null, previous);
        }
        else
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application boundary resource owner did not finish."));
        }

        failure?.Throw();
        return result!;
    }

    /// <summary>A panel exposing the protected WPF boundary setter during construction.</summary>
    private sealed class BoundaryGrid : Grid
    {
        /// <summary>Initializes a new instance of the <see cref="BoundaryGrid"/> class.</summary>
        /// <param name="behavior">The resource boundary behavior.</param>
        internal BoundaryGrid(InheritanceBehavior behavior) => InheritanceBehavior = behavior;
    }
}
