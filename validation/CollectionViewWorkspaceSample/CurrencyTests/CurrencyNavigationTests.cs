// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CollectionViewWorkspaceSample;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace CollectionViewWorkspaceSample.CurrencyTests;

/// <summary>Runs the same showcase scenario on native WPF and portable RPF.</summary>
public sealed class CurrencyNavigationTests
{
    /// <summary>The navigation guard detaches and deterministic checks are repeatable.</summary>
    /// <returns>The asynchronous assertion work.</returns>
    [Test]
    public async Task CurrencyScenarioIsRepeatable()
    {
        var scenario = new CurrencyNavigationScenario();
        await Assert.That(scenario.RunScenario()).IsTrue();
        var receipt = scenario.LastReceipt;
        await Assert.That(receipt).IsEqualTo("currency[True] first=True,cancel=True,next=True,before=True,after=True,empty=True,restore=True");
        await Assert.That(scenario.RunScenario()).IsTrue();
        await Assert.That(scenario.LastReceipt).IsEqualTo(receipt);
    }

    /// <summary>A rejected move keeps currency and permits subsequent navigation.</summary>
    /// <returns>The asynchronous assertion work.</returns>
    [Test]
    public async Task TemporaryGuardRetainsCurrency()
    {
        var scenario = new CurrencyNavigationScenario();
        _ = scenario.View.MoveCurrentToFirst();
        await Assert.That(scenario.RejectNext()).IsTrue();
        await Assert.That(scenario.View.CurrentPosition).IsEqualTo(0);
        await Assert.That(scenario.View.MoveCurrentToNext()).IsTrue();
        await Assert.That(scenario.View.CurrentItem).IsEqualTo("Implement");
    }
}
