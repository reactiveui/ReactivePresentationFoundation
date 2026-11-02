// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies access-key registration in a scope, and that processing a key raises the access-key event on the registered element.</summary>
[NotInParallel]
public sealed class AccessKeyManagerTests
{
    /// <summary>The access key used by the checks.</summary>
    private const string Key = "A";

    /// <summary>A registered key is reported in its scope until it is unregistered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredKeyIsReportedUntilUnregistered()
    {
        var border = new Border();
        AccessKeyManager.Register(Key, border);
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsTrue();
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, "B")).IsFalse();

        AccessKeyManager.Unregister(Key, border);
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
    }

    /// <summary>Processing a registered key raises the access-key event on the element, which can handle it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessingARegisteredKeyRaisesTheEventOnTheElement()
    {
        var border = new Border();
        AccessKeyManager.Register(Key, border);
        var keys = new List<string>();
        AccessKeyPressedEventHandler handler = (_, e) =>
        {
            keys.Add(e.Key);
            e.Handled = true;
        };

        AccessKeyManager.AddAccessKeyPressedHandler(border, handler);
        try
        {
            await Assert.That(AccessKeyManager.ProcessKey(border, Key, false)).IsTrue();
        }
        finally
        {
            AccessKeyManager.RemoveAccessKeyPressedHandler(border, handler);
        }

        await Assert.That(keys.Count).IsEqualTo(1);
        await Assert.That(keys[0]).IsEqualTo(Key);
    }

    /// <summary>Processing a key that no element registered does not handle it and raises nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessingAnUnregisteredKeyIsNotHandled()
    {
        var border = new Border();
        var raised = 0;
        AccessKeyPressedEventHandler handler = (_, _) => raised++;
        AccessKeyManager.AddAccessKeyPressedHandler(border, handler);
        try
        {
            await Assert.That(AccessKeyManager.ProcessKey(border, Key, false)).IsFalse();
        }
        finally
        {
            AccessKeyManager.RemoveAccessKeyPressedHandler(border, handler);
        }

        await Assert.That(raised).IsEqualTo(0);
    }
}
