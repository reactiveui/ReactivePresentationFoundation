// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the binding parity members.</summary>
public sealed class BindingParityTests
{
    /// <summary>Delay of a sealed or negative value is rejected.</summary>
    private const int NegativeDelay = -1;

    /// <summary>Delay accepted by the test.</summary>
    private const int SampleDelay = 25;

    /// <summary>Delay rejects negative values and multi-binding exposes its validation members.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DelayAndMultiBindingValidationMembersWork()
    {
        var binding = new MultiBinding();
        await Assert.That(() => binding.Delay = NegativeDelay).Throws<ArgumentOutOfRangeException>();
        binding.Delay = SampleDelay;
        binding.ValidatesOnExceptions = true;
        await Assert.That(binding.Delay).IsEqualTo(SampleDelay);
        await Assert.That(binding.ValidatesOnNotifyDataErrors).IsTrue();
        await Assert.That(binding.ShouldSerializeValidationRules()).IsFalse();
    }

    /// <summary>Scoped queries return no pending bindings for a fresh element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceUpdatingQueriesAreEmptyWithoutPendingEdits()
    {
        var element = new Border();
        await Assert.That(BindingOperations.GetSourceUpdatingBindings(element).Count).IsEqualTo(0);
        await Assert.That(BindingOperations.GetSourceUpdatingBindingGroups(element).Count).IsEqualTo(0);
        await Assert.That(BindingOperations.DisconnectedSource).IsNotNull();
    }
}
