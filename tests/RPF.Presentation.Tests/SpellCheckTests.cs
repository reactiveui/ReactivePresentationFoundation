// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the spell-check settings and the no-error spelling surface.</summary>
public sealed class SpellCheckTests
{
    /// <summary>An index past the end of the test text.</summary>
    private const int Beyond = 4;

    /// <summary>Verifies the defaults and that instance and attached members share storage.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SettingsRoundTripThroughAttachedAndInstanceMembers()
    {
        var box = new TextBox();
        await Assert.That(SpellCheck.GetIsEnabled(box)).IsFalse();
        await Assert.That(box.SpellCheck.IsEnabled).IsFalse();

        box.SpellCheck.IsEnabled = true;
        SpellCheck.SetSpellingReform(box, SpellingReform.Prereform);

        await Assert.That(SpellCheck.GetIsEnabled(box)).IsTrue();
        await Assert.That(box.SpellCheck.SpellingReform).IsEqualTo(SpellingReform.Prereform);
        await Assert.That(ReferenceEquals(box.SpellCheck, box.SpellCheck)).IsTrue();
    }

    /// <summary>Verifies custom dictionaries are created per control and retained.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CustomDictionariesArePerControl()
    {
        var first = new TextBox();
        var second = new TextBox();
        _ = first.SpellCheck.CustomDictionaries.Add(new Uri("file:///a.lex"));

        await Assert.That(SpellCheck.GetCustomDictionaries(first).Count).IsEqualTo(1);
        await Assert.That(SpellCheck.GetCustomDictionaries(second).Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(first.SpellCheck.CustomDictionaries, SpellCheck.GetCustomDictionaries(first))).IsTrue();
    }

    /// <summary>Verifies null arguments and out-of-range indices are rejected and no error is reported.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TextBoxReportsNoSpellingErrors()
    {
        var box = new TextBox { Text = "abc" };

        await Assert.That(box.GetSpellingError(1)).IsNull();
        await Assert.That(box.GetSpellingErrorLength(1)).IsEqualTo(0);
        await Assert.That(box.GetSpellingErrorStart(1)).IsEqualTo(-1);
        await Assert.That(box.GetNextSpellingErrorCharacterIndex(0, LogicalDirection.Forward)).IsEqualTo(-1);
        await Assert.That(static () => new TextBox().GetSpellingError(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new TextBox { Text = "abc" }.GetSpellingError(Beyond)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => SpellCheck.GetIsEnabled(null!)).Throws<ArgumentNullException>();
    }
}
