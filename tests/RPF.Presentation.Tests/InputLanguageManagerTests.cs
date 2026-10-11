// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the input language manager's current language, source registration, change events and attached properties.</summary>
[NotInParallel]
public sealed class InputLanguageManagerTests
{
    /// <summary>The number of languages that the fake source reports in the checks.</summary>
    private const int LanguageCount = 2;

    /// <summary>The first language used by the checks.</summary>
    private static readonly CultureInfo English = new("en-US");

    /// <summary>The second language used by the checks.</summary>
    private static readonly CultureInfo French = new("fr-FR");

    /// <summary>The third language used by the checks.</summary>
    private static readonly CultureInfo German = new("de-DE");

    /// <summary>Verifies that the current manager is the same instance on repeated reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentReturnsTheSameManagerOnAThread()
    {
        var first = InputLanguageManager.Current;
        await Assert.That(first).IsNotNull();
        await Assert.That(InputLanguageManager.Current).IsSameReferenceAs(first);
    }

    /// <summary>Without a source, the manager reports the current culture and no available languages, except on Windows, which lists its keyboard layouts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutSourceTheManagerTracksItsOwnLanguage()
    {
        var manager = NewManager();
        if (OperatingSystem.IsWindows())
        {
            // Windows reports its keyboard layouts even before a window registers a source, as WPF does.
            await Assert.That(CountOf(manager.AvailableInputLanguages)).IsGreaterThan(0);
            return;
        }

        await Assert.That(manager.CurrentInputLanguage).IsEqualTo(CultureInfo.CurrentCulture);
        await Assert.That(CountOf(manager.AvailableInputLanguages)).IsEqualTo(0);
    }

    /// <summary>Setting the language without a source raises the changing and changed events with the new language.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingTheLanguageRaisesChangingThenChanged()
    {
        var manager = NewManager();
        var target = Equals(CultureInfo.CurrentCulture, English) ? French : English;
        var changing = new List<CultureInfo>();
        var changed = new List<CultureInfo>();
        InputLanguageEventHandler onChanging = (_, e) => changing.Add(e.NewLanguage);
        InputLanguageEventHandler onChanged = (_, e) => changed.Add(e.NewLanguage);
        manager.InputLanguageChanging += onChanging;
        manager.InputLanguageChanged += onChanged;
        try
        {
            manager.CurrentInputLanguage = target;
        }
        finally
        {
            manager.InputLanguageChanging -= onChanging;
            manager.InputLanguageChanged -= onChanged;
        }

        await Assert.That(manager.CurrentInputLanguage).IsEqualTo(target);
        await Assert.That(changing.Count).IsEqualTo(1);
        await Assert.That(changing[0]).IsEqualTo(target);
        await Assert.That(changed.Count).IsEqualTo(1);
        await Assert.That(changed[0]).IsEqualTo(target);
    }

    /// <summary>A handler that rejects the changing event keeps the current language and suppresses the changed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedChangeKeepsTheCurrentLanguage()
    {
        var manager = NewManager();
        var original = manager.CurrentInputLanguage;
        var changedCount = 0;
        InputLanguageEventHandler reject = static (_, e) => ((InputLanguageChangingEventArgs)e).Rejected = true;
        InputLanguageEventHandler countChanged = (_, _) => changedCount++;
        manager.InputLanguageChanging += reject;
        manager.InputLanguageChanged += countChanged;
        try
        {
            manager.CurrentInputLanguage = German;
        }
        finally
        {
            manager.InputLanguageChanging -= reject;
            manager.InputLanguageChanged -= countChanged;
        }

        await Assert.That(manager.CurrentInputLanguage).IsEqualTo(original);
        await Assert.That(changedCount).IsEqualTo(0);
    }

    /// <summary>A registered source supplies the language and its available list, and its lifecycle is managed on replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredSourceSuppliesTheLanguageAndItsLifecycleIsManaged()
    {
        var manager = NewManager();
        var first = new FakeLanguageSource { CurrentInputLanguage = English, Languages = { English, French } };
        manager.RegisterInputLanguageSource(first);
        await Assert.That(first.InitializeCount).IsEqualTo(1);
        await Assert.That(manager.CurrentInputLanguage).IsEqualTo(English);
        await Assert.That(CountOf(manager.AvailableInputLanguages)).IsEqualTo(LanguageCount);

        manager.CurrentInputLanguage = French;
        await Assert.That(first.CurrentInputLanguage).IsEqualTo(French);

        manager.RegisterInputLanguageSource(first);
        await Assert.That(first.InitializeCount).IsEqualTo(1);

        var second = new FakeLanguageSource { CurrentInputLanguage = French };
        manager.RegisterInputLanguageSource(second);
        await Assert.That(first.UninitializeCount).IsEqualTo(1);
        await Assert.That(second.InitializeCount).IsEqualTo(1);
        await Assert.That(manager.CurrentInputLanguage).IsEqualTo(French);
    }

