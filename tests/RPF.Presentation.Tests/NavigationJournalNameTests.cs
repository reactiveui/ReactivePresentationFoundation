// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the names of journal entries, which the back and forward drop-downs show, follow the order WPF uses.</summary>
[NotInParallel]
public sealed class NavigationJournalNameTests
{
    /// <summary>The assembly name the test roots are registered under.</summary>
    private const string TestAssembly = "JournalNameTestAssembly";

    /// <summary>The resource path of the page that has a title.</summary>
    private const string TitledPath = "Pages/Titled.xaml";

    /// <summary>The resource path of the page that has no title.</summary>
    private const string PlainPath = "Pages/Plain.xaml";

    /// <summary>The resource path of the page that stays alive in the journal.</summary>
    private const string KeptPath = "Pages/Kept.xaml";

    /// <summary>The title of the registered page.</summary>
    private const string PageTitle = "Home page";

    /// <summary>The name given through the attached property.</summary>
    private const string AttachedName = "Attached name";

    /// <summary>The title of the navigation window.</summary>
    private const string WindowTitle = "Shell";

    /// <summary>The fragment of the fragment test.</summary>
    private const string Fragment = "section";

    /// <summary>The name of the display name method.</summary>
    private const string DisplayNameMethod = "GetDisplayName";

    /// <summary>The application pack prefix.</summary>
    private const string PackApplication = "pack://application:,,,/";

    /// <summary>The name WPF gives an entry that has nothing to be named after.</summary>
    private const string Untitled = "Untitled";

