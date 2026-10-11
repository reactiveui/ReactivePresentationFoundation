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

    /// <summary>The access key queries raised by processing a key with one target and then with two.</summary>
    private const int QueriesForOneThenTwoTargets = 3;

    /// <summary>A registered key is reported in its scope until it is unregistered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredKeyIsReportedUntilUnregistered()
    {
        var border = new Border();
        AccessKeyManager.AddAccessKeyPressedHandler(border, (_, args) =>
        {
            args.Scope = border;
            args.Target = border;
        });
        AccessKeyManager.Register(Key, border);
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsTrue();
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, "B")).IsFalse();

        AccessKeyManager.Unregister(Key, border);
        await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
    }

    /// <summary>Resolves current routed scope and requires a nonnull target for registration queries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationQueriesResolveRoutedScopeAndTarget()
    {
        var border = new Border();
        var other = new object();
        AccessKeyManager.Register(Key, border);
        try
        {
            await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
            AccessKeyPressedEventHandler handler = (_, args) =>
            {
                args.Scope = other;
                args.Target = border;
            };
            AccessKeyManager.AddAccessKeyPressedHandler(border, handler);
            await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
            await Assert.That(AccessKeyManager.IsKeyRegistered(other, Key)).IsTrue();
            AccessKeyManager.RemoveAccessKeyPressedHandler(border, handler);
            AccessKeyManager.AddAccessKeyPressedHandler(border, (_, args) => args.Scope = border);
            await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
        }
        finally
        {
            AccessKeyManager.Unregister(Key, border);
        }
    }

    /// <summary>
    /// Processing a key invokes the first target in the scope and, as in WPF, reports whether more targets match after it: a key with one
    /// target returns false, a key with two returns true.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProcessingAKeyReportsWhetherMoreTargetsMatch()
    {
        var root = new StackPanel();
        var first = new Border();
        var second = new Border();
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        var keys = new List<string>();
        AccessKeyPressedEventHandler handler = (sender, e) =>
        {
            keys.Add(e.Key);
            e.Target = (UIElement)sender;
        };

        AccessKeyManager.AddAccessKeyPressedHandler(first, handler);
        AccessKeyManager.AddAccessKeyPressedHandler(second, handler);
        AccessKeyManager.Register(Key, first);
        bool single;
        bool shared;
        try
        {
            single = AccessKeyManager.ProcessKey(root, Key, false);
            AccessKeyManager.Register(Key, second);
            shared = AccessKeyManager.ProcessKey(root, Key, false);
        }
        finally
        {
            AccessKeyManager.Unregister(Key, first);
            AccessKeyManager.Unregister(Key, second);
        }

        await Assert.That(single).IsFalse();
        await Assert.That(shared).IsTrue();
        await Assert.That(keys.Count).IsEqualTo(QueriesForOneThenTwoTargets);
        await Assert.That(keys[0]).IsEqualTo(Key);
    }

    /// <summary>An element that handles the query without naming a target is not invoked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnElementWithoutATargetIsNotInvoked()
    {
        var border = new Border();
        AccessKeyManager.Register(Key, border);
        AccessKeyPressedEventHandler handler = static (_, e) => e.Handled = true;
        AccessKeyManager.AddAccessKeyPressedHandler(border, handler);
        try
        {
            await Assert.That(AccessKeyManager.ProcessKey(border, Key, false)).IsFalse();
            await Assert.That(AccessKeyManager.IsKeyRegistered(border, Key)).IsFalse();
        }
        finally
        {
            AccessKeyManager.RemoveAccessKeyPressedHandler(border, handler);
            AccessKeyManager.Unregister(Key, border);
        }
    }

    /// <summary>Keys are compared without case and must be a single text element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeysAreCaseInsensitiveSingleCharacters()
    {
        var border = new Border();
        AccessKeyManager.AddAccessKeyPressedHandler(border, (_, e) =>
        {
            e.Scope = border;
            e.Target = border;
        });
        AccessKeyManager.Register("a", border);
        try
        {
            await Assert.That(AccessKeyManager.IsKeyRegistered(border, "A")).IsTrue();
            await Assert.That(() => AccessKeyManager.Register("ab", border)).Throws<ArgumentException>();
        }
        finally
        {
            AccessKeyManager.Unregister("a", border);
        }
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
