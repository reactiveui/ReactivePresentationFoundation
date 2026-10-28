// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks navigation using a locally null target.</summary>
public sealed class HyperlinkTargetNavigationTests
{
    /// <summary>A valid null target reaches a navigation subscriber unchanged.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullTargetReachesNavigationSubscriber()
    {
        var uri = new Uri("https://example.test/");
        var link = new Hyperlink { NavigateUri = uri, TargetName = null! };
        RequestNavigateEventArgs? observed = null;
        link.RequestNavigate += (_, args) => observed = args;
        link.DoClick();
        await Assert.That(observed).IsNotNull();
        await Assert.That(observed!.Uri).IsSameReferenceAs(uri);
        await Assert.That(observed.Target).IsNull();
    }
}