    /// <summary>Registering a null source is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteringNullSourceIsRejected()
    {
        var manager = NewManager();
        await Assert.That(() => manager.RegisterInputLanguageSource(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The report methods raise the changing and changed events with the supplied languages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportMethodsRaiseTheEventsWithTheirLanguages()
    {
        var manager = NewManager();
        var changing = new List<(CultureInfo New, CultureInfo Previous)>();
        var changed = new List<(CultureInfo New, CultureInfo Previous)>();
        InputLanguageEventHandler onChanging = (_, e) => changing.Add((e.NewLanguage, e.PreviousLanguage));
        InputLanguageEventHandler onChanged = (_, e) => changed.Add((e.NewLanguage, e.PreviousLanguage));
        manager.InputLanguageChanging += onChanging;
        manager.InputLanguageChanged += onChanged;
        try
        {
            var accepted = manager.ReportInputLanguageChanging(French, English);
            manager.ReportInputLanguageChanged(French, English);
            await Assert.That(accepted).IsTrue();
        }
        finally
        {
            manager.InputLanguageChanging -= onChanging;
            manager.InputLanguageChanged -= onChanged;
        }

        await Assert.That(changing.Count).IsEqualTo(1);
        await Assert.That(changing[0].New).IsEqualTo(French);
        await Assert.That(changing[0].Previous).IsEqualTo(English);
        await Assert.That(changed.Count).IsEqualTo(1);
        await Assert.That(changed[0].New).IsEqualTo(French);
        await Assert.That(changed[0].Previous).IsEqualTo(English);
    }

    /// <summary>The attached input language and restore properties round trip on a dependency object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedPropertiesRoundTripOnDependencyObjects()
    {
        var border = new Border();
        await Assert.That(InputLanguageManager.GetInputLanguage(border)).IsEqualTo(CultureInfo.InvariantCulture);
        await Assert.That(InputLanguageManager.GetRestoreInputLanguage(border)).IsFalse();

        InputLanguageManager.SetInputLanguage(border, French);
        InputLanguageManager.SetRestoreInputLanguage(border, true);
        await Assert.That(InputLanguageManager.GetInputLanguage(border)).IsEqualTo(French);
        await Assert.That(InputLanguageManager.GetRestoreInputLanguage(border)).IsTrue();
    }

    /// <summary>The attached property accessors reject a null element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedPropertyAccessorsRejectNullElements()
    {
        await Assert.That(static () => InputLanguageManager.GetInputLanguage(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => InputLanguageManager.SetInputLanguage(null!, French)).Throws<ArgumentNullException>();
        await Assert.That(static () => InputLanguageManager.GetRestoreInputLanguage(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => InputLanguageManager.SetRestoreInputLanguage(null!, true)).Throws<ArgumentNullException>();
    }

    /// <summary>Creates a manager directly so that each test owns its state.</summary>
    /// <returns>A new input language manager.</returns>
    private static InputLanguageManager NewManager() =>
        Activator.CreateInstance(typeof(InputLanguageManager), BindingFlags.NonPublic | BindingFlags.Instance, null, null, null) as InputLanguageManager
        ?? throw new InvalidOperationException("The input language manager could not be created.");

    /// <summary>Counts the items of a non-generic sequence.</summary>
    /// <param name="items">The sequence to count.</param>
    /// <returns>The number of items.</returns>
    private static int CountOf(IEnumerable items)
    {
        var count = 0;
        foreach (var item in items)
        {
            _ = item;
            count++;
        }

        return count;
    }

    /// <summary>A fixed-language source that records its initialization and uninitialization.</summary>
    private sealed class FakeLanguageSource : IInputLanguageSource
    {
        /// <summary>Gets the number of times the source was initialized.</summary>
        public int InitializeCount { get; private set; }

        /// <summary>Gets the number of times the source was uninitialized.</summary>
        public int UninitializeCount { get; private set; }

        /// <inheritdoc />
        public CultureInfo CurrentInputLanguage { get; set; } = CultureInfo.InvariantCulture;

        /// <summary>Gets the languages the source reports.</summary>
        public List<CultureInfo> Languages { get; } = [];

        /// <inheritdoc />
        public IEnumerable InputLanguageList => Languages;

        /// <inheritdoc />
        public void Initialize() => InitializeCount++;

        /// <inheritdoc />
        public void Uninitialize() => UninitializeCount++;
    }
}
