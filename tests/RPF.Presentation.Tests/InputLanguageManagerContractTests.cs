// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the parts of the input language manager contract that connect it to keyboard focus and to its attached properties.</summary>
[NotInParallel]
public sealed class InputLanguageManagerContractTests
{
    /// <summary>The number of log entries a switch of the language produces.</summary>
    private const int ExpectedLogEntries = 2;

    /// <summary>The language the manager starts each focus check in.</summary>
    private static readonly CultureInfo English = new("en-US");

    /// <summary>The language an element asks for.</summary>
    private static readonly CultureInfo French = new("fr-FR");

    /// <summary>A language that someone else switches to.</summary>
    private static readonly CultureInfo German = new("de-DE");

    /// <summary>An element that has no input language reads the invariant culture, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputLanguageOfAnElementDefaultsToTheInvariantCulture()
    {
        var language = InputLanguageManager.GetInputLanguage(new Border());

        await Assert.That(language).IsEqualTo(CultureInfo.InvariantCulture);
    }

    /// <summary>The report methods and the language setter reject null languages.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullLanguagesAreRejected()
    {
        var manager = InputLanguageManager.Current;

        await Assert.That(() => manager.ReportInputLanguageChanging(null!, English)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.ReportInputLanguageChanging(English, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.ReportInputLanguageChanged(null!, English)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.ReportInputLanguageChanged(English, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.CurrentInputLanguage = null!).Throws<ArgumentNullException>();
    }

    /// <summary>The events reject a null handler.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NullHandlersAreRejected()
    {
        var manager = InputLanguageManager.Current;
        InputLanguageEventHandler? handler = null;

        await Assert.That(() => manager.InputLanguageChanged += handler!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.InputLanguageChanging += handler!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.InputLanguageChanged -= handler!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.InputLanguageChanging -= handler!).Throws<ArgumentNullException>();
    }

    /// <summary>Focusing an element that asks for an input language switches the manager to that language.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusingAnElementWithAnInputLanguageSwitchesTheLanguage()
    {
        var manager = InputLanguageManager.Current;
        var original = manager.CurrentInputLanguage;
        manager.CurrentInputLanguage = English;
        var element = new Button { Focusable = true };
        InputLanguageManager.SetInputLanguage(element, French);

        CultureInfo during;
        try
        {
            _ = Keyboard.Focus(element);
            during = manager.CurrentInputLanguage;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            manager.CurrentInputLanguage = original;
        }

        await Assert.That(during).IsEqualTo(French);
    }

    /// <summary>The language is raised through the changing and changed events when focus switches it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusSwitchesTheLanguageThroughTheEvents()
    {
        var manager = InputLanguageManager.Current;
        var original = manager.CurrentInputLanguage;
        manager.CurrentInputLanguage = English;
        var element = new Button { Focusable = true };
        InputLanguageManager.SetInputLanguage(element, French);
        List<string> log = [];
        InputLanguageEventHandler onChanging = (_, e) => log.Add($"changing {e.NewLanguage.Name}");
        InputLanguageEventHandler onChanged = (_, e) => log.Add($"changed {e.NewLanguage.Name}");
        manager.InputLanguageChanging += onChanging;
        manager.InputLanguageChanged += onChanged;
        try
        {
            _ = Keyboard.Focus(element);
        }
        finally
        {
            manager.InputLanguageChanging -= onChanging;
            manager.InputLanguageChanged -= onChanged;
            _ = Keyboard.Focus(null);
            manager.CurrentInputLanguage = original;
        }

        await Assert.That(log.Count).IsEqualTo(ExpectedLogEntries);
        await Assert.That(log[0]).IsEqualTo("changing fr-FR");
        await Assert.That(log[1]).IsEqualTo("changed fr-FR");
    }

    /// <summary>An element that restores the input language puts the previous language back when focus moves to an element without one.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RestoreInputLanguagePutsThePreviousLanguageBack()
    {
        var manager = InputLanguageManager.Current;
        var original = manager.CurrentInputLanguage;
        manager.CurrentInputLanguage = English;
        var asking = new Button { Focusable = true };
        InputLanguageManager.SetInputLanguage(asking, French);
        InputLanguageManager.SetRestoreInputLanguage(asking, true);
        var plain = new Button { Focusable = true };

        CultureInfo whileFocused;
        CultureInfo afterLeaving;
        try
        {
            _ = Keyboard.Focus(asking);
            whileFocused = manager.CurrentInputLanguage;
            _ = Keyboard.Focus(plain);
            afterLeaving = manager.CurrentInputLanguage;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            manager.CurrentInputLanguage = original;
        }

        await Assert.That(whileFocused).IsEqualTo(French);
        await Assert.That(afterLeaving).IsEqualTo(English);
    }

    /// <summary>An element that does not restore leaves the language it switched to.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WithoutRestoreTheLanguageStays()
    {
        var manager = InputLanguageManager.Current;
        var original = manager.CurrentInputLanguage;
        manager.CurrentInputLanguage = English;
        var asking = new Button { Focusable = true };
        InputLanguageManager.SetInputLanguage(asking, French);
        var plain = new Button { Focusable = true };

        CultureInfo afterLeaving;
        try
        {
            _ = Keyboard.Focus(asking);
            _ = Keyboard.Focus(plain);
            afterLeaving = manager.CurrentInputLanguage;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            manager.CurrentInputLanguage = original;
        }

        await Assert.That(afterLeaving).IsEqualTo(French);
    }

    /// <summary>A language change that someone else made while the element had focus is not undone when focus leaves.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ALanguageChosenMeanwhileIsNotRestored()
    {
        var manager = InputLanguageManager.Current;
        var original = manager.CurrentInputLanguage;
        manager.CurrentInputLanguage = English;
        var asking = new Button { Focusable = true };
        InputLanguageManager.SetInputLanguage(asking, French);
        InputLanguageManager.SetRestoreInputLanguage(asking, true);
        var plain = new Button { Focusable = true };

        CultureInfo afterLeaving;
        try
        {
            _ = Keyboard.Focus(asking);
            manager.CurrentInputLanguage = German;
            _ = Keyboard.Focus(plain);
            afterLeaving = manager.CurrentInputLanguage;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            manager.CurrentInputLanguage = original;
        }

        await Assert.That(afterLeaving).IsEqualTo(German);
    }
}
#endif
