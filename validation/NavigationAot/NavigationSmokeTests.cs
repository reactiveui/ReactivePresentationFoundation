// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace NavigationAot;

/// <summary>Validates navigation to compiled pages by URI in a native executable.</summary>
public sealed class NavigationSmokeTests
{
    /// <summary>Registers the pack URI scheme before a test creates a pack URI.</summary>
    static NavigationSmokeTests()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        CompiledRootRegistration.Register();
    }

    /// <summary>A frame navigates to a compiled page by a relative URI and by a component pack URI, and the journal creates the pages again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameNavigatesToCompiledPagesByUri()
    {
        var frame = new Frame();
        var raised = new List<string>();
        frame.Navigating += (_, _) => raised.Add("Navigating");
        frame.Navigated += (_, _) => raised.Add("Navigated");
        frame.LoadCompleted += (_, _) => raised.Add("LoadCompleted");

        _ = frame.Navigate(Rel(CompiledRootRegistration.StartPath));
        var first = frame.Content;
        _ = frame.Navigate(Abs($"pack://application:,,,/{CompiledRootRegistration.AssemblyName};component/{CompiledRootRegistration.DetailPath}"));

        await Assert.That(first).IsTypeOf<CompiledRootRegistration.StartPage>();
        await Assert.That(((CompiledRootRegistration.StartPage)first!).Applied).IsTrue();
        await Assert.That(frame.Content).IsTypeOf<CompiledRootRegistration.DetailPage>();
        await Assert.That(string.Join(",", raised)).IsEqualTo("Navigating,Navigated,LoadCompleted,Navigating,Navigated,LoadCompleted");

        frame.GoBack();

        await Assert.That(frame.Content).IsTypeOf<CompiledRootRegistration.StartPage>();
        await Assert.That(frame.Content).IsNotSameReferenceAs(first);
        await Assert.That(frame.Source!.OriginalString).IsEqualTo(CompiledRootRegistration.StartPath);
    }

    /// <summary>Application.LoadComponent creates a compiled root and initializes an existing component.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LoadComponentUsesTheRegistry()
    {
        var created = Application.LoadComponent(Rel(CompiledRootRegistration.DetailPath));
        var existing = new CompiledRootRegistration.StartPage();

        Application.LoadComponent(existing, Rel(CompiledRootRegistration.StartPath));

        await Assert.That(created).IsTypeOf<CompiledRootRegistration.DetailPage>();
        await Assert.That(existing.Applied).IsTrue();
    }

    /// <summary>Creates a relative URI.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The URI.</returns>
    private static Uri Rel(string path) => new(path, UriKind.Relative);

    /// <summary>Creates an absolute URI.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The URI.</returns>
    private static Uri Abs(string address) => new(address, UriKind.Absolute);
}
