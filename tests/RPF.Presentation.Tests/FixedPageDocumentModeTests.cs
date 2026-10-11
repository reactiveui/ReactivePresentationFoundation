// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the document mode of the XPS loader: a fixed page that is created in document mode does not inherit property values.</summary>
[NotInParallel]
public sealed class FixedPageDocumentModeTests
{
    /// <summary>The name of the internal loader type.</summary>
    private const string LoaderName = "System.Windows.Documents.XpsValidatingLoader";

    /// <summary>The binding flags of the static members that the tests reach by reflection.</summary>
    private const BindingFlags StaticInternal = BindingFlags.Static | BindingFlags.NonPublic;

    /// <summary>A page that is created outside of document mode inherits property values, as any element does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageOutsideOfDocumentModeInherits()
    {
        var page = new FixedPage();

        await Assert.That(InheritanceOf(page)).IsEqualTo(InheritanceBehavior.Default);
        await Assert.That(GetDocumentMode()).IsFalse();
    }

    /// <summary>A page that is created in document mode does not inherit property values from anything above it, and pages made before the switch are not changed.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task APageInDocumentModeSkipsInheritance()
    {
        var before = new FixedPage();
        FixedPage after;
        try
        {
            _ = Loader().GetMethod("AssertDocumentMode", StaticInternal)!.Invoke(null, null);
            after = new();
        }
        finally
        {
            Loader().GetField("_documentMode", StaticInternal)!.SetValue(null, false);
        }

        await Assert.That(InheritanceOf(after)).IsEqualTo(InheritanceBehavior.SkipAllNext);
        await Assert.That(InheritanceOf(before)).IsEqualTo(InheritanceBehavior.Default);
        await Assert.That(InheritanceOf(new())).IsEqualTo(InheritanceBehavior.Default);
    }

    /// <summary>Reads the inheritance behavior of a page, which is not public.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The behavior.</returns>
    private static InheritanceBehavior InheritanceOf(FixedPage page) =>
        (InheritanceBehavior)typeof(FrameworkElement).GetProperty(nameof(InheritanceBehavior), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page)!;

    /// <summary>Gets the internal loader type.</summary>
    /// <returns>The type.</returns>
    private static Type Loader() => typeof(FixedPage).Assembly.GetType(LoaderName)!;

    /// <summary>Reads the document mode of the loader.</summary>
    /// <returns>True when the process is in document mode.</returns>
    private static bool GetDocumentMode() => (bool)Loader().GetProperty("DocumentMode", StaticInternal)!.GetValue(null)!;
}
#endif
