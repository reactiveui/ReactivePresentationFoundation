// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="KeyboardEventArgs"/> handler invocation.</summary>
public sealed class KeyboardEventArgsInvokeTests
{
    /// <summary>Verifies that the handler receives the target and this event data.</summary>
    /// <returns>A task that completes when the checks pass.</returns>
    [Test]
    public async Task InvokeEventHandlerPassesTargetAndEventData()
    {
        var args = new ProbeKeyboardEventArgs(Keyboard.PrimaryDevice);
        object? receivedSender = null;
        KeyboardEventArgs? receivedArgs = null;
        KeyboardEventHandler handler = (sender, e) =>
        {
            receivedSender = sender;
            receivedArgs = e;
        };
        var target = new object();

        args.Invoke(handler, target);

        await Assert.That(receivedSender).IsSameReferenceAs(target);
        await Assert.That(receivedArgs).IsSameReferenceAs(args);
    }

    /// <summary>Exposes the protected handler invocation for testing.</summary>
    private sealed class ProbeKeyboardEventArgs : KeyboardEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeKeyboardEventArgs"/> class.</summary>
        /// <param name="keyboard">The keyboard that produced the input.</param>
        public ProbeKeyboardEventArgs(KeyboardDevice keyboard)
            : base(keyboard, 0)
        {
        }

        /// <summary>Invokes the handler through the protected override.</summary>
        /// <param name="handler">The handler to invoke.</param>
        /// <param name="target">The target of the event.</param>
        public void Invoke(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
