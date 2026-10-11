// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks the public ancestry queries on three-dimensional visuals.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class Visual3DAncestryTests
{
#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(Visual3D).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Checks self, transitive, and disconnected queries within a three-dimensional tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestryIncludesTheVisualItselfAndFollowsItsThreeDimensionalParents()
    {
        var root = new ModelVisual3D();
        var parent = new ModelVisual3D();
        var leaf = new ModelVisual3D();
        var unrelated = new ModelVisual3D();
        root.Children.Add(parent);
        parent.Children.Add(leaf);

        await Assert.That(root.IsAncestorOf(root)).IsTrue();
        await Assert.That(root.IsDescendantOf(root)).IsTrue();
        await Assert.That(root.IsAncestorOf(leaf)).IsTrue();
        await Assert.That(leaf.IsDescendantOf(root)).IsTrue();
        await Assert.That(leaf.IsAncestorOf(root)).IsFalse();
        await Assert.That(root.IsDescendantOf(leaf)).IsFalse();
        await Assert.That(root.IsAncestorOf(unrelated)).IsFalse();
        await Assert.That(leaf.IsDescendantOf(unrelated)).IsFalse();
    }

    /// <summary>Checks ancestry above a viewport before and after removing its three-dimensional subtree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantQueryTraversesTheViewportAndItsTwoDimensionalParents()
    {
        var root = new ContainerVisual();
        var container = new ContainerVisual();
        var viewport = new Viewport3DVisual();
        var model = new ModelVisual3D();
        var leaf = new ModelVisual3D();
        _ = root.Children.Add(container);
        _ = container.Children.Add(viewport);
        viewport.Children.Add(model);
        model.Children.Add(leaf);

        var descendantOfViewport = leaf.IsDescendantOf(viewport);
        var descendantOfRoot = leaf.IsDescendantOf(root);
        var ancestorOfContainer = leaf.IsAncestorOf(container);
        _ = viewport.Children.Remove(model);
        var stillDescendantOfRoot = leaf.IsDescendantOf(root);
        var stillDescendantOfModel = leaf.IsDescendantOf(model);

        await Assert.That(descendantOfViewport).IsTrue();
        await Assert.That(descendantOfRoot).IsTrue();
        await Assert.That(ancestorOfContainer).IsFalse();
        await Assert.That(stillDescendantOfRoot).IsFalse();
        await Assert.That(stillDescendantOfModel).IsTrue();
    }

    /// <summary>Checks the different exception contracts for each query's argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueriesValidateNullAndNonvisualArguments()
    {
        var model = new ModelVisual3D();
        var nonvisual = new DependencyObject();

        var nullDescendant = await Assert.That(() => model.IsAncestorOf(null!)).Throws<ArgumentNullException>();
        var nullAncestor = await Assert.That(() => model.IsDescendantOf(null!)).Throws<ArgumentNullException>();
        await Assert.That(nullDescendant!.ParamName).IsEqualTo("element");
        await Assert.That(nullAncestor!.ParamName).IsEqualTo("ancestor");
        await Assert.That(() => model.IsAncestorOf(nonvisual)).Throws<InvalidOperationException>();
        var invalidAncestor = await Assert.That(() => model.IsDescendantOf(nonvisual)).Throws<ArgumentException>();
        await Assert.That(invalidAncestor!.ParamName).IsNull();
    }

    /// <summary>Checks which visuals require dispatcher access for each query.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantQueryAllowsAForeignReceiverButBothQueriesValidateTheirArguments()
    {
        var viewport = new Viewport3DVisual();
        var parent = new ModelVisual3D();
        var leaf = new ModelVisual3D();
        parent.Children.Add(leaf);
        viewport.Children.Add(parent);

        var descendantOfLocalModel = await RunOnForeignThreadAsync(() => leaf.IsDescendantOf(new ModelVisual3D()));
        var descendantOfLocalViewport = await RunOnForeignThreadAsync(() => leaf.IsDescendantOf(new Viewport3DVisual()));
        await Assert.That(descendantOfLocalModel).IsFalse();
        await Assert.That(descendantOfLocalViewport).IsFalse();
        await Assert.That(() => RunOnForeignThreadAsync(() => leaf.IsDescendantOf(parent))).Throws<InvalidOperationException>();
        await Assert.That(() => RunOnForeignThreadAsync(() => leaf.IsDescendantOf(viewport))).Throws<InvalidOperationException>();
        await Assert.That(() => RunOnForeignThreadAsync(() => new ModelVisual3D().IsAncestorOf(leaf))).Throws<InvalidOperationException>();
        await Assert.That(() => RunOnForeignThreadAsync(() => new ModelVisual3D().IsAncestorOf(viewport))).Throws<InvalidOperationException>();
        await Assert.That(() => RunOnForeignThreadAsync(() => parent.IsAncestorOf(new ModelVisual3D()))).Throws<InvalidOperationException>();
        await Assert.That(() => RunOnForeignThreadAsync(() => parent.IsAncestorOf(new Viewport3DVisual()))).Throws<InvalidOperationException>();
    }

    /// <summary>Runs a query on a dedicated thread distinct from the visuals' owning thread.</summary>
    /// <param name="query">The query to execute.</param>
    /// <returns>The result or exception from the worker.</returns>
    private static Task<bool> RunOnForeignThreadAsync(Func<bool> query)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                completion.SetResult(query());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        return completion.Task;
    }
}
