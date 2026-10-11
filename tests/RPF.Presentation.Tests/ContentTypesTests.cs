// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Resources;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="ContentTypes"/> against the WPF constant.</summary>
public sealed class ContentTypesTests
{
    /// <summary>Verifies that the XAML content type matches WPF exactly.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task XamlContentTypeMatchesWpf()
    {
        await Assert.That(ContentTypes.XamlContentType).IsEqualTo("applicaton/xaml+xml");
    }

    /// <summary>Verifies that the type is sealed, as in WPF.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task TypeIsSealed()
    {
        await Assert.That(typeof(ContentTypes).IsSealed).IsTrue();
    }
}