    /// <summary>Registers the compiled roots of the tests once.</summary>
    static NavigationJournalNameTests()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        CompiledRoots.Register(TestAssembly, TitledPath, static () => new Page { Title = PageTitle }, static _ => { });
        CompiledRoots.Register(TestAssembly, PlainPath, static () => new Page(), static _ => { });
        CompiledRoots.Register(TestAssembly, KeptPath, static () => CreateKeptPage(), static _ => { });
    }

    /// <summary>Verifies the attached name wins over the title of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedNameWinsOverPageTitle()
    {
        var frame = new Frame();
        var page = new Page { Title = PageTitle };
        JournalEntry.SetName(page, AttachedName);
        _ = frame.Navigate(page);
        _ = frame.Navigate(new Page());

        await Assert.That(GetBackNames(frame)).IsEquivalentTo([AttachedName]);
    }

    /// <summary>Verifies the title of a page names its entry when no name was attached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageTitleNamesTheEntry()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page { Title = PageTitle });
        _ = frame.Navigate(new Page());

        await Assert.That(GetBackNames(frame)).IsEquivalentTo([PageTitle]);
    }

    /// <summary>Verifies the fragment of the address is appended to the title of the page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FragmentIsAppendedToTheTitle()
    {
        var frame = new Frame();
        Uri titled = new($"{TitledPath}#{Fragment}", UriKind.Relative);
        _ = frame.Navigate(titled);
        _ = frame.Navigate(new Page());

        await Assert.That(GetBackNames(frame)).IsEquivalentTo([$"{PageTitle}#{Fragment}"]);
    }

    /// <summary>Verifies a page with neither a name nor a title is named after its address.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddressNamesAPageWithoutTitle()
    {
        var frame = new Frame();
        Uri plain = new(PlainPath, UriKind.Relative);
        _ = frame.Navigate(plain);
        _ = frame.Navigate(new Page());

        await Assert.That(GetBackNames(frame)).IsEquivalentTo([PlainPath]);
    }

    /// <summary>Verifies content that has no address and no title is named Untitled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentWithoutAddressOrTitleIsUntitled()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());

        await Assert.That(GetBackNames(frame)).IsEquivalentTo([Untitled]);
    }

    /// <summary>Verifies the title of a navigation window names an entry that has no title of its own, and the address follows in parentheses.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NavigationWindowTitleNamesTheEntryOfItsTopLevelService()
    {
        var window = new NavigationWindow { Title = WindowTitle };
        _ = window.Navigate(new Page());
        Uri plain = new(PlainPath, UriKind.Relative);
        _ = window.Navigate(plain);
        _ = window.Navigate(new Page());

        await Assert.That(GetBackNames(window.BackStack)).IsEquivalentTo([WindowTitle, $"{WindowTitle} ({PlainPath})"]);
    }

    /// <summary>Verifies the entries the back and forward lists of the navigation window show carry the names, newest first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackAndForwardListsShowTheNames()
    {
        var window = new NavigationWindow { Title = WindowTitle };
        _ = window.Navigate(new Page { Title = PageTitle });
        Uri plain = new(PlainPath, UriKind.Relative);
        _ = window.Navigate(plain);
        _ = window.Navigate(new Page());
        window.GoBack();
        var converter = new JournalEntryListConverter();

        var back = GetNames(converter.Convert(window.BackStack, typeof(object), null!, System.Globalization.CultureInfo.InvariantCulture));
        var forward = GetNames(converter.Convert(window.ForwardStack, typeof(object), null!, System.Globalization.CultureInfo.InvariantCulture));

        await Assert.That(back).IsEquivalentTo([PageTitle]);
        await Assert.That(forward).IsEquivalentTo([WindowTitle]);
    }

    /// <summary>Verifies a page that is kept alive is the same instance after going back to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeptAlivePageIsTheSameInstanceAfterGoingBack()
    {
        var frame = new Frame();
        Uri kept = new(KeptPath, UriKind.Relative);
        _ = frame.Navigate(kept);
        var first = frame.Content;
        _ = frame.Navigate(new Page());
        frame.GoBack();

        await Assert.That(ReferenceEquals(frame.Content, first)).IsTrue();
    }

    /// <summary>Verifies the display names of addresses as WPF writes them.</summary>
    /// <param name="address">The address.</param>
    /// <param name="expected">The expected display name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Pages/Plain.xaml", "Pages/Plain.xaml")]
    [Arguments($"{PackApplication}Pages/Plain.xaml", "Pages/Plain.xaml")]
    [Arguments($"{PackApplication}{TestAssembly};component/Pages/Plain.xaml", "Pages/Plain.xaml")]
    [Arguments("https://example.org/a/b.xaml", "https://example.org/a/b.xaml")]
    public async Task DisplayNameFollowsTheAddress(string address, string expected)
    {
        var method = typeof(JournalEntry).GetMethod(DisplayNameMethod, BindingFlags.Static | BindingFlags.NonPublic);
        var site = new Uri(AppContext.BaseDirectory, UriKind.Absolute);

        var name = (string)method!.Invoke(null, [new Uri(address, UriKind.RelativeOrAbsolute), site])!;

        await Assert.That(name).IsEqualTo(expected);
    }

    /// <summary>Verifies an address in the site of origin is shown as the address of the file beside the application.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiteOfOriginAddressIsShownRelativeToTheSite()
    {
        var method = typeof(JournalEntry).GetMethod(DisplayNameMethod, BindingFlags.Static | BindingFlags.NonPublic);
        var site = new Uri(AppContext.BaseDirectory, UriKind.Absolute);

        var name = (string)method!.Invoke(null, [new Uri("pack://siteoforigin:,,,/Data/page.xaml"), site])!;

        await Assert.That(name).IsEqualTo(new Uri(site, "Data/page.xaml").ToString());
    }

    /// <summary>Creates the page that stays alive.</summary>
    /// <returns>The page.</returns>
    private static Page CreateKeptPage()
    {
        var page = new Page();
        JournalEntry.SetKeepAlive(page, true);
        return page;
    }

    /// <summary>Reads the names of the entries of the back stack of a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The names.</returns>
    private static List<string> GetBackNames(Frame frame) => GetBackNames(frame.BackStack);

    /// <summary>Reads the names of the entries of a stack.</summary>
    /// <param name="stack">The stack.</param>
    /// <returns>The names.</returns>
    private static List<string> GetBackNames(System.Collections.IEnumerable stack)
    {
        var names = new List<string>();
        foreach (JournalEntry entry in stack)
        {
            names.Add(entry.Name);
        }

        return names;
    }

    /// <summary>Reads the names of the entries a list converter produced.</summary>
    /// <param name="list">The enumerable the converter returned.</param>
    /// <returns>The names.</returns>
    private static List<string> GetNames(object list) => GetBackNames((System.Collections.IEnumerable)list);
}
