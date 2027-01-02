// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Input;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks the input languages against the keyboard layouts that are enabled in the system settings.</summary>
[NotInParallel]
public sealed class MacInputLanguageNativeTests
{
    /// <summary>The list of the manager holds the current language, and selecting that language keeps it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentLanguageIsListedAndCanBeSelected()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            using var session = new LanguageSession();
            var manager = InputLanguageManager.Current;
            var current = manager.CurrentInputLanguage;
            var languages = Languages();
            manager.CurrentInputLanguage = current;
            WpfSession.Pump();
            return (current, languages, After: manager.CurrentInputLanguage, Native: MacInputLanguageSource.GetCurrent());
        });

        await Assert.That(result.languages).Contains(result.current);
        await Assert.That(result.After).IsEqualTo(result.current);
        await Assert.That(result.Native).IsEqualTo(result.current);
    }

    /// <summary>Selecting another enabled language switches the keyboard layout and raises the events of the manager once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnotherLanguageRaisesTheChange()
    {
        const int Switches = 2;
        var result = await AppKitThread.RunAsync(static () =>
        {
            using var session = new LanguageSession();
            var manager = InputLanguageManager.Current;
            var first = manager.CurrentInputLanguage;
            var other = Languages().Find(language => !language.Equals(first));
            if (other is null)
            {
                return (Skipped: true, first, other: first, Changes: (List<(CultureInfo Previous, CultureInfo Next)>)[]);
            }

            List<(CultureInfo Previous, CultureInfo Next)> changes = [];
            void Record(object _, InputLanguageEventArgs args) => changes.Add((args.PreviousLanguage, args.NewLanguage));
            manager.InputLanguageChanged += Record;
            try
            {
                manager.CurrentInputLanguage = other;
                _ = WpfSession.PumpUntil(() => changes.Count != 0);
            }
            finally
            {
                manager.CurrentInputLanguage = first;
                _ = WpfSession.PumpUntil(() => changes.Count > 1);
                manager.InputLanguageChanged -= Record;
            }

            return (Skipped: false, first, other, Changes: changes);
        });

        Skip.When(result.Skipped, "The system settings enable one keyboard language only.");
        await Assert.That(result.Changes).Count().IsEqualTo(Switches);
        await Assert.That(result.Changes[0]).IsEqualTo((result.first, result.other));
        await Assert.That(result.Changes[1]).IsEqualTo((result.other, result.first));
    }

    /// <summary>Gets the available languages.</summary>
    /// <returns>The languages.</returns>
    private static List<CultureInfo> Languages()
    {
        List<CultureInfo> languages = [];
        foreach (CultureInfo language in InputLanguageManager.Current.AvailableInputLanguages!)
        {
            languages.Add(language);
        }

        return languages;
    }

    /// <summary>Keeps a window open, which connects the manager to the native input sources.</summary>
    private sealed class LanguageSession : IDisposable
    {
        /// <summary>The open window.</summary>
        private readonly Window _window = new() { Title = "Languages" };

        /// <summary>Initializes a new instance of the <see cref="LanguageSession"/> class.</summary>
        internal LanguageSession() => _ = WpfSession.Show(_window);

        /// <inheritdoc />
        public void Dispose() => _window.Close();
    }
}
