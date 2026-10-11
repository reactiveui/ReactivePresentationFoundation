// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies rejected initial coercion preserves the effective metadata default.</summary>
public sealed class DependencyObjectCoercionTests
{
    /// <summary>The valid initial effective value.</summary>
    private const string InitialValue = "initial";

    /// <summary>Verifies UnsetValue cannot become a replayed effective property value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveValuePreservesDefaultWhenInitialCoercionDeclines()
    {
        var source = new CoercionOwner();
        var values = new List<object?>();
        using var subscription = source.ObserveValue(CoercionOwner.ValueProperty).Subscribe(new Observer<object?>(values.Add));
        await Assert.That(values.Count).IsEqualTo(1);
        await Assert.That(values[0]).IsEqualTo(InitialValue);
        await Assert.That(source.GetValue(CoercionOwner.ValueProperty)).IsEqualTo(InitialValue);
    }

    /// <summary>Declines coercion without replacing the valid property default.</summary>
    private sealed class CoercionOwner : DependencyObject
    {
        /// <summary>Identifies the property whose coercion declines initialization.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value",
            typeof(string),
            typeof(CoercionOwner),
            new(InitialValue, null, static (_, _) => DependencyProperty.UnsetValue));
    }
}
