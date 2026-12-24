// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.Versioning;
using RPF.Platform.Windows.Spelling;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises the real spelling service with the English dictionary.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed class WindowsNativeSpellingTests
{
    /// <summary>Checks and suggestions come from the same native checker.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnglishDictionarySuggestsCorrection()
    {
        const string Language = "en-US";
        const string Word = "spelling";
        const string Misspelled = "speling";
        using var checker = new WindowsSpellCheckBackendFactory().Create();
        await Assert.That(checker).IsNotNull();
        var supported = checker!.CanCheck(Language);
        var correct = checker.IsCorrect(Language, Word);
        var incorrect = checker.IsCorrect(Language, Misspelled);
        var suggestions = checker.Suggest(Language, Misspelled);
        await Assert.That(supported).IsTrue();
        await Assert.That(correct).IsTrue();
        await Assert.That(incorrect).IsFalse();
        await Assert.That(suggestions).Contains(Word);
    }
}
