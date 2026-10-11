// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies navigation by URI to compiled roots, pack URIs, the journal of URI content and fragments.</summary>
[NotInParallel]
public sealed class NavigationUriTests
{
    /// <summary>The assembly name the test roots are registered under.</summary>
    private const string TestAssembly = "NavUriTestAssembly";

    /// <summary>The resource path of the first page.</summary>
    private const string FirstPath = "Pages/First.xaml";

    /// <summary>The resource path of the second page.</summary>
    private const string SecondPath = "Pages/Second.xaml";

    /// <summary>The resource path of a document root.</summary>
    private const string DocumentPath = "Documents/Manual.xaml";

    /// <summary>The name of the Navigating event.</summary>
    private const string NavigatingName = "Navigating";

    /// <summary>The name of the Navigated event.</summary>
    private const string NavigatedName = "Navigated";

    /// <summary>The name of the LoadCompleted event.</summary>
    private const string LoadCompletedName = "LoadCompleted";

    /// <summary>The component path of the second page.</summary>
    private const string ComponentPath = $"{TestAssembly};component/{SecondPath}";

    /// <summary>The application pack prefix.</summary>
    private const string PackApplication = "pack://application:,,,/";

    /// <summary>Registers the compiled roots of the tests once.</summary>
    static NavigationUriTests()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        CompiledRoots.Register(TestAssembly, FirstPath, static () => new FirstPage { Applied = true }, static root => ((FirstPage)root).Applied = true);
        CompiledRoots.Register(TestAssembly, SecondPath, static () => new SecondPage(), static _ => { });
        CompiledRoots.Register(TestAssembly, DocumentPath, static () => new FlowDocument(), static _ => { });
    }

    /// <summary>A relative URI to a compiled page creates the page from the registry and shows the URI relative to the application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeUriNavigatesToCompiledPage()
    {
        var frame = new Frame();
        var raised = new List<string>();
        Uri? navigatedUri = null;
        frame.Navigating += (_, _) => raised.Add(NavigatingName);
        frame.Navigated += (_, e) =>
        {
            raised.Add(NavigatedName);
            navigatedUri = e.Uri;
        };
        frame.LoadCompleted += (_, _) => raised.Add(LoadCompletedName);

        var result = frame.Navigate(Rel(FirstPath));

        await Assert.That(result).IsTrue();
        await Assert.That(frame.Content).IsTypeOf<FirstPage>();
        await Assert.That(((FirstPage)frame.Content!).Applied).IsTrue();
        await Assert.That(raised[0]).IsEqualTo(NavigatingName);
        await Assert.That(raised[1]).IsEqualTo(NavigatedName);
        await Assert.That(raised[2]).IsEqualTo(LoadCompletedName);
        await Assert.That(navigatedUri!.IsAbsoluteUri).IsFalse();
        await Assert.That(navigatedUri.OriginalString).IsEqualTo(FirstPath);
        await Assert.That(frame.Source!.OriginalString).IsEqualTo(FirstPath);
    }

    /// <summary>Component and application pack URIs find the registered root of a referenced assembly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PackComponentUriNavigatesToCompiledPage()
    {
        var frame = new Frame();

        _ = frame.Navigate(Abs($"{PackApplication}{ComponentPath}"));

        await Assert.That(frame.Content).IsTypeOf<SecondPage>();
        await Assert.That(frame.Source!.OriginalString).IsEqualTo(ComponentPath);
    }

    /// <summary>The Source property of a frame navigates to a compiled page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameSourceNavigatesToCompiledPage()
    {
        var frame = new Frame { Source = Rel(FirstPath) };

        await Assert.That(frame.Content).IsTypeOf<FirstPage>();
    }

    /// <summary>Application.LoadComponent creates a registered root and rejects an absolute URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadComponentCreatesRegisteredRoot()
    {
        var document = Application.LoadComponent(Rel(DocumentPath));

        await Assert.That(document).IsTypeOf<FlowDocument>();
        await Assert.That(static () => Application.LoadComponent(Abs($"{PackApplication}{DocumentPath}"))).Throws<ArgumentException>();
    }

    /// <summary>LoadComponent with an existing component runs the registered initializer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadComponentInitializesExistingComponent()
    {
        var page = new FirstPage();

        Application.LoadComponent(page, Rel($"/{TestAssembly};component/{FirstPath}"));

        await Assert.That(page.Applied).IsTrue();
    }

    /// <summary>Going back to URI content creates a new page from the URI; KeepAlive keeps the same instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task JournalRecreatesPagesFromTheirUris()
    {
        var frame = new Frame();
        _ = frame.Navigate(Rel(FirstPath));
        var first = frame.Content;
        _ = frame.Navigate(Rel(SecondPath));
        var entry = NearestBackEntry(frame);

        frame.GoBack();

        await Assert.That(entry.Source!.OriginalString).IsEqualTo(FirstPath);
        await Assert.That(frame.Content).IsTypeOf<FirstPage>();
        await Assert.That(frame.Content).IsNotSameReferenceAs(first);
        await Assert.That(frame.CanGoForward).IsTrue();
        await Assert.That(frame.Source!.OriginalString).IsEqualTo(FirstPath);

        frame.GoForward();

        await Assert.That(frame.Content).IsTypeOf<SecondPage>();

        JournalEntry.SetKeepAlive((DependencyObject)frame.Content!, true);
        var kept = frame.Content;
        _ = frame.Navigate(Rel(FirstPath));
        frame.GoBack();

        await Assert.That(frame.Content).IsSameReferenceAs(kept);
    }

    /// <summary>Content navigated to by object has no source and is journaled by reference; Content reads the same in both ways.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObjectContentHasNoSourceAndUriContentHasOne()
    {
        var frame = new Frame();
        var page = new FirstPage();

        _ = frame.NavigationService.Navigate(page);

        await Assert.That(frame.NavigationService.Content).IsSameReferenceAs(page);
        await Assert.That(frame.CurrentSource).IsNull();

        _ = frame.NavigationService.Navigate(Rel(SecondPath));

        await Assert.That(frame.NavigationService.Content).IsTypeOf<SecondPage>();
        await Assert.That(frame.CurrentSource!.OriginalString).IsEqualTo(SecondPath);

        frame.GoBack();

        await Assert.That(frame.Content).IsSameReferenceAs(page);
        await Assert.That(frame.CurrentSource).IsNull();
    }

    /// <summary>Refresh creates the page again from its URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RefreshRecreatesUriContent()
    {
        var frame = new Frame();
        _ = frame.Navigate(Rel(FirstPath));
        var first = frame.Content;
        var modes = new List<NavigationMode>();
        frame.Navigating += (_, e) => modes.Add(e.NavigationMode);

        frame.Refresh();

        await Assert.That(frame.Content).IsTypeOf<FirstPage>();
        await Assert.That(frame.Content).IsNotSameReferenceAs(first);
        await Assert.That(modes[0]).IsEqualTo(NavigationMode.Refresh);
        await Assert.That(frame.CanGoBack).IsFalse();
    }

    /// <summary>A fragment of another page raises FragmentNavigation after the page loaded; a fragment of the current page raises it with Navigated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FragmentsOfUriDestinationsRaiseFragmentNavigation()
    {
        var frame = new Frame();
        var raised = new List<string>();
        frame.Navigated += (_, _) => raised.Add(NavigatedName);
        frame.FragmentNavigation += (_, e) => raised.Add($"Fragment:{e.Fragment}");
        frame.LoadCompleted += (_, _) => raised.Add(LoadCompletedName);

        _ = frame.Navigate(Rel($"{FirstPath}#top"));

        await Assert.That(string.Join(",", raised)).IsEqualTo("Navigated,LoadCompleted,Fragment:top");
        await Assert.That(frame.Source!.OriginalString).IsEqualTo($"{FirstPath}#top");

        raised.Clear();
        _ = frame.Navigate(Rel($"{FirstPath}#bottom"));

        await Assert.That(string.Join(",", raised)).IsEqualTo("Fragment:bottom,Navigated,LoadCompleted");
    }

    /// <summary>An unregistered resource raises NavigationFailed with the file exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingResourceRaisesNavigationFailed()
    {
        var frame = new Frame();
        Exception? failure = null;
        frame.NavigationFailed += (_, e) =>
        {
            failure = e.Exception;
            e.Handled = true;
        };

        var result = frame.Navigate(Rel("Pages/Missing.xaml"));

        await Assert.That(result).IsFalse();
        await Assert.That(failure).IsTypeOf<FileNotFoundException>();
        await Assert.That(frame.Content).IsNull();
    }

    /// <summary>A hyperlink inside a hosted page resolves its relative destination and navigates the frame to the compiled page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HyperlinkNavigatesFrameToCompiledPage()
    {
        var frame = new Frame();
        var page = new FirstPage();
        _ = frame.Navigate(page);
        var link = new Hyperlink { NavigateUri = Rel(SecondPath) };
        page.Content = new TextBlock();
        ((TextBlock)page.Content).Inlines.Add(link);

        link.DoClick();

        await Assert.That(frame.Content).IsTypeOf<SecondPage>();
    }

    /// <summary>Creates a relative URI.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The URI.</returns>
    private static Uri Rel(string path) => new(path, UriKind.Relative);

    /// <summary>Creates an absolute URI.</summary>
    /// <param name="address">The address.</param>
    /// <returns>The URI.</returns>
    private static Uri Abs(string address) => new(address, UriKind.Absolute);

    /// <summary>Gets the nearest entry of the back stack of a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The entry.</returns>
    private static JournalEntry NearestBackEntry(Frame frame)
    {
        var entries = frame.BackStack.GetEnumerator();
        return entries.MoveNext() ? (JournalEntry)entries.Current : throw new InvalidOperationException("The back stack is empty.");
    }

    /// <summary>A page that records that the registry initialized it.</summary>
    private sealed class FirstPage : Page
    {
        /// <summary>Gets or sets whether the page was initialized.</summary>
        internal bool Applied { get; set; }
    }

    /// <summary>A second page.</summary>
    private sealed class SecondPage : Page;
}
