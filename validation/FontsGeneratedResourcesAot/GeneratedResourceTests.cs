// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Windows.Media;

namespace RPF.FontsGeneratedResourcesAot;

/// <summary>Checks that generated application resources are not silently omitted.</summary>
public sealed class GeneratedResourceTests
{
    /// <summary>A generated-resource directory remains explicitly unsupported.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsGeneratedResourceDirectory()
    {
        var baseUri = PackUriHelper.Create(new("application://"), new("/document.xaml", UriKind.Relative));
        await Assert.That(() => Fonts.GetFontFamilies(baseUri, "fonts/")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => Fonts.GetTypefaces(baseUri, "fonts/")).ThrowsExactly<NotSupportedException>();
    }
}
