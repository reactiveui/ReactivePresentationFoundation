// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the context menu event data shape and its cursor position.</summary>
public sealed class ContextMenuEventArgsTests
{
    /// <summary>The cursor horizontal position passed to the framework constructor.</summary>
    private const double CursorLeft = 12;

    /// <summary>The cursor vertical position passed to the framework constructor.</summary>
    private const double CursorTop = 34;

    /// <summary>The type is sealed, read-only to callers and constructed by the framework with the cursor position.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeIsSealedWithReadOnlyCursorPosition()
    {
        var type = typeof(ContextMenuEventArgs);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.GetProperty(nameof(ContextMenuEventArgs.CursorLeft))!.SetMethod).IsNull();
        await Assert.That(type.GetProperty(nameof(ContextMenuEventArgs.CursorTop))!.SetMethod).IsNull();
        var args = (ContextMenuEventArgs)Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [new object(), true, CursorLeft, CursorTop], null)!;
        await Assert.That(args.CursorLeft).IsEqualTo(CursorLeft);
        await Assert.That(args.CursorTop).IsEqualTo(CursorTop);
        await Assert.That(args.RoutedEvent).IsEqualTo(ContextMenuService.ContextMenuOpeningEvent);
    }
}
