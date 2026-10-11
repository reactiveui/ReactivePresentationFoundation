// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Checks that the keyboard layouts of the platform reach the input language manager: the names of the layouts of a keymap, the current layout, the list, and the change.</summary>
public sealed class InputLanguageSourceTests
{
    /// <summary>The name of the culture of English in the United States.</summary>
    private const string English = "en-US";

    /// <summary>The name of the culture of German in Germany.</summary>
    private const string German = "de-DE";

    /// <summary>The language identifier of English in the United States.</summary>
    private const int EnglishUs = 0x0409;

    /// <summary>The language identifier of German in Germany.</summary>
    private const int GermanGermany = 0x0407;

    /// <summary>The keyboard device identifier Windows puts in the high word of a layout handle.</summary>
    private const nint DeviceWord = 0x04090000;

    /// <summary>The names of the layouts of a keymap map to the language they type.</summary>
    /// <param name="layoutName">The name of the layout.</param>
    /// <param name="expected">The name of the culture.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("English (US)", English)]
    [Arguments("English (UK)", "en-GB")]
    [Arguments("English (Dvorak)", English)]
    [Arguments("German", German)]
    [Arguments("German (Austria)", "de-AT")]
    [Arguments("French (Canada)", "fr-CA")]
    [Arguments("Portuguese (Brazil)", "pt-BR")]
    [Arguments("Russian", "ru-RU")]
    [Arguments("Japanese (Kana)", "ja-JP")]
    public async Task LayoutNamesMapToCultures(string layoutName, string expected) =>
        await Assert.That(KeyboardLayoutCultures.FromLayoutName(layoutName).Name).IsEqualTo(expected);

    /// <summary>A layout whose language is not known maps to the invariant culture, and the name is not case sensitive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownLayoutMapsToTheInvariantCulture()
    {
        await Assert.That(KeyboardLayoutCultures.FromLayoutName("Klingon")).IsEqualTo(CultureInfo.InvariantCulture);
        await Assert.That(KeyboardLayoutCultures.FromLayoutName(string.Empty)).IsEqualTo(CultureInfo.InvariantCulture);
        await Assert.That(KeyboardLayoutCultures.FromLayoutName("  german  ").Name).IsEqualTo(German);
    }

    /// <summary>The language of a Windows keyboard layout handle is its low word.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsLayoutHandleHoldsTheLanguageInItsLowWord()
    {
        await Assert.That(WindowsInputLanguages.LanguageId(DeviceWord | GermanGermany)).IsEqualTo(GermanGermany);
        await Assert.That(WindowsInputLanguages.FromLayout(DeviceWord | EnglishUs).Name).IsEqualTo(English);
        await Assert.That(WindowsInputLanguages.FromLayout(DeviceWord | GermanGermany).Name).IsEqualTo(German);
    }

    /// <summary>The manager lists the layouts of the platform and reports the one in use.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ManagerListsTheLayoutsAndTheCurrentOne()
    {
        var backend = new FakeLanguages(English, German);
        var manager = InputLanguageManager.Current;
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(backend));
        List<string> available = [];
        foreach (CultureInfo culture in manager.AvailableInputLanguages)
        {
            available.Add(culture.Name);
        }

        var current = manager.CurrentInputLanguage.Name;

