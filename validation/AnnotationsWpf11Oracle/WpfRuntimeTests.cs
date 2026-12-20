// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Annotations;

namespace AnnotationsWpf11Oracle;

/// <summary>Ensures the linked annotation tests execute against the genuine pinned Windows framework.</summary>
public sealed class WpfRuntimeTests
{
    /// <summary>The oracle must resolve PresentationFramework from the WPF 11.0.0 shared framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OracleUsesGenuineWpf1100()
    {
        var assembly = typeof(AnnotationService).Assembly;
        await Assert.That(assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(assembly.Location.Replace('\\', '/')).Contains("/shared/Microsoft.WindowsDesktop.App/11.0.0/");
    }
}
