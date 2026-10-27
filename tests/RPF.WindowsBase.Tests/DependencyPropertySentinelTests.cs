// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the native missing-value sentinel declaration, identity and diagnostic name.</summary>
public sealed class DependencyPropertySentinelTests
{
    /// <summary>The native missing-value diagnostic.</summary>
    private const string SentinelName = "{DependencyProperty.UnsetValue}";

    /// <summary>The public object field retains ordinary singleton reference semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsetValueRetainsNativeDeclarationAndIdentity()
    {
        var field = typeof(DependencyProperty).GetField(nameof(DependencyProperty.UnsetValue), BindingFlags.Public | BindingFlags.Static)!;
        var sentinel = DependencyProperty.UnsetValue;
        await Assert.That(field.FieldType).IsEqualTo(typeof(object));
        await Assert.That(field.IsInitOnly && field.IsStatic).IsTrue();
        await Assert.That(sentinel).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(sentinel.Equals(sentinel)).IsTrue();
        await Assert.That(sentinel.Equals(new())).IsFalse();
        await Assert.That(sentinel.ToString()).IsEqualTo(SentinelName);
    }

    /// <summary>Absent and cleared local values expose the same diagnostic singleton.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalValueAbsenceRetainsSentinelIdentityAndName()
    {
        var property = DependencyProperty.Register("UnsetSentinelIdentity", typeof(string), typeof(DependencyObject), new(string.Empty));
        var owner = new DependencyObject();
        var absent = owner.ReadLocalValue(property);
        owner.SetValue(property, nameof(LocalValueAbsenceRetainsSentinelIdentityAndName));
        owner.ClearValue(property);
        var cleared = owner.ReadLocalValue(property);
        await Assert.That(absent).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(cleared).IsSameReferenceAs(absent);
        await Assert.That(absent.ToString()).IsEqualTo(SentinelName);
        await Assert.That(cleared.ToString()).IsEqualTo(SentinelName);
    }
}
