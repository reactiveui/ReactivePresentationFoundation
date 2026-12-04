// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Interop;
using static RPF.Presentation.Tests.HwndHostFixtures;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the keyboard sink contract of <see cref="HwndHost"/>: sinks inside the hosted window register with the host and receive keys while they have focus.</summary>
[NotInParallel]
public sealed class HwndHostKeyboardSinkTests
{
    /// <summary>The number of key, character and mnemonic calls the focused sink gets.</summary>
    private const int KeyCalls = 3;

    /// <summary>Registering a sink returns a site for it, and a second registration of the same sink fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteringASinkReturnsItsSiteAndRejectsASecondRegistration()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var sink = new RecordingSink();
            var site = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(sink);
            sink.KeyboardInputSite = site;
            var rejected = false;
            try
            {
                _ = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(sink);
            }
            catch (ArgumentException)
            {
                rejected = true;
            }

            return (sameSink: ReferenceEquals(site.Sink, sink), rejected);
        });

        await Assert.That(result.sameSink).IsTrue();
        await Assert.That(result.rejected).IsTrue();
    }

    /// <summary>Unregistering a site clears the sink so that it can register again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteringASiteClearsTheSink()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var sink = new RecordingSink();
            var site = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(sink);
            sink.KeyboardInputSite = site;
            site.Unregister();
            return sink.KeyboardInputSite;
        });

        await Assert.That(result).IsNull();
    }

    /// <summary>Keys, characters and mnemonics go to the sink that has focus and to no other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeysGoToTheSinkThatHasFocus()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var idle = new RecordingSink();
            var focused = new RecordingSink { Focused = true };
            idle.KeyboardInputSite = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(idle);
            focused.KeyboardInputSite = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(focused);
            var sink = (IKeyboardInputSink)host;
            var msg = default(MSG);
            var keys = sink.TranslateAccelerator(ref msg, ModifierKeys.None);
            var chars = sink.TranslateChar(ref msg, ModifierKeys.None);
            var mnemonics = sink.OnMnemonic(ref msg, ModifierKeys.Alt);
            return (keys, chars, mnemonics, idleCalls: idle.Calls, focusedCalls: focused.Calls, within: sink.HasFocusWithin());
        });

        await Assert.That(result.keys).IsTrue();
        await Assert.That(result.chars).IsTrue();
        await Assert.That(result.mnemonics).IsTrue();
        await Assert.That(result.idleCalls).IsEqualTo(0);
        await Assert.That(result.focusedCalls).IsEqualTo(KeyCalls);
        await Assert.That(result.within).IsTrue();
    }

    /// <summary>Without a focused sink the host handles no key and reports no focus within.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutAFocusedSinkNoKeyIsHandled()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var idle = new RecordingSink();
            idle.KeyboardInputSite = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(idle);
            var sink = (IKeyboardInputSink)host;
            var msg = default(MSG);
            var handled = sink.TranslateAccelerator(ref msg, ModifierKeys.None);
            return (handled, within: sink.HasFocusWithin(), calls: idle.Calls);
        });

        await Assert.That(result.handled).IsFalse();
        await Assert.That(result.within).IsFalse();
        await Assert.That(result.calls).IsEqualTo(0);
    }

    /// <summary>A nested sink that runs out of tab stops finds no outer site in a window without one, so the request is not handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoMoreTabStopsWithoutAnOuterSiteIsNotHandled()
    {
        var result = await OnUiThread(static () =>
        {
            var host = new FakeHwndHost();
            var site = ((IKeyboardInputSink)host).RegisterKeyboardInputSink(new RecordingSink());
            return site.OnNoMoreTabStops(new(FocusNavigationDirection.Next));
        });

        await Assert.That(result).IsFalse();
    }

    /// <summary>A sink that records the keys it gets and can have focus.</summary>
    private sealed class RecordingSink : IKeyboardInputSink
    {
        /// <inheritdoc/>
        public IKeyboardInputSite? KeyboardInputSite { get; set; }

        /// <summary>Gets or sets whether the sink has keyboard focus.</summary>
        internal bool Focused { get; set; }

        /// <summary>Gets the number of key, character and mnemonic calls.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public IKeyboardInputSite RegisterKeyboardInputSink(IKeyboardInputSink sink) => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool TranslateAccelerator(ref MSG msg, ModifierKeys modifiers)
        {
            Calls++;
            return true;
        }

        /// <inheritdoc/>
        public bool TabInto(TraversalRequest request) => false;

        /// <inheritdoc/>
        public bool OnMnemonic(ref MSG msg, ModifierKeys modifiers) => TranslateAccelerator(ref msg, modifiers);

        /// <inheritdoc/>
        public bool TranslateChar(ref MSG msg, ModifierKeys modifiers) => OnMnemonic(ref msg, modifiers);

        /// <inheritdoc/>
        public bool HasFocusWithin() => Focused;
    }
}
