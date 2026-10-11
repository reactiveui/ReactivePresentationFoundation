// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes block-local resource targets while keeping original live factory lookups.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>Getter and constructor callbacks cannot transfer an acquired block to a different dictionary.</summary>
    /// <param name="mode">The callback that changes or attempts to change the current getter result.</param>
    /// <returns>The actual target, phase and getter-count assertions.</returns>
    [Test]
    [Arguments("stable")]
    [Arguments("getter-switch")]
    [Arguments("entry-switch")]
    [Arguments("begin-switch")]
    [Arguments("end-switch")]
    public async Task ResourcePopulationCapturesOneTargetForEachNonemptyBlock(string mode)
    {
        var markup = ResourcePopulationPage(ResourcePopulationEntries);
        var verify = $$"""
            ResourceJournal.Mode = "{{mode}}";
            var view = new View(); view.InitializeComponent();
            return view.Gets == 1 && view.First.Count == 2 && view.Second.Count == 0 &&
                view.First.Begins == 1 && view.First.Ends == 1 && !view.First.Active && view.IsInitialized &&
                ResourceJournal.Phases.SequenceEqual(new[] { "A", "A" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Population owns only successful acquisitions and preserves the first error of the executed sequence.</summary>
    /// <param name="mode">The real getter, acquisition, body or completion failure.</param>
    /// <returns>The actual held-error identity, accepted-entry and exactly-once cleanup assertions.</returns>
    [Test]
    [Arguments("getter-error")]
    [Arguments("competing-errors")]
    [Arguments("begin-error")]
    [Arguments("body-error")]
    [Arguments("end-error")]
    [Arguments("body-end-error")]
    public async Task ResourcePopulationFailurePreservesFirstErrorAndAcquiredOnlyCompletion(string mode)
    {
        var verify = $$"""
            ResourceJournal.Mode = "{{mode}}";
            var view = new View(); Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            var earlyGetter = ResourceJournal.Mode is "getter-error" or "competing-errors";
            var earlyBegin = ResourceJournal.Mode == "begin-error";
            var body = ResourceJournal.Mode is "body-error" or "body-end-error";
            var expected = earlyGetter ? ResourceJournal.Getter : earlyBegin ? ResourceJournal.Begin :
                body ? ResourceJournal.Body : ResourceJournal.End;
            return ReferenceEquals(first, expected) && view.Gets == 1 && view.IsInitialized && !view.First.Active &&
                view.First.Attempts == (earlyGetter ? 0 : 1) && view.First.Begins == (earlyGetter || earlyBegin ? 0 : 1) &&
                view.First.Ends == (earlyGetter || earlyBegin ? 0 : 1) &&
                ResourceJournal.Entries == (earlyGetter || earlyBegin ? 0 : 2) && view.First.Count == (body ? 1 : earlyGetter || earlyBegin ? 0 : 2);
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(ResourcePopulationEntries), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Separate property blocks acquire their own getter result rather than sharing a target across user callbacks.</summary>
    /// <returns>The actual independent dictionaries and per-block phases.</returns>
    [Test]
    public async Task ResourcePopulationDoesNotGroupSeparatePropertyBlocks()
    {
        const string markup = """
            <UserControl xmlns:probe="clr-namespace:InitializationFixture">
              <UserControl.Resources><probe:PopulationEntry x:Key="first" /></UserControl.Resources>
              <UserControl.Resources><probe:PopulationEntry x:Key="second" /></UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            ResourceJournal.Mode = "getter-switch";
            var view = new View(); view.InitializeComponent();
            return view.Gets == 2 && view.First.Count == 1 && view.First.Contains("first") &&
                view.Second.Count == 1 && view.Second.Contains("second") &&
                view.First.Begins == 1 && view.First.Ends == 1 && view.Second.Begins == 1 && view.Second.Ends == 1 &&
                ResourceJournal.Phases.SequenceEqual(new[] { "A", "B" });
            """;
        await Assert.That(await ExecuteAsync(markup, verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Namespace declarations, empty wrappers and empty merged lists do not manufacture runtime getter calls.</summary>
    /// <param name="contents">The structurally empty resource declaration.</param>
    /// <returns>The actual zero-getter, zero-phase assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments("<ResourceDictionary />")]
    [Arguments("<ResourceDictionary><ResourceDictionary.MergedDictionaries /></ResourceDictionary>")]
    public async Task ResourcePopulationLeavesEmptyBlocksAsValidatedNoops(string contents)
    {
        const string verify = """
            ResourceJournal.Mode = "getter-error";
            var view = new View(); view.InitializeComponent();
            return view.IsInitialized && view.Gets == 0 && view.First.Attempts == 0 && view.First.Ends == 0;
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(contents), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>A preexisting user phase is rejected by Begin without being silently borrowed or completed.</summary>
    /// <returns>The actual duplicate-Begin, retained-user-phase and no-write assertions.</returns>
    [Test]
    public async Task ResourcePopulationDoesNotEndARejectedForeignPhase()
    {
        const string verify = """
            var view = new View(); var initialization = (global::System.ComponentModel.ISupportInitialize)view.First;
            initialization.BeginInit(); Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            var valid = first is InvalidOperationException && view.First.Attempts == 2 && view.First.Begins == 1 &&
                view.First.Ends == 0 && view.First.Active && view.First.Count == 0 && ResourceJournal.Entries == 0 && view.IsInitialized;
            initialization.EndInit(); return valid && !view.First.Active;
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(ResourcePopulationEntries), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Normal End clears its slot before a callback opens a new user phase and throws.</summary>
    /// <returns>The actual original error and no-second-generated-End assertions.</returns>
    [Test]
    public async Task ResourcePopulationDoesNotRetryACompletionThatReopensAUserPhase()
    {
        const string verify = """
            ResourceJournal.Mode = "end-reopen";
            var view = new View(); Exception? first = null;
            try { view.InitializeComponent(); } catch (Exception error) { first = error; }
            var valid = ReferenceEquals(first, ResourceJournal.End) && view.First.Begins == 2 && view.First.Ends == 1 &&
                view.First.Active && view.First.Count == 2 && view.IsInitialized;
            ResourceJournal.Mode = "stable";
            ((global::System.ComponentModel.ISupportInitialize)view.First).EndInit();
            return valid && view.First.Ends == 2 && !view.First.Active;
            """;
        await Assert.That(await ExecuteAsync(ResourcePopulationPage(ResourcePopulationEntries), verify, ResourcePopulationSupport)).IsTrue();
    }

    /// <summary>Builds a real resource property block without replacing its generated initialization.</summary>
    /// <param name="contents">The actual resource declarations.</param>
    /// <returns>The supported page markup.</returns>
    private static string ResourcePopulationPage(string contents) => $$"""
        <UserControl xmlns:probe="clr-namespace:InitializationFixture">
          <UserControl.Resources>{{contents}}</UserControl.Resources>
        </UserControl>
        """;
}
