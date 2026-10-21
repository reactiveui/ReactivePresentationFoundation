// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises a packaged SDK consumer's unchanged WPF view on Linux.</summary>
public sealed class DocumentAndDialogSdkSwitchTests
{
    /// <summary>The generated view and code behind resolve the portable framework owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PackagedSdkViewUsesCanonicalContracts()
    {
        var view = new DocumentAndDialogSdkSwitch.View();
        await Assert.That(view.Describe()).IsEqualTo(
            "chapterOne:/tmp/documents:fdd39ad0-238f-46af-adb4-6c85480369c7");
    }
}
