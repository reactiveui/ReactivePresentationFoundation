// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if NET10_0
namespace RPF.Presentation.Tests;

/// <summary>Runs a WPF-reference-compiled caller unchanged on Linux.</summary>
public sealed class DocumentAndDialogGenuineCallerTests
{
    /// <summary>The caller binds to the canonical PresentationFramework owner and method signatures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OfficialReferenceCallerExecutesOnLinux()
    {
        await Assert.That(DocumentAndDialogCompatibility.Caller.Run()).IsEqualTo(
            "chapterTwo:chapterOne:True:1:/tmp/documents:fdd39ad0-238f-46af-adb4-6c85480369c7");
    }
}
#endif