        await Assert.That(available).IsEquivalentTo([English, German]);
        await Assert.That(current).IsEqualTo(English);
    }

    /// <summary>A change of the layout of the platform is reported with the new and the previous language, once, and a repeated signal reports nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangeOfTheLayoutIsReportedToTheManager()
    {
        var backend = new FakeLanguages(English, German);
        var manager = InputLanguageManager.Current;
        List<(string New, string Previous)> changed = [];
        List<(string New, string Previous)> changing = [];
        void OnChanged(object? _, InputLanguageEventArgs e) => changed.Add((e.NewLanguage.Name, e.PreviousLanguage.Name));
        void OnChanging(object? _, InputLanguageEventArgs e) => changing.Add((e.NewLanguage.Name, e.PreviousLanguage.Name));
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(backend));
        manager.InputLanguageChanged += OnChanged;
        manager.InputLanguageChanging += OnChanging;
        try
        {
            backend.Select(1);
            backend.RaiseChanged();
            backend.RaiseChanged();
        }
        finally
        {
            manager.InputLanguageChanged -= OnChanged;
            manager.InputLanguageChanging -= OnChanging;
        }

        await Assert.That(changed).IsEquivalentTo([(German, English)]);
        await Assert.That(changing).IsEquivalentTo([(German, English)]);
        await Assert.That(manager.CurrentInputLanguage.Name).IsEqualTo(German);
    }

    /// <summary>Setting the current language asks the platform to switch, and a platform that refuses keeps its layout.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SettingTheLanguageAsksThePlatformToSwitch()
    {
        var backend = new FakeLanguages(English, German);
        var refusing = new FakeLanguages(English, German) { AllowsSwitching = false };
        var manager = InputLanguageManager.Current;
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(backend));
        manager.CurrentInputLanguage = CultureInfo.GetCultureInfo(German);
        var allowed = manager.CurrentInputLanguage.Name;
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(refusing));
        manager.CurrentInputLanguage = CultureInfo.GetCultureInfo(German);
        var refused = manager.CurrentInputLanguage.Name;

        await Assert.That(allowed).IsEqualTo(German);
        await Assert.That(refused).IsEqualTo(English);
    }

    /// <summary>Registering another source stops the first one from reporting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacedSourceStopsReporting()
    {
        var first = new FakeLanguages(English, German);
        var second = new FakeLanguages(English, German);
        var manager = InputLanguageManager.Current;
        var changes = 0;
        InputLanguageEventHandler onChanged = (_, _) => changes++;
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(first));
        manager.RegisterInputLanguageSource(new PlatformInputLanguageSource(second));
        manager.InputLanguageChanged += onChanged;
        try
        {
            first.Select(1);
            first.RaiseChanged();
        }
        finally
        {
            manager.InputLanguageChanged -= onChanged;
        }

        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(1);
    }

    /// <summary>Keyboard layouts a test composes.</summary>
    private sealed class FakeLanguages : INativeInputLanguageBackend
    {
        /// <summary>The languages of the layouts.</summary>
        private readonly CultureInfo[] _languages;

        /// <summary>The index of the layout in use.</summary>
        private int _current;

        /// <summary>The handlers of the change.</summary>
        private EventHandler? _changed;

        /// <summary>Initializes a new instance of the <see cref="FakeLanguages"/> class.</summary>
        /// <param name="names">The names of the cultures of the layouts.</param>
        internal FakeLanguages(params string[] names)
    {
        _languages = new CultureInfo[names.Length];
        for (var index = 0; index < names.Length; index++)
        {
            _languages[index] = CultureInfo.GetCultureInfo(names[index]);
        }
    }

        /// <inheritdoc/>
        public event EventHandler? InputLanguageChanged
        {
            add
            {
                _changed += value;
                Subscribers++;
            }

            remove
            {
                _changed -= value;
                Subscribers--;
            }
        }

        /// <summary>Gets the number of handlers of the change.</summary>
        internal int Subscribers { get; private set; }

        /// <summary>Gets or sets a value indicating whether the platform lets an application switch the layout.</summary>
        internal bool AllowsSwitching { get; set; } = true;

        /// <inheritdoc/>
        public IReadOnlyList<CultureInfo> GetInputLanguages() => _languages;

        /// <inheritdoc/>
        public CultureInfo GetCurrentInputLanguage() => _languages[_current];

        /// <inheritdoc/>
        public bool TrySetInputLanguage(CultureInfo language)
        {
            var index = Array.IndexOf(_languages, language);
            if (!AllowsSwitching || index < 0)
            {
                return false;
            }

            _current = index;
            return true;
        }

        /// <summary>Switches the layout as the user would.</summary>
        /// <param name="index">The index of the layout.</param>
        internal void Select(int index) => _current = index;

        /// <summary>Raises the change the platform reports.</summary>
        internal void RaiseChanged() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
