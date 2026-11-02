// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a host visual never reports a hit, and that a visual target keeps its host, presents its root, and releases the root on dispose.</summary>
[NotInParallel]
public sealed class HostVisualTests
{
    /// <summary>A point hit test against a host visual reports nothing, because the host's content is rendered elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostVisualReportsNoHit()
    {
        var host = new HostVisual();
        await Assert.That(VisualTreeHelper.HitTest(host, default(Point))).IsNull();
    }

    /// <summary>A visual target requires a host, presents its root, and detaches the root when it is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualTargetRequiresAHostAndDetachesItsRootOnDispose()
    {
        await Assert.That(static () => new VisualTarget(null!)).Throws<ArgumentNullException>();

        var target = new VisualTarget(new HostVisual());
        var root = new Border();
        target.RootVisual = root;
        await Assert.That(target.RootVisual).IsSameReferenceAs(root);
        await Assert.That(target.TransformToDevice).IsEqualTo(Matrix.Identity);

        target.Dispose();
        await Assert.That(target.RootVisual).IsNull();

        target.Dispose();
    }
}
