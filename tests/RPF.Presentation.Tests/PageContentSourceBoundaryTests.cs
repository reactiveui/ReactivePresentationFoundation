// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies unsupported source transports remain an explicit implementation boundary.</summary>
public sealed class PageContentSourceBoundaryTests
{
    /// <summary>Verifies external loading fails explicitly instead of reporting an empty or successful page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedSourceTransportFailsExplicitly()
    {
        var content = new PageContent { Source = new("rpf-unsupported://example.test/page.fpage") };
        var completed = false;
        content.GetPageRootCompleted += (_, _) => completed = true;
        await Assert.That(() => content.GetPageRoot(false)).Throws<NotSupportedException>();
        await Assert.That(() => content.GetPageRoot(true)).Throws<NotSupportedException>();
        content.GetPageRootAsync(false);
        await Assert.That(completed).IsFalse();
        await Assert.That(() => content.GetPageRoot(false)).Throws<NotSupportedException>();
        await Assert.That(completed).IsFalse();
        content.GetPageRootAsyncCancel();
        content.Source = null!;
        await Assert.That(content.GetPageRoot(false)).IsNull();
    }
}
